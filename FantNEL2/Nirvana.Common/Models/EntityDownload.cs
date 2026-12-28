using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Downloader;
using Serilog;

namespace Nirvana.Common.Models;

/**
 * 下载任务实体，记录下载进度与暂停/取消请求
 */
public class EntityDownload : EntityDownloadQuery
{

    /**
     * 下载任务ID
     */
    [JsonPropertyName("id")]
    public Guid Id { get; private init; } = Guid.NewGuid();

    /**
     * 下载进度
     */
    [JsonPropertyName("download_progress")]
    public double DownloadProgress { get; private set; }

    /**
    * 失败原因
    */
    [JsonPropertyName("failed_reason")]
    public string FailedReason { get; set; } = string.Empty;

    /**
     * 下载服务
     */
    public DownloadService? DownloaderService;

    /**
     * 下载进度锁，防止同时修改并读取
     */
    private readonly Lock _lock = new();

    /**
     * 上次触发回调的整数进度，防止高频进度事件刷爆线程池
     */
    private long _lastNotifiedStep = -1;

    /**
     * 设置下载进度，线程安全
     * @param progress 下载进度
     */
    public void SetDownloadProgress(double progress)
    {
        lock (_lock)
        {
            DownloadProgress = progress;
        }
        // 安全触发下载进度更新事件
        var handler = ProgressChanged;
        if (handler is null)
        {
            return;
        }
        // 整数百分比变化或到达 100 时才触发回调，避免每个数据块都派发任务
        var step = (long)Math.Floor(progress);
        var previous = Interlocked.Exchange(ref _lastNotifiedStep, step);
        if (previous == step && step is not 100)
        {
            return;
        }
        handler(progress);
    }

    /**
     * 获取下载进度，线程安全
     * @return 下载进度
     */
    public double GetDownloadProgress()
    {
        lock (_lock)
        {
            return DownloadProgress;
        }
    }

    /**
     * 暂停状态锁，保证暂停标记与下载服务引用的一致性
     */
    public readonly object PauseLock = new();

    /**
     * 暂停请求标记，下载服务尚未创建时也可生效
     */
    public bool PauseRequested;

    /**
     * 取消请求标记，下载服务尚未创建时也可生效
     */
    public bool CancelRequested;

    /**
     * 取消令牌源，覆盖下载服务创建前和运行中的取消
     */
    public readonly CancellationTokenSource CancelSource = new();

    /**
     * 暂停下载
     */
    public void Pause()
    {
        lock (PauseLock)
        {
            PauseRequested = true;
            DownloaderService?.Pause();
        }
    }

    /**
     * 继续下载
     */
    public void Resume()
    {
        lock (PauseLock)
        {
            PauseRequested = false;
            DownloaderService?.Resume();
        }
    }

    /**
     * 取消下载
     */
    public void Cancel()
    {
        lock (PauseLock)
        {
            CancelRequested = true;
            PauseRequested = false;
            DownloaderService?.CancelAsync();
        }
        CancelSource.Cancel();
    }

    /**
     * 清理下载临时文件，删除损坏或不完整的断点续传数据
     * @param destinationPath 目标文件路径
     */
    public static void CleanupTempFile(string destinationPath)
    {
        var tempPath = destinationPath + TemporaryFileExtension;
        try
        {
            if (!File.Exists(tempPath))
            {
                return;
            }
            File.Delete(tempPath);
            Log.Information("Cleaned download temp file: {Path}", tempPath);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to clean download temp file: {Path}", tempPath);
        }
    }
}

/**
 * 创建下载任务的相关参数
 */
public class EntityDownloadQuery
{

    /**
     * 下载临时文件后缀，Downloader 会先写入该后缀的临时文件，完成后再重命名为目标文件
     */
    protected const string TemporaryFileExtension = ".download";

    /**
     * 下载URL
     */
    [JsonPropertyName("url")]
    public required string Url { get; init; }

    /**
     * 下载目标路径
     */
    [JsonPropertyName("destination_path")]
    public required string DestinationPath { get; init; }

    /**
     * 下载进度更新事件
     */
    public Action<double>? ProgressChanged = null;

    /**
     * 开始下载当前任务
     * @param downloadGroup 所属下载任务组，传入后会加入该组
     * @return 是否下载成功
     */
    public async Task<bool> DownloadAsync(EntityDownloadGroup? downloadGroup = null)
    {
        return await DownloadAsync(this, downloadGroup);
    }

    /**
     * 以查询参数创建或复用下载实体后开始下载
     * @param downloadQuery 下载任务参数
     * @param downloadGroup 所属下载任务组
     * @return 是否下载成功
     */
    private static async Task<bool> DownloadAsync(EntityDownloadQuery downloadQuery, EntityDownloadGroup? downloadGroup = null)
    {
        if (downloadQuery is EntityDownload download)
        {
            return await DownloadAsync(download, downloadGroup);
        }
        var entityDownload = new EntityDownload
        {
            Url = downloadQuery.Url,
            DestinationPath = downloadQuery.DestinationPath
        };
        return await DownloadAsync(entityDownload, downloadGroup);
    }

    /**
     * 使用 Downloader 服务执行下载，并同步暂停/取消状态
     * @param entityDownload 下载任务实体
     * @param downloadGroup 所属下载任务组
     * @return 是否下载成功
     */
    private static async Task<bool> DownloadAsync(EntityDownload entityDownload, EntityDownloadGroup? downloadGroup = null)
    {
        try
        {
            Log.Information("Downloading {Url}", entityDownload.Url);

            // 下载任务源
            var tcs = new TaskCompletionSource<bool>();

            // 下载配置
            var downloadOpt = new DownloadConfiguration
            {
                // ChunkCount = 1, // 设置并发块数
                MaxTryAgainOnFailure = 3, // 下载失败后重试次数
                // ParallelDownload = true, // 启用并行下载 [ChunkCount]
                EnableAutoResumeDownload = true, // 启用自动续传功能
                // 下载失败时清空分块数据，避免损坏的续传数据影响下一轮重试
                ClearPackageOnCompletionWithFailure = true,
                // 与临时文件清理逻辑保持同一后缀
                DownloadFileExtension = TemporaryFileExtension
                // HttpClientTimeout = 60_000, // 请求超时 1 分钟，防止弱网下无限等待
                // BlockTimeout = 15_000 // 单块读取超时 15 秒，防止连接停滞导致下载卡死
            };

            // 下载服务
            var downloader = new DownloadService(downloadOpt);

            // 无论是否复用实体，都指向本次下载服务，防止暂停/删除操作作用于旧实例
            lock (entityDownload.PauseLock)
            {
                entityDownload.DownloaderService = downloader;
                // 下载服务创建前已请求取消时，不再开始下载
                if (entityDownload.CancelRequested)
                {
                    throw new TaskCanceledException();
                }
                // 下载服务创建前已请求暂停时，在服务创建后立即暂停
                if (entityDownload.PauseRequested)
                {
                    downloader.Pause();
                }
            }

            // 注册进度更新事件
            downloader.DownloadProgressChanged += (_, e) =>
            {
                entityDownload.SetDownloadProgress(e.ProgressPercentage);
            };

            // 注册下载结束事件
            downloader.DownloadFileCompleted += (_, e) =>
            {
                if (e.Error is not null)
                {
                    // 下载失败
                    Log.Error(e.Error, "Download failed for {Url}", entityDownload.Url);
                    entityDownload.FailedReason = e.Error.Message;
                    tcs.TrySetException(e.Error);
                }
                else if (e.Cancelled)
                {
                    // 下载取消
                    Log.Information("Download canceled: {Url}", entityDownload.Url);
                    entityDownload.FailedReason = "Download canceled";
                    tcs.TrySetCanceled();
                }
                else
                {
                    // 下载成功
                    entityDownload.FailedReason = string.Empty;
                    tcs.TrySetResult(true);
                }
            };
            downloadGroup?.Add(entityDownload);
            // 启动前再次确认未取消，避免取消请求落在服务创建之后、下载开始之前
            entityDownload.CancelSource.Token.ThrowIfCancellationRequested();
            // 开始下载
            await downloader.DownloadFileTaskAsync(entityDownload.Url, entityDownload.DestinationPath, entityDownload.CancelSource.Token);
            // 等待下载完成
            return await tcs.Task;
        }
        catch (OperationCanceledException)
        {
            Log.Information("Download canceled: {Url}", entityDownload.Url);
            throw;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Download failed for {Url}", entityDownload.Url);
            throw;
        }
    }

}

/**
 * 下载任务组
 */
public class EntityDownloadGroup
{

    /**
     * 任务组ID
     */
    [JsonPropertyName("id")]
    public Guid Id { get; init; } = Guid.NewGuid();

    /**
     * 下载任务列表
     */
    [JsonPropertyName("items")]
    public List<EntityDownload> Items { get; init; } = [];

    /**
     * 任务组总进度（百分比），为各下载任务进度的平均值
     */
    [JsonPropertyName("completed_progress")]
    public double CompletedProgress => GetGroupProgress();

    /**
     * 任务组进度锁，防止同时修改并读取
     */
    private readonly Lock _lock = new();

    /**
     * 获取任务组进度
     * @return 任务组进度
     */
    private double GetGroupProgress()
    {
        lock (_lock)
        {
            // 任务组为空时返回 0，避免除零得到 NaN
            if (Items.Count is 0)
            {
                return 0;
            }
            // 计算所有下载任务的总进度
            var totalProgress = Items.Sum(entityDownload => entityDownload.GetDownloadProgress());
            // 计算平均进度
            var averageProgress = totalProgress / Items.Count;
            // 返回平均进度
            return averageProgress;
        }
    }

    /**
     * 已完成任务数
     */
    [JsonPropertyName("completed_count")]
    public int CompletedCount => GetCompletedCount();

    /**
     * 获取已完成任务数
     * @return 已完成任务数
     */
    private int GetCompletedCount()
    {
        lock (_lock)
        {
            // 计算已完成任务数
            var completedCount = Items.Count(entityDownload => entityDownload.GetDownloadProgress() >= 100);
            // 返回已完成任务数
            return completedCount;
        }
    }

    /**
     * 安全添加到任务组
     */
    public void Add(EntityDownload entityDownload)
    {
        lock (_lock)
        {
            Items.Add(entityDownload);
        }
    }

    /**
     * 清空任务组，重试前调用，避免上一次尝试的任务重复累计
     */
    public void Clear()
    {
        lock (_lock)
        {
            Items.Clear();
        }
    }

}

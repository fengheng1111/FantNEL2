using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Models.MainQueueTask;

/**
 * 队列任务项，支持子任务、进度更新以及资源的下载与解压
 */
public class EntityMainQueueTaskItem
{
    /**
     * 任务名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /**
     * 任务进度
     */
    [JsonPropertyName("progress")]
    public double Progress { get; set; }

    /**
     * 子任务列表
     */
    [JsonPropertyName("items")]
    // ReSharper disable once CollectionNeverQueried.Global
    public List<EntityMainQueueTaskItem> Items { get; set; } = [];

    /**
     * 是否已暂停
     */
    private volatile bool _paused;

    /**
     * 是否已取消
     */
    private volatile bool _cancelled;

    /**
     * 当前正在下载的资源
     */
    private volatile EntityDownload? _download;

    /**
     * 任务进度锁
     */
    private readonly Lock _lock = new();

    /**
     * 下载串行化信号量，保证同一任务项同时只有一个下载
     */
    private readonly SemaphoreSlim _downloadSemaphore = new(1, 1);

    /**
     * 设置下载进度（小数）
     * @param progress 进度值
     */
    public void SetDownloadProgress(double progress)
    {
        lock (_lock)
        {
            Progress = progress;
        }
    }

    /**
     * 设置下载进度（百分比）
     * @param progress 进度值
     */
    public void SetDownloadProgress(int progress)
    {
        lock (_lock)
        {
            Progress = progress;
        }
    }

    /**
     * 暂停任务，使用下载器原生暂停，真正停止资源传输
     */
    protected void Pause()
    {
        EntityMainQueueTaskItem[] items;
        lock (_lock)
        {
            _paused = true;
            items = [.. Items];
        }
        // 暂停当前正在下载的资源
        _download?.Pause();
        // 递归暂停子任务
        foreach (var item in items)
        {
            item.Pause();
        }
    }

    /**
     * 继续任务
     */
    protected void Resume()
    {
        EntityMainQueueTaskItem[] items;
        lock (_lock)
        {
            _paused = false;
            items = [.. Items];
        }
        // 继续当前正在下载的资源
        _download?.Resume();
        // 递归继续子任务
        foreach (var item in items)
        {
            item.Resume();
        }
    }

    /**
     * 取消任务，正在下载的资源会被真正取消
     */
    protected void Cancel()
    {
        EntityMainQueueTaskItem[] items;
        lock (_lock)
        {
            _cancelled = true;
            _paused = false;
            items = [.. Items];
        }
        // 取消当前正在下载的资源
        _download?.Cancel();
        // 递归取消子任务
        foreach (var item in items)
        {
            item.Cancel();
        }
    }

    /**
     * 添加子任务项
     */
    public EntityMainQueueTaskItem AddItem(EntityMainQueueTaskItem item)
    {
        lock (_lock)
        {
            // 父任务已取消或已暂停时，新子任务继承对应状态
            item._cancelled = _cancelled;
            item._paused = _paused;
            Items.Add(item);
        }
        return item;
    }

    /**
     * 下载资源到指定文件路径，会创建新子任务项
     * @param url 资源URL
     * @param filePath 目标文件完整路径
     */
    public async Task DownloadAsyncA(string url, string filePath)
    {
        var fileName = Path.GetFileName(filePath);
        var resourcePath = Path.GetDirectoryName(filePath);
        ErrorCodes.FileFormat.IsNull(resourcePath, filePath);
        await DownloadAsyncA(fileName, url, fileName, resourcePath);
    }

    /**
     * 下载资源到指定目录
     * @param url 资源URL
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     * @return 下载完成后的文件路径
     */
    public async Task<string> DownloadAsync(string url, string fileName, string resourcePath)
    {
        return await DownloadAsync(this, url, fileName, resourcePath);
    }

    /**
     * 下载资源并创建带显示名称的子任务项
     * @param showName 显示名称
     * @param url 资源URL
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     * @return 下载完成后的文件路径
     */
    private async Task<string> DownloadAsyncA(string showName, string url, string fileName, string resourcePath)
    {
        // 添加队列任务项
        var subTaskItem = AddItem(new EntityMainQueueTaskItem
        {
            Name = "Download: " + showName
        });
        // 下载资源
        return await DownloadAsync(subTaskItem, url, fileName, resourcePath);
    }

    /**
     * 使用指定子任务项下载资源
     * @param subTaskItem 子任务项
     * @param url 资源URL
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     * @return 下载完成后的文件路径
     */
    private static async Task<string> DownloadAsync(EntityMainQueueTaskItem subTaskItem, string url, string fileName, string resourcePath)
    {
        // 已取消的任务不再开始下载
        if (subTaskItem._cancelled)
        {
            throw new TaskCanceledException();
        }
        // 同一任务项串行下载，避免 _download 被并发覆盖
        await subTaskItem._downloadSemaphore.WaitAsync();
        try
        {
            // 等待信号量期间可能已被取消
            if (subTaskItem._cancelled)
            {
                throw new TaskCanceledException();
            }
            // 创建资源目录，如果不存在则创建
            Directory.CreateDirectory(resourcePath);
            // 文件路径
            var filePath = Path.Combine(resourcePath, fileName);
            // 创建下载组
            var downloadGroup = new EntityDownloadGroup();
            // 下载资源
            var entityDownload = new EntityDownload
            {
                Url = url,
                DestinationPath = filePath,
                ProgressChanged = progress =>
                {
                    Log.Information("{Name} [{Progress}%]", subTaskItem.Name, progress);
                    subTaskItem.SetDownloadProgress(progress);
                }
            };
            // 记录当前下载资源，供暂停/取消使用
            subTaskItem._download = entityDownload;
            // 记录后任务可能已被取消或暂停
            if (subTaskItem._cancelled)
            {
                entityDownload.Cancel();
            }
            else if (subTaskItem._paused)
            {
                entityDownload.Pause();
            }
            // 下载资源
            await entityDownload.DownloadAsync(downloadGroup);
            return filePath;
        }
        finally
        {
            // 释放当前下载引用并允许下一个下载开始
            subTaskItem._download = null;
            subTaskItem._downloadSemaphore.Release();
        }
    }

    /**
     * 下载资源并解压
     * @param showName 显示名称
     * @param url 资源URL
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     */
    public async Task DownloadAndExtractAsync(string showName, string url, string fileName, string resourcePath)
    {
        // 下载并返回文件路径
        var filePath = await DownloadAsyncA(showName, url, fileName, resourcePath);
        // 解压压缩包
        await ExtractAsync(showName, filePath, resourcePath);
    }

    /**
     * 下载资源并解压
     * @param url 资源URL
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     */
    public async Task DownloadAndExtractAsync(string url, string fileName, string resourcePath)
    {
        // 下载并返回文件路径
        var filePath = await DownloadAsync(url, fileName, resourcePath);
        // 解压压缩包
        await ExtractAsync(filePath, resourcePath);
    }

    /**
     * 解压到指定目录
     * @param filePath 压缩包文件路径
     * @param resourcePath 资源目录路径
     */
    private async Task ExtractAsync(string filePath, string resourcePath)
    {
        await ExtractAsync(Name, filePath, resourcePath);
    }

    /**
     * 解压到指定目录
     * @param showName 显示名称
     * @param filePath 压缩包文件路径
     * @param resourcePath 资源目录路径
     */
    private async Task ExtractAsync(string showName, string filePath, string resourcePath)
    {
        // 添加队列任务项
        var subTaskItem = AddItem(new EntityMainQueueTaskItem
        {
            Name = "Extract: " + showName
        });

        // 解压压缩包
        await CompressionUtil.ExtractCompressedFileAsync(filePath, resourcePath, progress =>
        {
            Log.Information("{Name} [{Progress}%]", subTaskItem.Name, progress);
            subTaskItem.SetDownloadProgress(progress);
        });

        // 删除压缩包
        File.Delete(filePath);
    }
}

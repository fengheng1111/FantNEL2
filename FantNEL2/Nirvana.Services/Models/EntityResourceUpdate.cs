using System;
using System.IO;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Serilog;

namespace Nirvana.Services.Models;

/**
 * 资源更新项
 * 描述单个资源文件的相对路径、下载地址与 SHA256 校验值
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityResourceUpdate
{

    /**
     * 相对基础目录的文件路径
     */
    [JsonPropertyName("path")]
    public required string FileBasePath { get; set; }

    /**
     * 文件下载地址
     */
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    /**
     * 文件SHA256
     */
    [JsonPropertyName("sha256")]
    public required string Sha256 { get; set; }

    /**
     * 自动检查文件是否需要更新，需要更新时自动下载文件
     * @param basePath 基础目录路径
     * @param downloadGroup 下载任务组
     * @param progressChanged 下载进度变化回调
     * @return 文件是否已就绪（校验通过或下载校验成功）
     */
    private async Task<bool> AutoCheckUpdateAsync(string basePath, EntityDownloadGroup downloadGroup, Action<double>? progressChanged = null)
    {
        // 完整文件路径
        var destinationPath = Path.Combine(basePath, FileBasePath);
        // 创建下载任务
        var download = new EntityDownload
        {
            Url = Url,
            DestinationPath = destinationPath,
            ProgressChanged = progressChanged
        };
        // 文件不存在，直接下载
        if (!File.Exists(destinationPath))
        {
            return await DownloadAndVerifyAsync(download, downloadGroup);
        }
        // 文件存在，检查SHA256是否匹配
        if (await VerifySha256Async(destinationPath))
        {
            // 文件SHA256匹配，无需下载
            downloadGroup.Add(download);
            download.SetDownloadProgress(100);
            return true;
        }
        // 文件SHA256不匹配，删除旧文件，防止续传损坏内容或占用文件句柄导致卡死
        File.Delete(destinationPath);
        // 重新下载文件
        return await DownloadAndVerifyAsync(download, downloadGroup);
    }

    /**
     * 下载文件并复检SHA256，失败时清理下载残留
     * @param download 下载任务
     * @param downloadGroup 下载任务组
     * @return 下载并复检是否成功
     */
    private async Task<bool> DownloadAndVerifyAsync(EntityDownload download, EntityDownloadGroup downloadGroup)
    {
        if (!await download.DownloadAsync(downloadGroup))
        {
            EntityDownload.CleanupTempFile(download.DestinationPath);
            return false;
        }
        // 下载完成后复检，防止响应被篡改或内容不完整
        if (await VerifySha256Async(download.DestinationPath))
        {
            return true;
        }
        // 校验失败的文件不可用，删除后交由下一轮重试
        TryDeleteFile(download.DestinationPath);
        EntityDownload.CleanupTempFile(download.DestinationPath);
        return false;
    }

    /**
     * 校验文件SHA256是否与远端一致，读取失败按不一致处理
     * @param filePath 文件路径
     * @return 校验是否一致，读取或计算失败时返回 false
     */
    private async Task<bool> VerifySha256Async(string filePath)
    {
        try
        {
            var fileSha256 = await Tools.ComputeSha256Async(filePath);
            return Sha256.Equals(fileSha256, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[资源更新] 校验文件SHA256失败: {Path}", filePath);
            return false;
        }
    }

    /**
     * 删除文件，失败时仅记录警告日志
     * @param filePath 文件路径
     */
    private static void TryDeleteFile(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[资源更新] 删除文件失败: {Path}", filePath);
        }
    }

    /**
     * 校验并下载全部资源文件，确保文件存在且 SHA256 匹配
     * 每轮重试前清空下载任务组，最多 5 轮；全部成功后触发一次进度回调并返回
     * @param entityUpdates 资源更新配置列表
     * @param basePath 基础目录路径
     * @param downloadGroup 下载任务组，用于记录下载进度
     * @param progressChanged 进度变化回调，下载过程中及全部完成后触发
     * @throws ErrorCodes.DownloadFailed 重试 5 轮后仍有文件失败时抛出
     */
    public static async Task AutoCheckUpdateAsync(EntityResourceUpdate[] entityUpdates, string basePath, EntityDownloadGroup downloadGroup, Action? progressChanged = null)
    {
        const int maxAttempts = 5;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            // 每轮重试前清空任务组，避免上一轮的条目累计导致进度显示失真
            downloadGroup.Clear();
            var hasFailure = false;
            foreach (var entityUpdate in entityUpdates)
            {
                var destinationPath = Path.Combine(basePath, entityUpdate.FileBasePath);
                var success = false;
                Exception? error = null;
                try
                {
                    // 下载失败会抛出异常，返回 false 的场景同样视为失败
                    success = await entityUpdate.AutoCheckUpdateAsync(basePath, downloadGroup, _ =>
                    {
                        progressChanged?.Invoke();
                    });
                }
                catch (Exception ex)
                {
                    error = ex;
                }
                if (success)
                {
                    continue;
                }
                hasFailure = true;
                // 清理断点续传残留，避免下一轮从损坏的内容继续续传
                EntityDownload.CleanupTempFile(destinationPath);
                if (error is null)
                {
                    Log.Error("[资源更新] 第 {Attempt}/{MaxAttempts} 轮失败: {Path}", attempt, maxAttempts, destinationPath);
                }
                else
                {
                    // 单个文件下载失败，记录并进入下一轮重试
                    Log.Error(error, "[资源更新] 第 {Attempt}/{MaxAttempts} 轮下载失败: {Path}", attempt, maxAttempts, destinationPath);
                }
            }
            // 有文件下载失败，继续重试
            if (hasFailure)
            {
                continue;
            }
            // 防止变成 99.99 状态
            progressChanged?.Invoke();
            return;
        }
        throw ErrorCodes.DownloadFailed.ThrowException();
    }

}

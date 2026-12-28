using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Models;
using Nirvana.Main.Models.Launcher;
using Nirvana.Main.Models.MainQueueTask;
using Serilog;

namespace Nirvana.Main.Services;

/**
 * 游戏资源准备服务
 * 负责版本 JSON 读取与规范化、基础资源/登录补丁下载，供启动代理使用
 */
public class GameSetupService
{

    /**
     * 启动配置
     */
    [JsonPropertyName("launcher")]
    public required EntityLauncher Launcher { get; init; }

    /**
     * 主队列任务
     */
    public required EntityMainQueueTask MainQueueTask;

    /**
     * 获取版本 JSON 文件路径
     * @param version 版本号
     * @return 版本 JSON 文件路径
     */
    public static string GetVersionPath(string version)
    {
        var versionPath = Path.Combine(PathUtil.GameVersionPath, version, version + ".json");
        return versionPath;
    }

    /**
     * 获取游戏版本 JSON 对象
     * 读取版本文件并按宽松模式解析，递归移除重复键
     * 调用方需持有 gameVersionId 资源锁
     * @param version 版本号
     * @return 游戏版本 JSON 对象
     */
    private static async Task<JsonObject> GetVersionObj(string version)
    {
        var versionPath = GetVersionPath(version);

        // 读取版本 JSON 文件
        var versionJsonStr = await File.ReadAllTextAsync(versionPath);

        // JsonObject 不支持重复键，解析时保留同名键的最后一个值
        using var document = JsonDocument.Parse(versionJsonStr, new JsonDocumentOptions
        {
            AllowTrailingCommas = true
        });

        // 递归移除重复键
        return RemoveDuplicateJsonKeys(document.RootElement) as JsonObject ?? throw ErrorCodes.FileFormat.ThrowException(versionPath);
    }

    /**
     * 修复版本目录中非严格 JSON 的版本文件
     * 盒子下发的版本 JSON 可能带尾随逗号；FCL 等启动器的 Gson 会把尾随逗号解析成 null 库，
     * 随后 LibraryAnalyzer 对 null 调用 getGroupId() 导致空指针崩溃
     * 修复时会按宽松模式解析、移除重复键并规范化回写
     */
    protected static async Task NormalizeVersionJsonFilesAsync()
    {
        if (!Directory.Exists(PathUtil.GameVersionPath))
        {
            return;
        }
        foreach (var directory in Directory.EnumerateDirectories(PathUtil.GameVersionPath))
        {
            var version = Path.GetFileName(directory);
            var versionPath = Path.Combine(directory, version + ".json");
            if (!File.Exists(versionPath))
            {
                continue;
            }
            try
            {
                var jsonText = await File.ReadAllTextAsync(versionPath);
                // 严格 JSON 不需要处理
                try
                {
                    using var _ = JsonDocument.Parse(jsonText);
                    continue;
                }
                catch (JsonException)
                {
                    // 非严格 JSON，按宽松模式解析后规范化回写
                }
                using var document = JsonDocument.Parse(jsonText, new JsonDocumentOptions
                {
                    AllowTrailingCommas = true
                });
                if (RemoveDuplicateJsonKeys(document.RootElement) is not JsonObject versionObj)
                {
                    continue;
                }
                // 先写临时文件再替换，避免其它读取方看到半截内容
                var tempPath = versionPath + ".tmp";
                await File.WriteAllTextAsync(tempPath, versionObj.ToJsonString(new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
                File.Move(tempPath, versionPath, true);
                Log.Information("已修复非严格 JSON 版本文件：{Path}", versionPath);
            }
            catch (Exception e)
            {
                Log.Warning(e, "修复版本 JSON 失败：{Path}", versionPath);
            }
        }
    }

    /**
     * 获取游戏版本 JSON 对象
     * 调用方需持有 gameVersionId 资源锁
     * @return 游戏版本 JSON 对象
     */
    protected async Task<JsonObject> GetVersionObj()
    {
        var versionObj = await GetVersionObj(Launcher.GameVersion);
        return versionObj;
    }

    /**
     * 递归移除 JSON 元素中的重复键
     * @param element JSON 元素
     * @return 移除重复键后的 JSON 元素
     */
    private static JsonNode? RemoveDuplicateJsonKeys(JsonElement element)
    {
        // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    var jsonObject = new JsonObject();
                    foreach (var property in element.EnumerateObject())
                    {
                        jsonObject[property.Name] = RemoveDuplicateJsonKeys(property.Value);
                    }
                    return jsonObject;
                }
            case JsonValueKind.Array:
                {
                    var jsonArray = new JsonArray();
                    foreach (var item in element.EnumerateArray())
                    {
                        jsonArray.Add(RemoveDuplicateJsonKeys(item));
                    }
                    return jsonArray;
                }
            default:
                return JsonNode.Parse(element.GetRawText());
        }
    }

    /**
     * 获取游戏版本ID
     * @return 游戏版本ID（1.8.9 > 1008009）
     */
    protected int GetGameVersionId()
    {
        return GameVersionUtil.GameVersionToId(Launcher.GameVersion);
    }

    /**
     * 下载游戏通用补丁并应用安装，完成后设置任务进度为 100%
     * @param name 资源名称
     * @param taskItem 队列任务项
     * @param url 资源URL
     * @param md5 资源MD5值
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     */
    protected static async Task DownloadGamePatchAndApplyAndSetProgress(string name, EntityMainQueueTaskItem taskItem, string url, string md5, string fileName, string resourcePath)
    {
        // 下载游戏通用补丁，并应用安装
        await DownloadGamePatchAndApply(name, taskItem, url, md5, fileName, resourcePath);
        // 设置任务进度为100%
        taskItem.SetDownloadProgress(100);
    }

    /**
     * 下载并解压游戏通用补丁，同时更新 MD5 记录
     * @param showName 显示名称
     * @param name 资源名称
     * @param taskItem 队列任务项
     * @param url 资源URL
     * @param md5 资源MD5值
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     */
    protected static async Task DownloadGamePatchAndApplyA(string showName, string name, EntityMainQueueTaskItem taskItem, string url, string md5, string fileName, string resourcePath)
    {
        // 下载游戏通用补丁，并应用安装
        await taskItem.DownloadAndExtractAsync(showName, url, fileName, resourcePath);
        // 更新MD5文件
        await UpdateMd5File(name, md5, resourcePath);
    }

    /**
     * 下载并解压游戏通用补丁，同时更新 MD5 记录
     * @param name 资源名称
     * @param taskItem 队列任务项
     * @param url 资源URL
     * @param md5 资源MD5值
     * @param fileName 资源文件名
     * @param resourcePath 资源目录路径
     */
    private static async Task DownloadGamePatchAndApply(string name, EntityMainQueueTaskItem taskItem, string url, string md5, string fileName, string resourcePath)
    {
        // 下载游戏通用补丁，并应用安装
        await taskItem.DownloadAndExtractAsync(url, fileName, resourcePath);
        // 更新MD5文件
        await UpdateMd5File(name, md5, resourcePath);
    }

    /**
     * 将资源 MD5 值写入指定目录下的 MD5 文件
     * @param name 资源名称，对应 {name}.md5 文件
     * @param md5 资源MD5值
     * @param resourcePath 资源目录路径
     */
    private static async Task UpdateMd5File(string name, string md5, string resourcePath)
    {
        // MD5文件路径
        var md5FilePath = Path.Combine(resourcePath, name + ".md5");
        // 更新MD5文件
        var md5Content = new EntityMd5S();
        md5Content.Add(md5);
        // 写入MD5值到文件
        await md5Content.WriteAllTextAsync(md5FilePath);
    }

    /**
     * 资源过期检测
     * 内部不加锁，调用方需持有对应资源锁
     * @param name 资源名称
     * @param resourcePath 资源目录路径
     * @param md5 资源MD5值
     * @return 是否过期，true表示过期，false表示未过期
     */
    protected static async Task<bool> CheckResourceExpiration(string name, string resourcePath, string md5)
    {
        try
        {
            // 检查资源是否存在MD5文件
            var md5FilePath = Path.Combine(resourcePath, name + ".md5");
            // 如果MD5文件不存在，认为资源过期
            if (!File.Exists(md5FilePath))
            {
                return true;
            }
            // 读取MD5文件内容
            var fileMd5 = await File.ReadAllTextAsync(md5FilePath);
            // 反序列化MD5文件内容
            var md5S = JsonSerializer.Deserialize<EntityMd5S>(fileMd5);
            // 如果MD5文件内容为空，认为资源过期
            if (md5S is null)
            {
                return true;
            }
            // 如果MD5值匹配，认为资源未过期
            return !md5S.Md5S.Contains(md5);
        }
        catch (Exception e)
        {
            Log.Warning(e, "检查资源过期时出错");
        }
        return true;
    }

}

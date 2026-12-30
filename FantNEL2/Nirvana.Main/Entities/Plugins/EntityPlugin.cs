using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Plugins;

/**
 * 插件信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityPlugin
{
    /**
     * 插件ID
     */
    [JsonPropertyName("id")]
    public required int Id { get; init; }

    /**
     * 插件名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /**
     * 插件版本
     */
    [JsonPropertyName("version")]
    public required string Version { get; init; }

    /**
     * 插件描述
     */
    [JsonPropertyName("description")]
    public required string Description { get; init; }

    /**
     * 插件标签
     */
    [JsonPropertyName("tag")]
    public required string Tag { get; init; }

    /**
     * 插件状态
     * 1:已启用 2:已禁用 3:已删除
     */
    [JsonPropertyName("status")]
    public required int Status { get; init; }

    /**
     * 是否官方插件
     * 1:官方插件 2:第三方插件
     */
    [JsonPropertyName("isOfficial")]
    public required int IsOfficial { get; init; }

    /**
     * 下载次数
     */
    [JsonPropertyName("downloadCount")]
    public required int DownloadCount { get; init; }

    /**
     * 作者名称
     */
    [JsonPropertyName("authorName")]
    public required string AuthorName { get; init; }

    /**
     * 插件下载地址
     */
    [JsonPropertyName("downloadUrl")]
    public required string DownloadUrl { get; init; }

    /**
     * 插件文件 SHA256 校验值
     */
    [JsonPropertyName("downloadSha256")]
    public required string DownloadSha256 { get; init; }

    /**
     * 插件文件大小（字节）
     */
    [JsonPropertyName("fileSize")]
    public required int? FileSize { get; init; }

    /**
     * 创建时间
     */
    [JsonPropertyName("createdAt")]
    public required string CreatedAt { get; init; }

    /**
     * 更新时间
     */
    [JsonPropertyName("updatedAt")]
    public required string UpdatedAt { get; init; }

    /**
     * 依赖插件列表
     */
    [JsonPropertyName("dependencies")]
    public required EntityPlugin[] Dependencies { get; init; }

}

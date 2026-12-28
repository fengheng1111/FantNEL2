using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Launcher;

/**
 * 服务器模组缓存项，对应资源目录下的 cache_mods.json
 */
public class EntityCacheMod
{
    /**
     * 模组文件路径（缓存中为文件名）
     */
    [JsonPropertyName("modPath")]
    public required string ModPath { get; set; }

    /**
     * 模组名称
     */
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /**
     * 模组ID，与模组文件名一致
     */
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    /**
     * 资源项 ID，对应文件名中第一个 @ 前的部分
     */
    [JsonPropertyName("iid")]
    public required string Iid { get; set; }

    /**
     * 模组文件 MD5（大写）
     */
    [JsonPropertyName("md5")]
    public required string Md5 { get; set; }

    /**
     * 模组版本
     */
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.GameResource;

/**
 * 游戏资源下载子实体
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityDownloadGameResourceSubEntity
{

    /**
     * 实体ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; init; }

    /**
     * 资源URL
     */
    [JsonPropertyName("res_url")]
    public required string ResUrl { get; init; }

    /**
     * 资源MD5
     */
    [JsonPropertyName("res_md5")]
    public required string ResMd5 { get; init; }

    /**
     * jar文件MD5
     */
    [JsonPropertyName("jar_md5")]
    public required string JarMd5 { get; init; }

    /**
     * 资源名称
     */
    [JsonPropertyName("res_name")]
    public required string ResName { get; init; }
}

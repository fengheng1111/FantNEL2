using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.ServerResource;

/**
 * 服务器资源下载请求
 */
public class EntityDownloadServerResourceRequest
{
    /**
     * 资源物品ID
     */
    [JsonPropertyName("item_id")]
    public required string ItemId { get; init; }

    /**
     * 返回数量，默认 0
     */
    [JsonPropertyName("length")]
    public int Length { get; set; } = 0;

    /**
     * 分页偏移量，默认 0
     */
    [JsonPropertyName("offset")]
    public int Offset { get; set; } = 0;
}

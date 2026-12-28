using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer;

/**
 * 租赁服列表请求
 */
public class EntityRentalServersRequest
{
    /**
     * 偏移量，服务端每页固定返回 10 条
     * 此参数不可靠，输入任意值都无效，服务端会返回随机列表
     */
    [JsonPropertyName("offset")]
    public int Offset { get; set; } = 0;

    /**
     * 排序类型，0 为默认排序
     */
    [JsonPropertyName("sort_type")]
    public int SortType { get; set; } = 0;

    /**
     * 服务器名称关键词，null 表示不过滤
     */
    [JsonPropertyName("world_name_key")]
    public string? WorldNameKey { get; set; }
}

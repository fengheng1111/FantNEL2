using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Detail;

/**
 * 网络服详情查询请求
 */
public class EntityNetServerDetailItemRequest
{
    /**
     * 服务器物品ID
     */
    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }
}

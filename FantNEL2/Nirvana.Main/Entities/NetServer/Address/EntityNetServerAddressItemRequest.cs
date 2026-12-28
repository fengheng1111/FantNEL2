using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Address;

/**
 * 网络服地址查询请求
 */
public class EntityNetServerAddressItemRequest
{
    /**
     * 服务器物品ID
     */
    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }
}

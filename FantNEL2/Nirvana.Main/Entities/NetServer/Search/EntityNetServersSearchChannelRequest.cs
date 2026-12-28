using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Search;

/**
 * 网络服搜索渠道资源查询请求
 */
public class EntityNetServersSearchChannelRequest
{
    /**
     * 服务器物品ID
     */
    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }

    /**
     * 渠道ID，默认 24
     */
    [JsonPropertyName("channel_id")]
    public string ChannelId { get; set; } = "24";
}

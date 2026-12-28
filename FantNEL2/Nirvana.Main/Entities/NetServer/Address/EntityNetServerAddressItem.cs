using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Address;

/**
 * 网络服地址信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServerAddressItem
{
    /**
     * 服务器IP
     */
    [JsonPropertyName("ip")]
    public required string Ip { get; set; }

    /**
     * 服务器端口
     */
    [JsonPropertyName("port")]
    public required int Port { get; set; }

    /**
     * 服务器状态，0 表示正常，非 0 表示维护中
     */
    [JsonPropertyName("game_status")]
    public required int GameStatus { get; set; }

    /**
     * 维护公告
     */
    [JsonPropertyName("announcement")]
    public string? Announcement { get; set; } = string.Empty;
}

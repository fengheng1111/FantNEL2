using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 多开启动项：账号、角色与线路的对应关系
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerMultiCharacterVo
{
    /**
     * 账号ID
     */
    [JsonPropertyName("accountId")]
    public required string AccountId { get; set; }

    /**
     * 角色ID
     */
    [JsonPropertyName("characterId")]
    public required string CharacterId { get; set; }

    /**
     * 该角色使用的线路 key，未传时使用整批默认线路
     */
    [JsonPropertyName("line")]
    public string? Line { get; set; }
}

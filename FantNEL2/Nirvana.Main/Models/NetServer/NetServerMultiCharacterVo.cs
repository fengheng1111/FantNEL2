using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.NetServer;

/**
 * 多开启动项：账号与角色的对应关系
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NetServerMultiCharacterVo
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
}

using System.Text.Json.Serialization;
using Nirvana.Main.Entities.NetServer.UserCharacters;

namespace Nirvana.Main.Models.NetServer;

/**
 * 多开管理中的账号信息，包含该账号在指定服务器下的角色列表
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NetServerMultiAccountVo
{
    /**
     * 账号ID
     */
    [JsonPropertyName("account_id")]
    public required string AccountId { get; set; }

    /**
     * 账号名称
     */
    [JsonPropertyName("account_name")]
    public required string AccountName { get; set; }

    /**
     * 该账号在服务器下的角色列表
     */
    [JsonPropertyName("characters")]
    public required EntityUserCharactersItem[] Characters { get; set; }
}

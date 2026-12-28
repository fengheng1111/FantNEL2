using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 多开管理中的账号信息，包含该账号在指定租赁服下的角色列表
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerMultiAccountVo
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
     * 该账号在租赁服下的角色列表
     */
    [JsonPropertyName("characters")]
    public required RentalServerPlayerVo[] Characters { get; set; }
}

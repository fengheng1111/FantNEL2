using System.Text.Json.Serialization;
using Nirvana.Common.Models.Main;

namespace Nirvana.Main.Models.Main;

/**
 * 本地保存的游戏账号
 */
public class EntityAccount : EntityAccountBase
{
    /**
     * 账户名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /**
     * 账户类型
     */
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    /**
     * 是否隐藏用户ID
     */
    [JsonPropertyName("hideUserId")]
    public bool HideUserId { get; set; }

    /**
     * 是否隐藏账号
     */
    [JsonPropertyName("hideAccount")]
    public bool HideAccount { get; set; }
}

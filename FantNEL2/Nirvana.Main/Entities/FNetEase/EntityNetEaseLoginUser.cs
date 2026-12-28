using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.FNetEase;

/**
 * 网易账号登录成功后的用户信息
 */
public class EntityNetEaseLoginUser
{
    /**
     * 网易用户ID
     */
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    /**
     * 网易用户令牌
     */
    [JsonPropertyName("token")]
    public required string Token { get; set; }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * OTP 认证成功后的用户信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityAuthenticationOtp
{
    /**
     * 账号ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 账号令牌
     */
    [JsonPropertyName("token")]
    public required string Token { get; set; }
}

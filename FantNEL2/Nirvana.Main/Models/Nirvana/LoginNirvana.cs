using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Nirvana;

/**
 * 涅槃账号登录响应
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class LoginNirvana
{
    /**
     * 登录令牌
     */
    [JsonPropertyName("token")]
    public required string Token { get; set; }
}

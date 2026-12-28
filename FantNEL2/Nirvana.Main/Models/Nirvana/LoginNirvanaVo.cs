using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Nirvana;

/**
 * 涅槃账号登录请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class LoginNirvanaVo
{
    /**
     * 账号
     */
    [JsonPropertyName("account")]
    public required string Account { get; set; }

    /**
     * 密码
     */
    [JsonPropertyName("password")]
    public required string Password { get; set; }
}

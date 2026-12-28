using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Nirvana;

/**
 * 涅槃账号登录请求
 */
public class LoginNirvanaDto
{
    /**
     * 涅槃账号
     */
    [JsonPropertyName("account")]
    public required string Account { get; set; }

    /**
     * 涅槃密码
     */
    [JsonPropertyName("password")]
    public required string Password { get; set; }

    /**
     * 登录模式，默认 fulcrum
     */
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "fantnel";
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.FNetEase;

/**
 * 网易短信验证码校验响应
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetEaseVerifySmsCode
{
    /**
     * 登录失败原因
     */
    [JsonPropertyName("reason")]
    public string? Reason { get; init; } = null;

    /**
     * 登录失败码
     */
    [JsonPropertyName("code")]
    public int? Code { get; init; } = null;

    /**
     * 验证 URL
     */
    [JsonPropertyName("verify_url")]
    public string? VerifyUrl { get; init; } = null;

    /**
     * 登录票据，通过后用于完成短信登录
     */
    [JsonPropertyName("ticket")]
    public string? Ticket { get; set; } = null;
}

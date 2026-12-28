using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.FNetEase;

/**
 * 网易账号登录响应
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetEaseLogin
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
     * 登录成功用户信息
     */
    [JsonPropertyName("user")]
    public EntityNetEaseLoginUser? User { get; set; } = null;
}

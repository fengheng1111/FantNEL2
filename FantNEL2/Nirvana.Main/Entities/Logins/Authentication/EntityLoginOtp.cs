using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * OTP 登录信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityLoginOtp
{
    /**
     * OTP 登录令牌
     */
    [JsonPropertyName("otp_token")]
    public required string OtpToken { get; set; }

    /**
     * OTP 登录 aid
     */
    [JsonPropertyName("aid")]
    public required int Aid { get; set; }

}

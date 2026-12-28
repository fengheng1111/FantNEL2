using System;
using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main.Models;

/**
 * 登录游戏账号请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class LoginGameAccountVo
{
    /**
     * 账户ID
     */
    [JsonPropertyName("id")]
    public required Guid Id { get; init; }

    /**
     * 会话ID
     */
    [JsonPropertyName("session_id")]
    public string? SessionId { get; set; }

    /**
     * 验证码
     */
    [JsonPropertyName("captcha")]
    public string? Captcha { get; set; }

    /**
     * 短信验证码
     */
    [JsonPropertyName("sms_code")]
    public string? SmsCode { get; set; }

    /**
     * 安全获取会话ID
     * @return 会话ID
     * @throws ErrorCodes.CaptchaNot 会话ID为空
     */
    public string GetSessionId()
    {
        return ErrorCodes.CaptchaNot.IsNullOrWhiteSpace(SessionId);
    }

    /**
     * 安全获取验证码
     * @return 验证码
     * @throws ErrorCodes.CaptchaNot 验证码为空
     */
    public string GetCaptcha()
    {
        return ErrorCodes.CaptchaNot.IsNullOrWhiteSpace(Captcha);
    }

    /**
     * 安全获取短信验证码
     * @return 短信验证码
     * @throws ErrorCodes.CaptchaNot 短信验证码为空
     */
    public string GetSmsCode()
    {
        return ErrorCodes.CaptchaNot.IsNullOrWhiteSpace(SmsCode);
    }
}

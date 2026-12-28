using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * 认证请求数据
 */
public class EntityAuthenticationData
{
    /**
     * 序列化后的认证设备详情
     */
    [JsonPropertyName("sa_data")]
    public string? SaData { get; set; }

    /**
     * sAuth 登录凭证原文
     */
    [JsonPropertyName("sauth_json")]
    public string? SAuth { get; set; }

    /**
     * 客户端版本信息
     */
    [JsonPropertyName("version")]
    public EntityAuthenticationVersion? Version { get; set; }

    /**
     * SDK 用户ID
     */
    [JsonPropertyName("sdkuid")]
    public string? SdkUid { get; set; }

    /**
     * OTP 登录返回的 aid
     */
    [JsonPropertyName("aid")]
    public string? Aid { get; set; }

    /**
     * 是否包含消息，默认 false
     */
    [JsonPropertyName("hasMessage")]
    public bool HasMessage { get; set; } = false;

    /**
     * 是否绑定 Gmail，默认 false
     */
    [JsonPropertyName("hasGmail")]
    public bool HasGmail { get; set; } = false;

    /**
     * OTP 登录令牌
     */
    [JsonPropertyName("otp_token")]
    public string? OtpToken { get; set; }

    /**
     * OTP 密码
     */
    [JsonPropertyName("otp_pwd")]
    public string? OtpPwd { get; set; }

    /**
     * 锁定时间戳
     */
    [JsonPropertyName("lock_time")]
    public long LockTime { get; set; }

    /**
     * 环境标识
     */
    [JsonPropertyName("env")]
    public string? Env { get; set; }

    /**
     * 最低引擎版本
     */
    [JsonPropertyName("min_engine_version")]
    public string? MinEngineVersion { get; set; }

    /**
     * 最低补丁版本
     */
    [JsonPropertyName("min_patch_version")]
    public string? MinPatchVersion { get; set; }

    /**
     * 验证状态，默认 0
     */
    [JsonPropertyName("verify_status")]
    public int VerifyStatus { get; set; } = 0;

    /**
     * UniSDK 登录信息 JSON
     */
    [JsonPropertyName("unisdk_login_json")]
    public string? UniSdkLoginJson { get; set; }

    /**
     * 账号令牌
     */
    [JsonPropertyName("token")]
    public string? Token { get; set; }

    /**
     * 是否注册，默认 true
     */
    [JsonPropertyName("is_register")]
    public bool IsRegister { get; set; } = true;

    /**
     * 实体/账号ID
     */
    [JsonPropertyName("entity_id")]
    public string? EntityId { get; set; }
}

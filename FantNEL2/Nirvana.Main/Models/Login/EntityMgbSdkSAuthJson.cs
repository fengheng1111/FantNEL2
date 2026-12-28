using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Login;

/**
 * 网易 SDK 登录鉴权参数（sAuth JSON 内容）
 * @param address 设备 IP，用作 ip 与 aim_info.aim
 */
public class EntityMgbSdkSAuthJson(string address = "127.0.0.1")
{

    /**
     * 时间戳（秒）
     */
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;

    /**
     * 用户ID
     */
    [JsonPropertyName("userid")]
    public string UserId { get; set; } = string.Empty;

    /**
     * 实名信息 JSON 字符串（默认仅 realname_type=0）
     */
    [JsonPropertyName("realname")]
    public string RealName { get; set; } = "{\"realname_type\":\"0\"}";

    /**
     * 游戏ID（默认 x19）
     */
    [JsonPropertyName("gameid")]
    public string GameId { get; set; } = "x19";

    /**
     * 登录渠道
     */
    [JsonPropertyName("login_channel")]
    public required string LoginChannel { get; set; }

    /**
     * 应用渠道
     */
    [JsonPropertyName("app_channel")]
    public required string AppChannel { get; set; }

    /**
     * 平台（默认 pc）
     */
    [JsonPropertyName("platform")]
    public string Platform { get; set; } = "pc";

    /**
     * SDK 用户ID
     */
    [JsonPropertyName("sdkuid")]
    public required string SdkUid { get; set; }

    /**
     * 会话ID
     */
    [JsonPropertyName("sessionid")]
    public required string SessionId { get; set; }

    /**
     * SDK 版本号
     */
    [JsonPropertyName("sdk_version")]
    public string SdkVersion { get; set; } = "1.0.0";

    /**
     * 设备唯一标识（随机生成）
     */
    [JsonPropertyName("udid")]
    public string Udid { get; set; } = Guid.NewGuid().ToString("N");

    /**
     * 设备ID（随机生成）
     */
    [JsonPropertyName("deviceid")]
    public string DeviceId { get; set; } = Guid.NewGuid().ToString("N");

    /**
     * 地区归属信息 JSON 字符串（aim 为设备 IP）
     */
    [JsonPropertyName("aim_info")]
    public string AimInfo { get; set; } = JsonSerializer.Serialize(new EntityMgbSdkSAuthAimInfo
    {
        Aim = address
    });

    /**
     * 客户端登录序列号（随机生成）
     */
    [JsonPropertyName("client_login_sn")]
    public string ClientLoginSn { get; set; } = Guid.NewGuid().ToString("N");

    /**
     * GAS 令牌
     */
    [JsonPropertyName("gas_token")]
    public string GasToken { get; set; } = string.Empty;

    /**
     * 来源平台（默认 pc）
     */
    [JsonPropertyName("source_platform")]
    public string SourcePlatform { get; set; } = "pc";

    /**
     * 客户端IP
     */
    [JsonPropertyName("ip")]
    public string Ip { get; set; } = address;

    /**
     * 访问令牌
     */
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;
}

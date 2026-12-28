using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Login;

/**
 * SAuth 中的地区归属信息（aim_info 字段内容）
 */
public class EntityMgbSdkSAuthAimInfo
{
    /**
     * 一级地区代码（默认 AS 亚洲）
     */
    [JsonPropertyName("code_1")]
    public EntityMgbSdkSAuthAimInfoCode Code1 { get; set; } = new()
    {
        Code = "AS",
        Names = new EntityMgbSdkSAuthAimInfoCodeNames("Asia")
    };

    /**
     * 二级地区代码（默认 CN 中国）
     */
    [JsonPropertyName("code_2")]
    public EntityMgbSdkSAuthAimInfoCode Code2 { get; set; } = new()
    {
        Code = "CN",
        Names = new EntityMgbSdkSAuthAimInfoCodeNames("China")
    };

    /**
     * 运营商信息（默认 ID 10086）
     */
    [JsonPropertyName("isp")]
    public EntityMgbSdkSAuthAimInfoIsp Isp { get; set; } = new()
    {
        Id = 10086,
        Names = new EntityMgbSdkSAuthAimInfoCodeNames()
    };

    /**
     * 目标服务器IP（默认 127.0.0.1）
     */
    [JsonPropertyName("aim")]
    public string Aim { get; set; } = "127.0.0.1";

    /**
     * 国家代码（默认 CN）
     */
    [JsonPropertyName("country")]
    public string Country { get; set; } = "CN";

    /**
     * 时区偏移（默认 +0800）
     */
    [JsonPropertyName("tz")]
    public string Tz { get; set; } = "+0800";

    /**
     * 时区标识
     */
    [JsonPropertyName("tzid")]
    public string Tzid { get; set; } = string.Empty;

}

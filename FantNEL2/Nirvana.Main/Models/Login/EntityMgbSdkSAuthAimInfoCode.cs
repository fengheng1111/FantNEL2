using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Login;

/**
 * 地区代码与名称
 */
public class EntityMgbSdkSAuthAimInfoCode
{
    /**
     * 地区代码
     */
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    /**
     * 地区名称（多语言）
     */
    [JsonPropertyName("names")]
    public required EntityMgbSdkSAuthAimInfoCodeNames Names { get; set; }
}

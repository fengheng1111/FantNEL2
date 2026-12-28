using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Login;

/**
 * 地区名称，目前仅包含英文名
 * @param en 英文名称
 */
public class EntityMgbSdkSAuthAimInfoCodeNames(string en = "")
{
    /**
     * 英文名称
     */
    [JsonPropertyName("en")]
    public string En { get; set; } = en;
}

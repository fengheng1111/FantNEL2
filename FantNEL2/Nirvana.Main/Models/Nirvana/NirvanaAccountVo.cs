using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Nirvana;

/**
 * 涅槃账号信息（前端展示用）
 */
public class NirvanaAccountVo
{
    /**
     * 剩余天数（天）
     */
    [JsonPropertyName("days")]
    public double Days { get; init; }

    /**
     * Nac4399 免费次数
     */
    [JsonPropertyName("nac4399Free")]
    public double Nac4399Free { get; set; }

    /**
     * Nac4399 剩余次数
     */
    [JsonPropertyName("nac4399Count")]
    public double Nac4399Count { get; set; }
}

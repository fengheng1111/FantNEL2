using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Nirvana;

/**
 * 涅槃账号信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NirvanaAccountInfo
{
    /**
     * 剩余天数
     */
    [JsonPropertyName("days")]
    public double Days { get; set; } = 0;

    /**
     * AI 额度（积分）
     */
    [JsonPropertyName("ai_points")]
    public double AiPoints { get; set; } = 0;

    /**
     * Nac4399 免费次数
     */
    [JsonPropertyName("nac4399Free")]
    public double Nac4399Free { get; set; } = 0;

    /**
     * Nac4399 剩余次数
     */
    [JsonPropertyName("nac4399_count")]
    public double Nac4399Count { get; set; } = 0;

}

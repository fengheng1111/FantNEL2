using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Nirvana;

/**
 * Nac4399 账号分配校验参数（极验验证结果）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class Nac4399ValidateVo
{
    /**
     * 验证批次标识
     */
    [JsonPropertyName("lot_number")]
    public required string LotNumber { get; init; }

    /**
     * 验证输出结果
     */
    [JsonPropertyName("captcha_output")]
    public required string CaptchaOutput { get; init; }

    /**
     * 验证通过令牌
     */
    [JsonPropertyName("pass_token")]
    public required string PassToken { get; init; }

    /**
     * 验证生成时间
     */
    [JsonPropertyName("gen_time")]
    public required string GenTime { get; init; }
}

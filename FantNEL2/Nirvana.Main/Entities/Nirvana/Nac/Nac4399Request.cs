using System.Text.Json.Serialization;
using Nirvana.Main.Models.Nirvana;

namespace Nirvana.Main.Entities.Nirvana.Nac;

/**
 * Nac4399 获取账号请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class Nac4399Request : Nac4399ValidateVo
{
    /**
     * 账号
     */
    [JsonPropertyName("account")]
    public required string Account { get; init; }

    /**
     * 账号凭证
     */
    [JsonPropertyName("token")]
    public required string Token { get; init; }
}

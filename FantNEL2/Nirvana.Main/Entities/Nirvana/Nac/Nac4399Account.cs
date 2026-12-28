using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Nirvana.Nac;

/**
 * Nac4399 账号池分配到的账号
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class Nac4399Account
{
    /**
     * 4399 账号
     */
    [JsonPropertyName("account")]
    public required string Account { get; init; }

    /**
     * 4399 密码
     */
    [JsonPropertyName("password")]
    public required string Password { get; init; }
}

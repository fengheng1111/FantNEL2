using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 预取地址请求，pwd 用于有密码的服务器
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerAddressRequestVo
{
    /**
     * 服务器密码，无密码时为空
     */
    [JsonPropertyName("pwd")]
    public string? Pwd { get; set; }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 启动租赁服代理请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerStartProxyVo
{
    /**
     * 角色ID
     */
    [JsonPropertyName("characterId")]
    public required string CharacterId { get; set; }

    /**
     * 服务器密码，无密码时为空
     */
    [JsonPropertyName("pwd")]
    public string? Pwd { get; set; }

    /**
     * 线路 key：default / cmcc / ctcc / cucc
     */
    [JsonPropertyName("line")]
    public string? Line { get; set; }
}

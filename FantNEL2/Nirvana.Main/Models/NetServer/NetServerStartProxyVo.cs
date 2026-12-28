using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.NetServer;

/**
 * 启动网络服代理请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NetServerStartProxyVo
{
    /**
     * 角色ID
     */
    [JsonPropertyName("characterId")]
    public required string CharacterId { get; set; }
}

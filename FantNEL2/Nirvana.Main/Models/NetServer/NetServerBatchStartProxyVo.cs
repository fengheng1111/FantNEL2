using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.NetServer;

/**
 * 批量启动代理请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NetServerBatchStartProxyVo
{
    /**
     * 要启动的角色项列表（含账号与角色）
     */
    [JsonPropertyName("characters")]
    public required NetServerMultiCharacterVo[] Characters { get; set; }
}

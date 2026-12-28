using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.NetServer;

/**
 * 网络服搜索请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class NetServerSearchVo
{
    /**
     * 搜索关键词
     */
    [JsonPropertyName("keyword")]
    public required string Keyword { get; set; }
}

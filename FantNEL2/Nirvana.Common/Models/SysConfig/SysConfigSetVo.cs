using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Nirvana.Common.Models.SysConfig;

// ReSharper disable once ClassNeverInstantiated.Global
/**
 * 设置系统配置的请求参数
 */
public class SysConfigSetVo
{
    /**
     * 配置名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 配置值
     */
    [JsonPropertyName("value")]
    public required JsonNode Value { get; set; }
}

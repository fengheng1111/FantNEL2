using System.Text.Json.Serialization;

namespace Nirvana.Services.Models;

/**
 * 应用更新配置
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityUpdate
{
    /**
     * 最新版本号
     */
    [JsonPropertyName("version")]
    public required string Version { get; set; }
}

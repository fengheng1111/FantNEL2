using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Plugins;

/**
 * 插件批量查询请求
 */
public class EntityPluginsQueriesRequest
{
    /**
     * 插件ID列表
     */
    [JsonPropertyName("pluginIds")]
    public required int[] PluginIds { get; set; }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Detail;

/**
 * 网络服支持的游戏版本项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServerDetailVersionItemItem
{
    /**
     * 游戏版本ID
     */
    [JsonPropertyName("mcversionid")]
    public required int McVersionId { get; set; }

    /**
     * 游戏版本名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

}

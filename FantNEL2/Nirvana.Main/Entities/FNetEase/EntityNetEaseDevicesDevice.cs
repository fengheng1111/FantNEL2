using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.FNetEase;

/**
 * 网易设备信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetEaseDevicesDevice
{
    /**
     * 设备id
     */
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    /**
     * 设备key
     */
    [JsonPropertyName("key")]
    public required string Key { get; set; }
}

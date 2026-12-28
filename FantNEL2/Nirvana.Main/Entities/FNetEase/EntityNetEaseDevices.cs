using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.FNetEase;

/**
 * 网易设备注册响应
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetEaseDevices
{
    /**
     * 设备信息
     */
    [JsonPropertyName("device")]
    public required EntityNetEaseDevicesDevice Device { get; set; }
}

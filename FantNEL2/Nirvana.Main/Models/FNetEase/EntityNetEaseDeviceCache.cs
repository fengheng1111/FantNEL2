using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.FNetEase;

/**
 * 网易邮箱登录设备缓存，持久化后供后续登录复用同一设备
 */
public class EntityNetEaseDeviceCache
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

    /**
     * 注册设备时使用的系统版本号
     */
    [JsonPropertyName("sv")]
    public string SystemVersion { get; set; } = string.Empty;
}

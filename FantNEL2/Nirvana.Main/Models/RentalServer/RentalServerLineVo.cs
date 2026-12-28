using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 线路项，供前端选择默认 / 移动 / 电信 / 联通
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerLineVo
{
    /**
     * 线路标识（default / cmcc / ctcc / cucc）
     */
    [JsonPropertyName("key")]
    public required string Key { get; set; }

    /**
     * 线路显示名称
     */
    [JsonPropertyName("label")]
    public required string Label { get; set; }

    /**
     * 线路服务器地址
     */
    [JsonPropertyName("host")]
    public required string Host { get; set; }

    /**
     * 线路服务器端口
     */
    [JsonPropertyName("port")]
    public required int Port { get; set; }
}

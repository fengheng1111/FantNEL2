using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.MgbSdks;

/**
 * MGB SDK 接口通用响应
 */
public class EntityMgbSdkBase
{
    /**
     * 业务状态码，200 表示成功，403 表示需要安全验证
     */
    [JsonPropertyName("code")]
    public required int Code { get; init; }

    /**
     * 状态描述
     */
    [JsonPropertyName("status")]
    public required string Status { get; init; }

    /**
     * 附加消息
     */
    [JsonPropertyName("msg")]
    public string? Message { get; init; }
}

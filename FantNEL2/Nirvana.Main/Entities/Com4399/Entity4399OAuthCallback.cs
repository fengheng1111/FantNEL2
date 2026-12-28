using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Com4399;

/**
 * 4399 OAuth 回调信息
 */
public class Entity4399OAuthCallback
{

    /**
     * 响应状态码
     */
    [JsonPropertyName("code")]
    public required string Code { get; init; }

    /**
     * 响应提示信息
     */
    [JsonPropertyName("message")]
    public required string Message { get; init; }

    /**
     * OAuth 回调结果地址，包含 client_id、state 等查询参数
     */
    [JsonPropertyName("result")]
    public required string Result { get; init; }

}

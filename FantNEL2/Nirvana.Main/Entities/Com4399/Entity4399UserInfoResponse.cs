using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Com4399;

/**
 * 4399 用户信息响应
 */
public class Entity4399UserInfoResponse
{

    /**
     * 响应状态码，"100" 表示登录成功
     */
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    /**
     * 响应提示信息
     */
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    /**
     * 用户信息结果
     */
    [JsonPropertyName("result")]
    public Entity4399UserInfoResult? Result { get; init; } = new();

}

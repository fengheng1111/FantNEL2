using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Com4399;

/**
 * 4399 用户信息结果
 */
public class Entity4399UserInfoResult
{
    /**
     * 4399 用户ID
     */
    [JsonPropertyName("uid")]
    public long Uid { get; set; }

    /**
     * 登录态，用于生成 sAuth 的会话ID
     */
    [JsonPropertyName("state")]
    public string State { get; set; } = string.Empty;
}

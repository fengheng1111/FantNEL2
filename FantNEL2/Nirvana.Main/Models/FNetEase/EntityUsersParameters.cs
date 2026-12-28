using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.FNetEase;

/**
 * 网易邮箱登录请求参数，整体加密后提交
 */
public class EntityUsersParameters
{
    /**
     * 密码（MD5 编码后的值）
     */
    [JsonPropertyName("password")]
    public required string Password { get; set; }

    /**
     * 用户唯一标识（本地持久化生成）
     */
    [JsonPropertyName("unique_id")]
    public required string Unique { get; set; }

    /**
     * 用户名（登录邮箱）
     */
    [JsonPropertyName("username")]
    public required string Username { get; set; }
}

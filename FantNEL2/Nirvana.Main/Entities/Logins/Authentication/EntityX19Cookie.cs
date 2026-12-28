using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * sAuth 中的 X19 Cookie 信息
 */
public class EntityX19Cookie
{

    /**
     * 登录渠道
     */
    [JsonPropertyName("login_channel")]
    public required string LoginChannel { get; init; }

    /**
     * 应用渠道
     */
    [JsonPropertyName("app_channel")]
    public required string AppChannel { get; init; }
}

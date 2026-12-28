using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * X19 Cookie 请求，用于携带 sAuth 登录凭证
 */
public class EntityX19CookieRequest
{
    /**
     * sAuth 登录凭证原文
     */
    [JsonPropertyName("sauth_json")]
    public required string SAuth { get; init; }
}

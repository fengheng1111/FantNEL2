using System.Text.Json.Serialization;
using Nirvana.Common.Configuration;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * 认证客户端版本信息
 */
public class EntityAuthenticationVersion
{
    /**
     * 客户端版本号，默认取最新版本
     */
    [JsonPropertyName("version")]
    public string Version { get; set; } = X19.GetLatestVersion();

    /**
     * 启动器 MD5
     */
    [JsonPropertyName("launcher_md5")]
    public string LauncherMd5 { get; set; } = string.Empty;

    /**
     * 更新器 MD5
     */
    [JsonPropertyName("updater_md5")]
    public string UpdaterMd5 { get; set; } = string.Empty;
}

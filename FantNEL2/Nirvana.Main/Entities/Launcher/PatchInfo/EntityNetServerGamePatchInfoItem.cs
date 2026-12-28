using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.PatchInfo;

/**
 * 游戏补丁资源信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServerGamePatchInfoItem
{
    /**
     * 补丁资源包URL
     */
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    /**
     * 补丁资源包MD5
     */
    [JsonPropertyName("md5")]
    public required string Md5 { get; set; }

    /**
     * 补丁资源包名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 登录补丁核心库名称
     */
    [JsonPropertyName("core_lib_name")]
    public required string CoreLibName { get; set; }

    /**
     * 登录补丁核心库MD5
     */
    [JsonPropertyName("core_lib_md5")]
    public required string CoreLibMd5 { get; set; }

    /**
     * 登录补丁核心库URL
     */
    [JsonPropertyName("core_lib_url")]
    public required string CoreLibUrl { get; set; }
}

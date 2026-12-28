using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.PatchInfo;

/**
 * 游戏补丁资源查询请求
 */
public class EntityNetServerGamePatchInfoRequest
{
    /**
     * 游戏版本ID，0 表示查询基础游戏资源
     */
    [JsonPropertyName("mc_version")]
    public required int McVersion { get; set; }
}

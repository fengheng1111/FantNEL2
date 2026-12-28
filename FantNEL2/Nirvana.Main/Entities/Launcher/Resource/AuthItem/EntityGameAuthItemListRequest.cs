using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.AuthItem;

/**
 * 游戏验证资源列表查询请求
 */
public class EntityGameAuthItemListRequest
{
    /**
     * 游戏版本ID
     */
    [JsonPropertyName("mc_version_id")]
    public required int GameVersionId { get; set; }

    /**
     * 游戏类型
     */
    [JsonPropertyName("game_type")]
    public required int GameType { get; set; }
}

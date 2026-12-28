using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.AuthItem;

/**
 * 游戏验证资源列表
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityGameAuthItemListItem
{
    /**
     * 游戏验证资源物品ID列表
     */
    [JsonPropertyName("iid_list")]
    public required long[] IidList { get; set; }
}

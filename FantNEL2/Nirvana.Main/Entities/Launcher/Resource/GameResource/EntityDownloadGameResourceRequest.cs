using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.GameResource;

/**
 * 游戏资源下载请求
 */
public class EntityDownloadGameResourceRequest
{
    /**
     * 物品ID列表
     */
    [JsonPropertyName("item_id_list")]
    public required string[] ItemIdList { get; init; }
}

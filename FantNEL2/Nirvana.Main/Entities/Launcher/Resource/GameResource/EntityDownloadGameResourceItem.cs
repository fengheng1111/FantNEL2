using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.GameResource;

/**
 * 游戏资源下载项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityDownloadGameResourceItem
{
    /**
     * 实体ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 物品ID
     */
    [JsonPropertyName("item_id")]
    public required string ItemId { get; set; }

    /**
     * 物品主类型ID
     */
    [JsonPropertyName("mtypeid")]
    public required int MTypeId { get; set; }

    /**
     * 子实体
     */
    [JsonPropertyName("sub_entities")]
    public required EntityDownloadGameResourceSubEntity[] SubEntities { get; init; }
}

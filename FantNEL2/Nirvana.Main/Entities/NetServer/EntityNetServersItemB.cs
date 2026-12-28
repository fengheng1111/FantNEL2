using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer;

/**
 * 网络服列表项（含标题图）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServersItemB
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; init; }

    /**
     * 服务器名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 开发者名称
     */
    [JsonPropertyName("developer_name")]
    public required string DeveloperName { get; set; }

    /**
     * 服务器简介
     */
    [JsonPropertyName("brief_summary")]
    public required string BriefSummary { get; set; }

    /**
     * 发布时间戳
     */
    [JsonPropertyName("publish_time")]
    public required int PublishTime { get; set; }

    /**
     * 在线人数（字符串）
     */
    [JsonPropertyName("online_count")]
    public required string OnlineCount { get; set; }

    /**
     * 服务器标题图URL
     */
    [JsonPropertyName("title_image_url")]
    public required string TitleImageUrl { get; init; }

    /**
     * 复制属性
     */
    public static EntityNetServersItemB Create(EntityNetServersItemA entityNetServersItem, string titleImageUrl = "")
    {
        return new EntityNetServersItemB
        {
            EntityId = entityNetServersItem.EntityId,
            Name = entityNetServersItem.Name,
            DeveloperName = entityNetServersItem.DeveloperName,
            BriefSummary = entityNetServersItem.BriefSummary,
            PublishTime = entityNetServersItem.PublishTime,
            OnlineCount = entityNetServersItem.OnlineCount.ToString(),
            TitleImageUrl = titleImageUrl
        };
    }

}

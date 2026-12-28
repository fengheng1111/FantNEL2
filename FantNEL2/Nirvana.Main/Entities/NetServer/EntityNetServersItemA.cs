using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer;

/**
 * 网络服列表项（基础信息）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServersItemA
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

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
     * 在线人数
     */
    [JsonPropertyName("online_count")]
    public required int OnlineCount { get; set; }

}

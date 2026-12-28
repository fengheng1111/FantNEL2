using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Detail;

/**
 * 网络服详情
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServerDetailItemItem
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 服务器描述
     */
    [JsonPropertyName("detail_description")]
    public required string DetailDescription { get; set; }

    /**
     * 服务器图片URL列表
     */
    [JsonPropertyName("brief_image_urls")]
    public required string[] BriefImageUrls { get; set; }

    /**
     * 编辑时间
     */
    [JsonPropertyName("edit_time")]
    public required int EditTime { get; set; }

    /**
     * 下载量
     */
    [JsonPropertyName("download_num")]
    public required long DownloadNum { get; set; }

    /**
     * 点赞量
     */
    [JsonPropertyName("like_num")]
    public required int LikeNum { get; set; }

    /**
     * 服务器类型
     */
    [JsonPropertyName("network_tag")]
    public required string NetworkTag { get; set; }

    /**
     * 服务器名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 服务器开发者名称
     */
    [JsonPropertyName("developer_name")]
    public required string DeveloperName { get; set; }

    /**
     * 游戏类型
     */
    [JsonPropertyName("master_type_id")]
    public required string MasterTypeId { get; set; }

    /**
     * 服务器摘要
     */
    [JsonPropertyName("brief_summary")]
    public required string BriefSummary { get; set; }

    /**
     * 发布时间
     */
    [JsonPropertyName("publish_time")]
    public required int PublishTime { get; set; }

    /**
     * 在线人数
     */
    [JsonPropertyName("online_count")]
    public required string OnlineCount { get; set; }

    /**
     * 服务器版本列表
     */
    [JsonPropertyName("mc_version_list")]
    public required EntityNetServerDetailVersionItemItem[] McVersionList { get; set; }

    /**
     * 服务器标签列表
     */
    [JsonPropertyName("tag_list")]
    public required EntityNetServerDetailTagItemItem[] TagList { get; set; }

}

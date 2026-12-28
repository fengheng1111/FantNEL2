using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Detail;

/**
 * 租赁服详情
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerDetailItem
{
    /**
     * 租赁服ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 世界ID
     */
    [JsonPropertyName("world_id")]
    public string WorldId { get; set; } = string.Empty;

    /**
     * 房主用户ID
     */
    [JsonPropertyName("owner_id")]
    public string OwnerId { get; set; } = string.Empty;

    /**
     * 世界名称
     */
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /**
     * 服务器展示名称
     */
    [JsonPropertyName("server_name")]
    public string ServerName { get; set; } = string.Empty;

    /**
     * 服务器简介
     */
    [JsonPropertyName("brief_summary")]
    public string BriefSummary { get; set; } = string.Empty;

    /**
     * 图标索引
     */
    [JsonPropertyName("icon_index")]
    public int IconIndex { get; set; }

    /**
     * 开服时间（秒级时间戳）
     */
    [JsonPropertyName("begin_time")]
    public long BeginTime { get; set; }

    /**
     * 游戏版本
     */
    [JsonPropertyName("mc_version")]
    public string McVersion { get; set; } = string.Empty;

    /**
     * 容量
     */
    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    /**
     * 在线人数
     */
    [JsonPropertyName("player_count")]
    public int PlayerCount { get; set; }

    /**
     * 点赞数
     */
    [JsonPropertyName("like_num")]
    public int LikeNum { get; set; }

    /**
     * 服务器类型
     */
    [JsonPropertyName("server_type")]
    public string ServerType { get; set; } = string.Empty;

    /**
     * 是否有密码，"1" 表示需要密码
     */
    [JsonPropertyName("has_pwd")]
    public string HasPwd { get; set; } = string.Empty;

    /**
     * 封面图URL
     */
    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    /**
     * 最低等级
     */
    [JsonPropertyName("min_level")]
    public int MinLevel { get; set; }

    /**
     * 服务器状态
     */
    [JsonPropertyName("status")]
    public int Status { get; set; }

    /**
     * 可见性
     */
    [JsonPropertyName("visibility")]
    public int Visibility { get; set; }

    /**
     * 是否开启 PVP
     */
    [JsonPropertyName("pvp")]
    public bool Pvp { get; set; }

    /**
     * 已启用组件
     */
    [JsonPropertyName("active_components")]
    public JsonElement[]? ActiveComponents { get; set; }

    /**
     * 待更新组件
     */
    [JsonPropertyName("update_active_components")]
    public JsonElement[]? UpdateActiveComponents { get; set; }
}

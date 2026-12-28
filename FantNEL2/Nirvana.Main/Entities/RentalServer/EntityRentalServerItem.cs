using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer;

/**
 * 租赁服列表项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerItem
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 世界名称（数字ID形式）
     */
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /**
     * 服务器展示名称
     */
    [JsonPropertyName("server_name")]
    public string ServerName { get; set; } = string.Empty;

    /**
     * 房主用户ID
     */
    [JsonPropertyName("owner_id")]
    public long OwnerId { get; set; }

    /**
     * 可见性
     */
    [JsonPropertyName("visibility")]
    public int Visibility { get; set; }

    /**
     * 服务器状态
     */
    [JsonPropertyName("status")]
    public int Status { get; set; }

    /**
     * 图标索引
     */
    [JsonPropertyName("icon_index")]
    public int IconIndex { get; set; }

    /**
     * 容量
     */
    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    /**
     * 游戏版本
     */
    [JsonPropertyName("mc_version")]
    public string McVersion { get; set; } = string.Empty;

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
     * 封面图
     */
    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    /**
     * 世界ID
     */
    [JsonPropertyName("world_id")]
    public string WorldId { get; set; } = string.Empty;

    /**
     * 最低等级
     */
    [JsonPropertyName("min_level")]
    public string MinLevel { get; set; } = "0";

    /**
     * 是否开启 PVP
     */
    [JsonPropertyName("pvp")]
    public bool Pvp { get; set; }

    /**
     * 简介
     */
    [JsonPropertyName("brief_summary")]
    public string BriefSummary { get; set; } = string.Empty;
}

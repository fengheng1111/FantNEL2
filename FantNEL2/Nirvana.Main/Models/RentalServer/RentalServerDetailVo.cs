using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 租赁服详情（面向前端）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerDetailVo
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
    public required string Name { get; set; }

    /**
     * 服务器展示名称
     */
    [JsonPropertyName("server_name")]
    public required string ServerName { get; set; }

    /**
     * 简介
     */
    [JsonPropertyName("brief_summary")]
    public required string BriefSummary { get; set; }

    /**
     * 封面图
     */
    [JsonPropertyName("image_url")]
    public required string ImageUrl { get; set; }

    /**
     * 游戏版本
     */
    [JsonPropertyName("mc_version")]
    public required string McVersion { get; set; }

    /**
     * 容量
     */
    [JsonPropertyName("capacity")]
    public required int Capacity { get; set; }

    /**
     * 在线人数
     */
    [JsonPropertyName("player_count")]
    public required int PlayerCount { get; set; }

    /**
     * 点赞数
     */
    [JsonPropertyName("like_num")]
    public required int LikeNum { get; set; }

    /**
     * 服务器类型
     */
    [JsonPropertyName("server_type")]
    public required string ServerType { get; set; }

    /**
     * "1" 表示需要密码
     */
    [JsonPropertyName("has_pwd")]
    public required string HasPwd { get; set; }

    /**
     * 最低等级
     */
    [JsonPropertyName("min_level")]
    public required int MinLevel { get; set; }

    /**
     * 是否开启 PVP
     */
    [JsonPropertyName("pvp")]
    public required bool Pvp { get; set; }

    /**
     * 开服时间（秒级时间戳）
     */
    [JsonPropertyName("begin_time")]
    public required long BeginTime { get; set; }

    /**
     * 服务器状态
     */
    [JsonPropertyName("status")]
    public required int Status { get; set; }

    /**
     * 可见性
     */
    [JsonPropertyName("visibility")]
    public required int Visibility { get; set; }

    /**
     * 世界ID
     */
    [JsonPropertyName("world_id")]
    public required string WorldId { get; set; }

    /**
     * 房主用户ID
     */
    [JsonPropertyName("owner_id")]
    public required string OwnerId { get; set; }

    /**
     * 房主名称
     */
    [JsonPropertyName("owner_name")]
    public string? OwnerName { get; set; }

    /**
     * 房主头像地址
     */
    [JsonPropertyName("owner_avatar")]
    public string? OwnerAvatar { get; set; }

    /**
     * 累计游玩秒数
     */
    [JsonPropertyName("play_seconds")]
    public long PlaySeconds { get; set; }

    /**
     * 最近游玩时间（秒级时间戳）
     */
    [JsonPropertyName("last_play_time")]
    public long LastPlayTime { get; set; }
}

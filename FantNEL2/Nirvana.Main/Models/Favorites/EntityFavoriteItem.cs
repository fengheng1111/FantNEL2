using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Favorites;

/**
 * 游玩收藏项
 * 保存收藏时的服务器快照，收藏页无需再请求详情
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityFavoriteItem
{
    /**
     * 收藏类型：netserver / rental
     */
    [JsonPropertyName("type")]
    public required string Type { get; set; }

    /**
     * 服务器ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }

    /**
     * 展示名称
     */
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /**
     * 副标题：网络服为开发者，租赁服为世界ID与服务器类型
     */
    [JsonPropertyName("subtitle")]
    public string Subtitle { get; set; } = string.Empty;

    /**
     * 简介
     */
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    /**
     * 封面
     */
    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    /**
     * 游戏版本
     */
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /**
     * 附加信息：在线人数或服务器类型
     */
    [JsonPropertyName("extra")]
    public string Extra { get; set; } = string.Empty;

    /**
     * 收藏时间（秒级时间戳）
     */
    [JsonPropertyName("favorited_at")]
    public long FavoritedAt { get; set; }
}

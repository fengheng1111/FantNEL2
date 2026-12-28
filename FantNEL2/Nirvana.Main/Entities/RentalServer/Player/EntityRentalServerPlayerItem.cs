using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Player;

/**
 * 租赁服角色（玩家）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerPlayerItem
{
    /**
     * 角色ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 租赁服ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }

    /**
     * 用户ID
     */
    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    /**
     * 角色名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 角色状态
     */
    [JsonPropertyName("status")]
    public int Status { get; set; }

    /**
     * 创建时间戳
     */
    [JsonPropertyName("create_ts")]
    public long CreateTime { get; set; }

    /**
     * 删除时间戳，0 表示未删除
     */
    [JsonPropertyName("delete_ts")]
    public long DeleteTime { get; set; }

    /**
     * 角色头像URL
     */
    [JsonPropertyName("headImage")]
    public string? HeadImage { get; set; }

    /**
     * 头像框ID
     */
    [JsonPropertyName("frame_id")]
    public string? FrameId { get; set; }

    /**
     * 成长值相关数据（原样 JSON 数组）
     */
    [JsonPropertyName("pe_growth")]
    public JsonElement[]? PeGrowth { get; set; }

    /**
     * 是否在线
     */
    [JsonPropertyName("is_online")]
    public bool IsOnline { get; set; }
}

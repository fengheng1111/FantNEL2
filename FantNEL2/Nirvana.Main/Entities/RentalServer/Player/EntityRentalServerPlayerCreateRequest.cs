using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Player;

/**
 * 创建租赁服角色请求
 * 字段与官方启动器创建角色时的请求体保持一致
 */
public class EntityRentalServerPlayerCreateRequest
{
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
     * 创建时间戳
     */
    [JsonPropertyName("create_ts")]
    public long CreateTime { get; set; }

    /**
     * 是否在线
     */
    [JsonPropertyName("is_online")]
    public bool IsOnline { get; set; }

    /**
     * 角色状态
     */
    [JsonPropertyName("status")]
    public int Status { get; set; }

    /**
     * 角色实体ID，创建时可为 null
     */
    [JsonPropertyName("entity_id")]
    public string? EntityId { get; set; }
}

using System.Text.Json.Serialization;
using Nirvana.Main.Entities.RentalServer.Player;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 租赁服角色项（面向前端，字段与网络服角色项保持相近）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerPlayerVo
{
    /**
     * 角色实体ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 角色名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 是否在线
     */
    [JsonPropertyName("is_online")]
    public required bool IsOnline { get; set; }

    /**
     * 角色头像地址
     */
    [JsonPropertyName("head_image")]
    public string? HeadImage { get; set; }

    /**
     * 角色状态
     */
    [JsonPropertyName("status")]
    public required int Status { get; set; }

    /**
     * 创建时间（秒级时间戳）
     */
    [JsonPropertyName("create_time")]
    public required long CreateTime { get; set; }

    /**
     * 由角色实体转换为前端角色项
     */
    public static RentalServerPlayerVo Create(EntityRentalServerPlayerItem item)
    {
        return new RentalServerPlayerVo
        {
            EntityId = item.EntityId,
            Name = item.Name,
            IsOnline = item.IsOnline,
            HeadImage = item.HeadImage,
            Status = item.Status,
            CreateTime = item.CreateTime
        };
    }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Owner;

/**
 * 租赁服房主信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerOwnerItem
{
    /**
     * 房主用户ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 房主名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 房主头像URL
     */
    [JsonPropertyName("avatar_image_url")]
    public string? AvatarImageUrl { get; set; }

    /**
     * 房主签名
     */
    [JsonPropertyName("signature")]
    public string? Signature { get; set; }
}

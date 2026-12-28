using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Owner;

/**
 * 租赁服房主信息查询请求
 */
public class EntityRentalServerOwnerRequest
{
    /**
     * 房主用户ID
     */
    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }
}

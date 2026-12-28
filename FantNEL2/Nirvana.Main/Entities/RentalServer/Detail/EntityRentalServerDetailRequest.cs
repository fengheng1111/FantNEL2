using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Detail;

/**
 * 租赁服详情查询请求
 */
public class EntityRentalServerDetailRequest
{
    /**
     * 租赁服ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }
}

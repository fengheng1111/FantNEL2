using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Player;

/**
 * 租赁服角色列表查询请求
 */
public class EntityRentalServerPlayerRequest
{
    /**
     * 租赁服ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }
}

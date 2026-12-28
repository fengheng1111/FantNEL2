using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.PlayRecord;

/**
 * 租赁服游玩记录查询请求
 */
public class EntityRentalServerPlayRecordRequest
{
    /**
     * 游戏/租赁服ID
     */
    [JsonPropertyName("gid")]
    public required string Gid { get; set; }

    /**
     * 租赁服固定为 8
     */
    [JsonPropertyName("gtype")]
    public required int Gtype { get; set; }
}

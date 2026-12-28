using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.PlayRecord;

/**
 * 租赁服游玩记录
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerPlayRecordItem
{
    /**
     * 用户ID，对应 JSON 字段 uid
     */
    [JsonPropertyName("uid")]
    public long UserId { get; set; }

    /**
     * 游戏类型
     */
    [JsonPropertyName("gtype")]
    public int Gtype { get; set; }

    /**
     * 游戏/租赁服ID
     */
    [JsonPropertyName("gid")]
    public long Gid { get; set; }

    /**
     * 最近游玩时间（秒级时间戳）
     */
    [JsonPropertyName("tLast")]
    public long LastPlayTime { get; set; }

    /**
     * 累计游玩秒数
     */
    [JsonPropertyName("tTotal")]
    public long TotalPlayTime { get; set; }
}

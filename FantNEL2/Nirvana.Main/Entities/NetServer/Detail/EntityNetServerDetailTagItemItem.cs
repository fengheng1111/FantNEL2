using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Detail;

/**
 * 网络服标签项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServerDetailTagItemItem
{
    /**
     * 标签ID，对应 JSON 字段 tid
     */
    [JsonPropertyName("tid")]
    public required int TagId { get; set; }

    /**
     * 标签类型，对应 JSON 字段 itype
     */
    [JsonPropertyName("itype")]
    public required int ItemType { get; set; }

    /**
     * 标签名称
     */
    [JsonPropertyName("name")]
    public required string ItemName { get; set; }

}

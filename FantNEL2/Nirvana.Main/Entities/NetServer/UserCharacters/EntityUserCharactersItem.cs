using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.UserCharacters;

/**
 * 网络服角色项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityUserCharactersItem
{
    /**
     * 角色ID
     */
    [JsonPropertyName("entity_id")]
    public required string EntityId { get; set; }

    /**
     * 角色名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /**
     * 创建时间戳
     */
    [JsonPropertyName("create_time")]
    public required int CreateTime { get; set; }

    /**
     * 过期时间戳
     */
    [JsonPropertyName("expire_time")]
    public required int ExpireTime { get; set; }
}

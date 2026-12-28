using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.UserCharacters.AddCharacters;

/**
 * 添加网络服角色请求
 */
public class EntityAddUserCharactersRequest
{
    /**
     * 角色实体ID，默认 "0"
     */
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = "0";

    /**
     * 服务器ID
     */
    [JsonPropertyName("game_id")]
    public required string GameId { get; set; }

    /**
     * 游戏类型，默认 2
     */
    [JsonPropertyName("game_type")]
    public int GameType { get; set; } = 2;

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
     * 创建时间戳，默认 555555
     */
    [JsonPropertyName("create_time")]
    public int CreateTime { get; set; } = 555555;

}

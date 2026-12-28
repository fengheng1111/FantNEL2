using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.UserCharacters;

/**
 * 网络服角色列表查询请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityUserCharactersRequest
{
    /**
     * 分页偏移量，默认 0
     */
    [JsonPropertyName("offset")]
    public int Offset { get; set; } = 0;

    /**
     * 返回数量，默认 10
     */
    [JsonPropertyName("length")]
    public int Length { get; set; } = 10;

    /**
     * 用户ID
     */
    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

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
}

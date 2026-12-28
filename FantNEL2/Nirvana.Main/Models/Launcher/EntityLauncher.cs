using System.Text.Json.Serialization;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Main;

namespace Nirvana.Main.Models.Launcher;

/**
 * 启动器启动参数，包含服务器、角色与账号等启动信息
 */
public class EntityLauncher
{
    /**
     * 启动器服务名称（用于日志与列表展示）
     */
    [JsonPropertyName("start_name")]
    public required string StartName { get; init; }

    /**
     * 游戏版本
     */
    [JsonPropertyName("game_version")]
    public required string GameVersion { get; init; }

    /**
     * 服务器名称
     */
    [JsonPropertyName("server_name")]
    public required string ServerName { get; init; }

    /**
     * 服务器ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; init; }

    /**
     * 角色ID
     */
    [JsonPropertyName("character_id")]
    public required string CharacterId { get; init; }

    /**
     * 角色名称
     */
    [JsonPropertyName("character_name")]
    public required string CharacterName { get; init; }

    /**
     * 游戏类型
     */
    [JsonPropertyName("game_type")]
    public required int GameType { get; init; }

    /**
     * 是否为租赁服
     * 租赁服没有服务器资源项，启动时跳过服务器资源下载与合并
     */
    [JsonPropertyName("is_rental")]
    public bool IsRental { get; init; }

    /**
     * 用户ID
     */
    [JsonPropertyName("user_id")]
    public required string UserId { get; init; }

    /**
     * 服务器IP
     */
    [JsonPropertyName("server_ip")]
    public required string ServerIp { get; init; }

    /**
     * 服务器端口
     */
    [JsonPropertyName("server_port")]
    public required int ServerPort { get; init; }

    /**
     * 判断是否与其它启动器指向同一服务器与角色
     */
    public bool Equals(EntityLauncher other)
    {
        return ServerId == other.ServerId && CharacterId == other.CharacterId;
    }

    /**
     * 获取启动器对应的账号
     */
    public EntityAccount GetAccount()
    {
        return GameAccountManager.GetAccountByUserId(UserId);
    }

}

using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Nirvana.Main.Models.Launcher;

namespace Nirvana.Main.Models.Yggdrasil;

/**
 * 代理拦截器配置，包含代理转发所需的服务器与账号信息
 */
public class EntityGameInterceptor
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("serverId")]
    public required string ServerId { get; init; }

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
     * 游戏版本
     */
    [JsonPropertyName("gameVersion")]
    public required string GameVersion { get; init; }

    /**
    * 游戏版本ID
    */
    [JsonPropertyName("gameVersionId")]
    public required int GameVersionId { get; init; }

    /**
     * 服务器名称
     */
    [JsonPropertyName("nickName")]
    public required string ServerName { get; init; }

    /**
     * 昵称
     */
    [JsonPropertyName("nickName")]
    public required string NickName { get; init; }

    /**
     * 认证核心路径
     */
    [JsonPropertyName("authCorePath")]
    public required string AuthCorePath { get; init; }

    /**
     * 服务器模组
     */
    [JsonPropertyName("modList")]
    public required EntityCacheMod[] ModList;

    /**
     * 用户ID
     */
    [JsonPropertyName("userId")]
    public required string UserId { get; init; }

    /**
     * 获取日志标签
     */
    public string GetLogTag()
    {
        return $"{NickName} [{ServerName}]";
    }

    /**
     * 转换为实体验证信息
     */
    public EntityGameAuth ToEntityGameAuth()
    {
        return new EntityGameAuth
        {
            ServerId = ServerId,
            GameVersion = GameVersion,
            GameVersionId = GameVersionId,
            AuthCorePath = AuthCorePath,
            ModList = ModList,
            UserId = UserId
        };
    }

}

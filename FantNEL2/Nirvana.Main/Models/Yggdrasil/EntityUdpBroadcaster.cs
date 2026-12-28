using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Yggdrasil;

/**
 * 局域网 UDP 广播配置，由游戏拦截器配置与代理端口构造
 * @param gameInterceptor 游戏拦截器配置
 * @param serverPort 代理服务端口
 */
public class EntityUdpBroadcaster(EntityGameInterceptor gameInterceptor, int serverPort)
{
    /**
     * 游戏版本ID
     */
    [JsonPropertyName("gameVersionId")]
    public int GameVersionId { get; init; } = gameInterceptor.GameVersionId;

    /**
     * 服务器名称
     */
    [JsonPropertyName("nickName")]
    public string ServerName { get; init; } = gameInterceptor.ServerName;

    /**
     * 昵称
     */
    [JsonPropertyName("nickName")]
    public string NickName { get; init; } = gameInterceptor.NickName;

    /**
     * 服务器端口
     */
    [JsonPropertyName("serverPort")]
    public int ServerPort { get; init; } = serverPort;
}

using System.Text.Json.Serialization;
using Nirvana.Common.Models.Main;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Launcher;

namespace Nirvana.Main.Models.Yggdrasil;

/**
 * 游戏验证服务配置
 */
public class EntityGameAuth
{
    /**
     * 服务器ID
     */
    [JsonPropertyName("serverId")]
    public required string ServerId { get; init; }

    /**
     * 版本
     */
    [JsonPropertyName("version")]
    public required string GameVersion { get; init; }

    /**
     * 版本ID
     */
    [JsonPropertyName("versionId")]
    public required int GameVersionId { get; init; }

    /**
     * 认证核心路径
     */
    [JsonPropertyName("authCorePath")]
    public required string AuthCorePath { get; init; }

    /**
     * 服务器模组
     */
    [JsonPropertyName("modList")]
    public required EntityCacheMod[] ModList { get; init; }

    /**
     * 用户ID
     */
    [JsonPropertyName("userId")]
    public required string UserId { get; init; }

    /**
     * 获取验证账号对应的本地账号信息
     */
    public EntityAccountBase GetAccount()
    {
        return GameAccountManager.GetAccountByUserId(UserId);
    }
}

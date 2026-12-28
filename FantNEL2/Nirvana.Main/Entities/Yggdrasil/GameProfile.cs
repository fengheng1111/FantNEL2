using System.Text.Json.Serialization;
using Nirvana.Common.Models.Main;
using Nirvana.Main.Connection.Yggdrasil;
using Nirvana.Main.Models.Yggdrasil;

namespace Nirvana.Main.Entities.Yggdrasil;

/**
 * 游戏验证档案信息
 */
public class GameProfile
{
    /**
     * 游戏/服务器ID
     */
    [JsonPropertyName("gameId")]
    public string GameId { get; init; }

    /**
     * 游戏版本
     */
    [JsonPropertyName("gameVersion")]
    public string GameVersion { get; init; }

    /**
     * 引导核心文件MD5
     */
    [JsonPropertyName("bootstrapMd5")]
    public string BootstrapMd5 { get; init; }

    /**
     * 数据文件MD5
     */
    [JsonPropertyName("datFileMd5")]
    public string DatFileMd5 { get; init; }

    /**
     * 模组列表
     */
    [JsonPropertyName("mods")]
    public ModList Mods { get; init; }

    /**
     * 账号信息
     */
    [JsonPropertyName("account")]
    public EntityAccountBase Account { get; init; }

    /**
     * 根据游戏验证信息构建档案
     */
    public GameProfile(EntityGameAuth gameAuth)
    {
        var pair = Md5Mapping.GetMd5FromGameVersion(gameAuth.AuthCorePath);
        BootstrapMd5 = pair.BootstrapMd5;
        DatFileMd5 = pair.DatFileMd5;
        GameId = gameAuth.ServerId;
        GameVersion = gameAuth.GameVersion;
        Account = gameAuth.GetAccount();
        Mods = new ModList(gameAuth.ModList);
    }
}

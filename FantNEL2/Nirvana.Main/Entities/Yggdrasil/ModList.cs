using System.Text.Json.Serialization;
using Nirvana.Main.Models.Launcher;

namespace Nirvana.Main.Entities.Yggdrasil;

/**
 * 模组列表
 */
public class ModList(EntityCacheMod[] gameAuthModList)
{
    /**
     * 模组信息列表
     */
    [JsonPropertyName("mods")]
    public EntityCacheMod[] Mods { get; init; } = gameAuthModList;
}

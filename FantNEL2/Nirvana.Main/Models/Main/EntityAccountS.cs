using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Main;

/**
 * Cookie/SAuth 账号
 */
public class EntityAccountS : EntityAccount
{

    /**
     * Cookie/SAuth 账号
     */
    [JsonPropertyName("sAuth")]
    public string? SAuth { get; set; }

}

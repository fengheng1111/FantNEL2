using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.Login;

/**
 * 运营商信息
 */
public class EntityMgbSdkSAuthAimInfoIsp
{
    /**
     * 运营商ID
     */
    [JsonPropertyName("id")]
    public required int Id { get; set; }

    /**
     * 运营商名称
     */
    [JsonPropertyName("names")]
    public required EntityMgbSdkSAuthAimInfoCodeNames Names { get; set; }
}

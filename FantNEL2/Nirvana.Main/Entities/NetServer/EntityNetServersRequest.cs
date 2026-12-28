using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer;

/**
 * 网络服列表查询请求
 */
public class EntityNetServersRequest
{

    /**
     * 物品类型，默认 1
     */
    [JsonPropertyName("item_type")]
    public int ItemType { get; set; } = 1;

    /**
     * 主类型ID，默认 2
     */
    [JsonPropertyName("master_type_id")]
    public string MasterTypeId { get; set; } = "2";

    /**
     * 可用游戏版本列表
     */
    [JsonPropertyName("available_mc_versions")]
    public string[] AvailableMcVersions { get; set; } = [];

    /**
     * 是否返回标题图，默认 true
     */
    [JsonPropertyName("with_title_image")]
    public bool WithTitleImage { get; set; } = true;

    /**
     * 返回数量，默认 50
     */
    [JsonPropertyName("length")]
    public int Length { get; set; } = 50;

    /**
     * 分页偏移量
     */
    [JsonPropertyName("offset")]
    public int Offset { get; set; }

    /**
     * 次类型ID
     */
    [JsonPropertyName("secondary_type_id")]
    public string SecondaryTypeId { get; set; } = string.Empty;
}

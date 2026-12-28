using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer.Search;

/**
 * 网络服搜索请求
 */
public class EntityNetServersSearchRequest
{
    /**
     * 搜索关键词
     */
    [JsonPropertyName("keyword")]
    public required string Keyword { get; set; }

    /**
     * 分页偏移量，默认 0
     */
    [JsonPropertyName("offset")]
    public int Offset { get; set; } = 0;

    /**
     * 返回数量，默认 24
     */
    [JsonPropertyName("length")]
    public int Length { get; set; } = 24;

    /**
     * 物品类型，默认 1
     */
    [JsonPropertyName("item_type")]
    public int ItemType { get; set; } = 1;

    /**
     * 主类型ID，默认 2
     */
    [JsonPropertyName("master_type_id")]
    public int MasterTypeId { get; set; } = 2;

    /**
     * 次类型ID
     */
    [JsonPropertyName("secondaryTypeId")]
    public string SecondaryTypeId { get; set; } = string.Empty;

    /**
     * 是否按网络服标签筛选，默认 false
     */
    [JsonPropertyName("network_tag")]
    public bool NetworkTag { get; set; } = false;

    /**
     * 年份筛选，默认 0
     */
    [JsonPropertyName("year")]
    public int Year { get; set; } = 0;

    /**
     * 排序类型，默认 1
     */
    [JsonPropertyName("sort_type")]
    public int SortType { get; set; } = 1;

    /**
     * 排序方向，默认 0
     */
    [JsonPropertyName("order")]
    public int Order { get; set; } = 0;

    /**
     * 价格类型，默认 0
     */
    [JsonPropertyName("price_type")]
    public int PriceType { get; set; } = 0;

    /**
     * 是否返回拥有状态，默认 false
     */
    [JsonPropertyName("is_has")]
    public bool IsHas { get; set; } = false;

    /**
     * 是否同步，默认 0
     */
    [JsonPropertyName("is_sync")]
    public int IsSync { get; set; } = 0;

    /**
     * 是否返回支持的游戏版本，默认 false
     */
    [JsonPropertyName("with_mc_versions")]
    public bool WithMcVersions { get; set; } = false;
}

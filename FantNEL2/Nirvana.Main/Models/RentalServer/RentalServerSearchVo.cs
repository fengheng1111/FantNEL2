using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 租赁服搜索请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerSearchVo
{
    /**
     * 搜索关键词
     */
    [JsonPropertyName("keyword")]
    public required string Keyword { get; set; }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 创建租赁服角色请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerAddPlayerVo
{
    /**
     * 角色名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }
}

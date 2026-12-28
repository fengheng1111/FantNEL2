using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.NetServer;

/**
 * 网络服搜索渠道资源项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityNetServersSearchChannelItem
{
    /**
     * 服务器标题图URL
     */
    [JsonPropertyName("title_image_url")]
    public required string TitleImageUrl { get; set; }
}

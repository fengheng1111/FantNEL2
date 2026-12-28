using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities;

/**
 * 分页实体列表响应（带总数）
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntitiesFLauncher<T> : EntitiesFLauncherBase<T>
{
    /**
     * 实体总数
     */
    [JsonPropertyName("total")]
    [JsonConverter(typeof(FlexibleIntConverter))]
    public int? Total { get; set; } = null;

}

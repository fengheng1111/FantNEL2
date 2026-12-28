using System.Text.Json.Serialization;

namespace Nirvana.Services.Messages.Models.Vo;

/**
 * 设置主题请求体
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class SetThemeVo
{
    /**
     * 主题名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}

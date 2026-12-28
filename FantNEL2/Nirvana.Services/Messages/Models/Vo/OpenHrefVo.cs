using System.Text.Json.Serialization;

namespace Nirvana.Services.Messages.Models.Vo;

/**
 * 打开指定网页请求体
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class OpenHrefVo
{
    /**
     * 要打开的网页地址
     */
    [JsonPropertyName("href")]
    public required string Href { get; init; }
}

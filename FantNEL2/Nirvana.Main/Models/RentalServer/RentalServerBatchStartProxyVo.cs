using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 批量启动租赁服代理请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerBatchStartProxyVo
{
    /**
     * 要启动的角色项列表（含账号、角色与线路）
     */
    [JsonPropertyName("characters")]
    public required RentalServerMultiCharacterVo[] Characters { get; set; }

    /**
     * 整服密码，无密码时为空
     */
    [JsonPropertyName("pwd")]
    public string? Pwd { get; set; }

    /**
     * 整批默认线路，角色未单独指定时使用
     */
    [JsonPropertyName("line")]
    public string? Line { get; set; }
}

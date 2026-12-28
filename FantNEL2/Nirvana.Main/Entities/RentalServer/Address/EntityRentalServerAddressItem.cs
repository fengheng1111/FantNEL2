using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Address;

/**
 * 租赁服进入地址
 * 同时返回默认、移动、电信、联通四组地址
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityRentalServerAddressItem
{
    /**
     * 服务器ID
     * 上游可能返回数字或字符串，统一按字符串接收
     */
    [JsonPropertyName("entity_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public required string EntityId { get; set; }

    /**
     * 默认线路服务器地址
     */
    [JsonPropertyName("mcserver_host")]
    public required string McServerHost { get; set; }

    /**
     * 默认线路服务器端口
     */
    [JsonPropertyName("mcserver_port")]
    public required int McServerPort { get; set; }

    /**
     * 是否启用运营商线路
     */
    [JsonPropertyName("isp_enable")]
    public bool IspEnable { get; set; }

    /**
     * 移动线路服务器地址
     */
    [JsonPropertyName("cmcc_mcserver_host")]
    public string? CmccMcServerHost { get; set; }

    /**
     * 移动线路服务器端口
     */
    [JsonPropertyName("cmcc_mcserver_port")]
    public int? CmccMcServerPort { get; set; }

    /**
     * 电信线路服务器地址
     */
    [JsonPropertyName("ctcc_mcserver_host")]
    public string? CtccMcServerHost { get; set; }

    /**
     * 电信线路服务器端口
     */
    [JsonPropertyName("ctcc_mcserver_port")]
    public int? CtccMcServerPort { get; set; }

    /**
     * 联通线路服务器地址
     */
    [JsonPropertyName("cucc_mcserver_host")]
    public string? CuccMcServerHost { get; set; }

    /**
     * 联通线路服务器端口
     */
    [JsonPropertyName("cucc_mcserver_port")]
    public int? CuccMcServerPort { get; set; }

    /**
     * 服务器状态，1 为就绪
     */
    [JsonPropertyName("state")]
    public int State { get; set; }

    /**
     * 已完成启动进度
     */
    [JsonPropertyName("async_progress")]
    public int AsyncProgress { get; set; }

    /**
     * 总启动进度
     */
    [JsonPropertyName("total_progress")]
    public int TotalProgress { get; set; }
}

using System.Text.Json.Serialization;

namespace Nirvana.Main.Models.RentalServer;

/**
 * 租赁服地址与线路信息，供启动弹窗与多开页选择线路
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class RentalServerAddressVo
{
    /**
     * 是否启用运营商线路
     */
    [JsonPropertyName("isp_enable")]
    public required bool IspEnable { get; set; }

    /**
     * 服务器状态，1 为就绪
     */
    [JsonPropertyName("state")]
    public required int State { get; set; }

    /**
     * 当前准备进度
     */
    [JsonPropertyName("async_progress")]
    public required int AsyncProgress { get; set; }

    /**
     * 准备总进度
     */
    [JsonPropertyName("total_progress")]
    public required int TotalProgress { get; set; }

    /**
     * 可选择的线路列表，未启用运营商线路时仅包含默认线路
     */
    [JsonPropertyName("lines")]
    public required RentalServerLineVo[] Lines { get; set; }
}

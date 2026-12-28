using System.Text.Json.Serialization;
using Nirvana.Common.Configuration;
using Nirvana.Common.Utils;

namespace Nirvana.Main.Entities.Logins.Authentication;

/**
 * 认证设备详情
 */
public class EntityAuthenticationDetail
{

    /**
     * 操作系统名称，默认 windows
     */
    [JsonPropertyName("os_name")]
    public string OsName { get; set; } = "windows";

    /**
     * 操作系统版本，随机生成
     */
    [JsonPropertyName("os_ver")]
    public string OsVersion { get; set; } = RandomUtil.GetRandomSystemVersion();

    /**
     * MAC 地址，随机生成
     */
    [JsonPropertyName("mac_addr")]
    public string MacAddress { get; set; } = RandomUtil.GenerateMacAddress();

    /**
     * 设备唯一标识
     */
    [JsonPropertyName("udid")]
    public string Udid { get; set; }

    /**
     * 应用版本，默认取最新版本
     */
    [JsonPropertyName("app_ver")]
    public string AppVersion { get; set; } = X19.GetLatestVersion();

    /**
     * SDK 版本
     */
    [JsonPropertyName("sdk_ver")]
    public string SdkVersion { get; set; } = string.Empty;

    /**
     * 网络类型
     */
    [JsonPropertyName("network")]
    public string Network { get; set; } = string.Empty;

    /**
     * 磁盘标识，随机生成
     */
    [JsonPropertyName("disk")]
    public string Disk { get; init; } = RandomUtil.GenerateHex(8);

    /**
     * 是否 64 位，"1" 表示是
     */
    [JsonPropertyName("is64bit")]
    public string Is64Bit { get; init; } = "1";

    /**
     * 显卡型号1，随机生成
     */
    [JsonPropertyName("video_card1")]
    public string VideoCard1 { get; init; } = RandomUtil.GetRandomVideoCard();

    /**
     * 显卡型号2，随机生成
     */
    [JsonPropertyName("video_card2")]
    public string VideoCard2 { get; init; } = RandomUtil.GetRandomGpuCard();

    /**
     * 显卡型号3
     */
    [JsonPropertyName("video_card3")]
    public string VideoCard3 { get; init; } = string.Empty;

    /**
     * 显卡型号4
     */
    [JsonPropertyName("video_card4")]
    public string VideoCard4 { get; init; } = string.Empty;

    /**
     * 启动器类型，默认 PC_java
     */
    [JsonPropertyName("launcher_type")]
    public string LauncherType { get; init; } = "PC_java";

    /**
     * 支付渠道，取 sAuth 中的应用渠道
     */
    [JsonPropertyName("pay_channel")]
    public string PayChannel { get; init; }

    /**
     * Dotnet 版本，默认 4.8.0
     */
    [JsonPropertyName("dotnet_ver")]
    public string DotnetVersion { get; set; } = "4.8.0";

    /**
     * CPU 型号，随机生成
     */
    [JsonPropertyName("cpu_type")]
    public string CpuType { get; set; } = RandomUtil.GetRandomCpuType();

    /**
     * 内存大小，随机生成
     */
    [JsonPropertyName("ram_size")]
    public string RamSize { get; set; } = RandomUtil.GetRandomRamSize().ToString();

    /**
     * 设备宽度，默认 1920
     */
    [JsonPropertyName("device_width")]
    public string DeviceWidth { get; set; } = "1920";

    /**
     * 设备高度，默认 1080
     */
    [JsonPropertyName("device_height")]
    public string DeviceHeight { get; set; } = "1080";

    /**
     * 系统详细版本，随机生成
     */
    [JsonPropertyName("os_detail")]
    public string OsDetail { get; set; } = RandomUtil.GetRandom<string>(list =>
    {
        list.Add("10.0.26100");
        list.Add("10.0.26200");
    });

    /**
     * 使用 sAuth 中的应用渠道与随机设备标识初始化认证设备详情
     */
    public EntityAuthenticationDetail(EntityX19Cookie entityX19Cookie)
    {
        PayChannel = entityX19Cookie.AppChannel;
        Udid = RandomUtil.GenerateHex(16) + Disk;
    }

}

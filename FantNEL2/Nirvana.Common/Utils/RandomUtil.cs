using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Nirvana.Common.Utils;

/**
 * 随机数据生成工具，用于生成随机的设备信息与字符串
 */
public static class RandomUtil
{

    /**
     * 大写字母字符集
     */
    public const string CharsWith = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    /**
     * 小写字母字符集
     */
    public const string CharsWithLower = "abcdefghijklmnopqrstuvwxyz";
    /**
     * 大写字母与数字字符集
     */
    public const string CharsWithNumbers = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    /**
     * 大小写字母与数字字符集
     */
    public const string CharsWithLettersAndNumbers = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    /**
     * 大写十六进制字符集
     */
    public const string CharsWithTokenAndNumbers = "ABCDEF0123456789";

    /**
     * 可选内存容量（单位 GB）
     */
    private static readonly List<long> RamSize =
    [
        4L, // 2+2
        6L, // 4+2 | 2+4
        8L, // 4+4
        10L, // 8+2 | 2+8
        12L, // 8+4 | 4+8
        16L, // 8+8
        32L // 16+16
    ];

    /**
     * 随机获取一个内存容量（单位字节）
     * @return 内存容量
     */
    public static long GetRandomRamSize()
    {
        const long ram = 1024L * 1024L * 1024L;
        var random = GetRandom(RamSize);
        return random * ram;
    }

    /**
     * CPU 型号后缀
     */
    private static readonly string[] CpuMode = ["", "H", "F", "K", "KF"];

    /**
     * CPU 型号候选列表
     */
    private static readonly string[] CpuList = [
        "Intel(R) Core(TM) i3-10100",
        "Intel(R) Core(TM) i3-12100",
        "Intel(R) Core(TM) i3-13100",

        "Intel(R) Core(TM) i5-10400",
        "Intel(R) Core(TM) i5-11400",
        "Intel(R) Core(TM) i5-12400",
        "Intel(R) Core(TM) i5-13400",

        "Intel(R) Core(TM) i7-10700",
        "Intel(R) Core(TM) i7-11700",
        "Intel(R) Core(TM) i7-12700",

        "Intel(R) Core(TM) i9-9900",
        "Intel(R) Core(TM) i9-10900",
        "Intel(R) Core(TM) i9-12900",
        "Intel(R) Core(TM) i9-13900",
        "Intel(R) Core(TM) i9-14900"
    ];

    /**
     * 随机获取一个 CPU 型号
     * @return CPU 型号，如 Intel(R) Core(TM) i9-14900KF
     */
    public static string GetRandomCpuType()
    {
        // Intel(R) Core(TM) i9-14900KF
        return GetRandom(CpuList) + GetRandom(CpuMode);
    }

    /**
     * Windows 系统版本名称候选列表
     */
    private static readonly string[] SystemVerName = [
        "Microsoft Windows 11 家庭版 中文版",
        "Microsoft Windows 11 专业版 中文版",
        "Microsoft Windows 10 家庭版 中文版",
        "Microsoft Windows 10 专业版 中文版"
    ];

    /**
     * 随机获取一个 Windows 系统版本名称
     * @return 系统版本名称
     */
    public static string GetRandomSystemVersion()
    {
        return GetRandom(SystemVerName);
    }

    /**
     * 生成随机字符串，首字符为大写字母
     * @param length 字符串长度
     * @return 随机字符串
     */
    public static string Generate(int length)
    {
        if (length < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "长度必须大于 0");
        }

        var sb = new StringBuilder(length);

        // 首个字符：只从大写字母中取
        sb.Append(GetRandom(CharsWith));

        // 其余字符：数字 + 大写字母
        for (var i = 1; i < length; i++)
        {
            sb.Append(GetRandom(CharsWithNumbers));
        }

        return sb.ToString();
    }

    /**
     * 生成随机 MAC 地址
     * 6 字节随机值，设置本地管理位并清除组播位，输出 12 位大写十六进制
     * @return 12 位大写十六进制
     */
    public static string GenerateMacAddress()
    {
        var bytes = RandomNumberGenerator.GetBytes(6);
        bytes[0] = (byte)((bytes[0] | 0x02) & 0xFE);
        return Convert.ToHexString(bytes);
    }

    /**
     * 生成随机十六进制字符串
     * @param length 字符长度，奇数时会向下取整为偶数（少输出 1 位）
     * @return 大写十六进制字符串
     */
    public static string GenerateHex(int length)
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(length / 2));
    }

    /**
     * 显卡型号候选列表
     */
    private static readonly List<string> GpuCards =
    [
        // RTX 20系 (笔记本)
        "NVIDIA GeForce RTX 2060",
        "NVIDIA GeForce RTX 2070",
        "NVIDIA GeForce RTX 2070 Super",
        "NVIDIA GeForce RTX 2080",
        "NVIDIA GeForce RTX 2080 Super",

        // RTX 30系 (笔记本)
        "NVIDIA GeForce RTX 3050 Laptop GPU",
        "NVIDIA GeForce RTX 3050 Ti Laptop GPU",
        "NVIDIA GeForce RTX 3060 Laptop GPU",
        "NVIDIA GeForce RTX 3070 Laptop GPU",
        "NVIDIA GeForce RTX 3070 Ti Laptop GPU",
        "NVIDIA GeForce RTX 3080 Laptop GPU",
        "NVIDIA GeForce RTX 3080 Ti Laptop GPU",

        // RTX 40系 (笔记本) - 全系无Ti
        "NVIDIA GeForce RTX 4050 Laptop GPU",
        "NVIDIA GeForce RTX 4060 Laptop GPU",
        "NVIDIA GeForce RTX 4070 Laptop GPU",
        "NVIDIA GeForce RTX 4080 Laptop GPU",
        "NVIDIA GeForce RTX 4090 Laptop GPU"
    ];

    /**
     * Windows 系统版本
     * https://learn.microsoft.com/en-us/windows/release-health/supported-versions-windows-client
     */
    private static readonly List<string> WindowSystemVersion =
    [
       "26100", // 24H2
       "26200", // 25H2
       "28000", // 26H1
       "26300" // 26H2
    ];

    /**
     * 随机获取一个显卡型号
     * @return 显卡型号
     */
    public static string GetRandomGpuCard()
    {
        return GetRandom(GpuCards);
    }

    /**
     * 随机获取一个 Windows 系统构建号
     * @return 系统构建号
     */
    public static string GetRandomWindowSystemVersion()
    {
        return GetRandom(WindowSystemVersion);
    }

    /**
     * 显示适配器名称候选列表
     */
    private static readonly List<string> VideoCards = [
        "AskLink Display Adapter (HDR)",
        "MuMu Virtual Display Adapter",
        "AMD Radeon(TM) Graphics",
        "Microsoft Hyper-V 视频",
        "Microsoft Remote Display Adapter"
    ];

    /**
     * 随机获取一个显示适配器名称
     * @return 显示适配器名称
     */
    public static string GetRandomVideoCard()
    {
        return GetRandom(VideoCards);
    }

    /**
     * 通过填充操作构造候选列表并随机获取一项
     * @param action 向列表添加候选值的操作
     * @return 随机选中的项
     */
    public static T GetRandom<T>(Action<List<T>> action)
    {
        var list = new List<T>();
        action(list);
        return GetRandom(list);
    }

    /**
     * 从列表中随机获取一项
     * @param list 候选列表
     * @return 随机选中的项
     */
    private static T GetRandom<T>(params List<T> list)
    {
        return list[Random.Shared.Next(list.Count)];
    }

    /**
     * 从数组中随机获取一项
     * @param list 候选数组
     * @return 随机选中的项
     */
    private static T GetRandom<T>(params T[] list)
    {
        return list[Random.Shared.Next(list.Length)];
    }

    /**
     * 从字符串中随机获取一个字符
     * @param context 候选字符集
     * @return 随机字符
     */
    private static char GetRandom(string context)
    {
        return context[Random.Shared.Next(context.Length)];
    }

    /**
     * 生成指定长度的随机字符串
     * @param length 字符串长度，小于等于 0 时返回空字符串
     * @param chars 候选字符集，为空时使用字母与数字字符集
     * @return 随机字符串
     */
    public static string GetRandomString(int length = 9, string chars = CharsWithLettersAndNumbers)
    {
        if (length <= 0)
        {
            return string.Empty;
        }

        var charSet = chars;
        if (string.IsNullOrEmpty(charSet))
        {
            charSet = CharsWithLettersAndNumbers;
        }

        var stringBuilder = new StringBuilder(length);
        var data = new byte[length];
        RandomNumberGenerator.Fill((Span<byte>)data);
        for (var index1 = 0; index1 < length; ++index1)
        {
            var index2 = data[index1] % charSet.Length;
            stringBuilder.Append(charSet[index2]);
        }

        return stringBuilder.ToString();
    }

    /**
     * 生成随机 MAC 地址
     * @param separator 地址分隔符
     * @param uppercase 是否为大写字母
     * @return 随机 MAC 地址
     */
    public static string GetRandomMacAddress(string separator = ":", bool uppercase = true)
    {
        var bytes = new byte[6];
        Random.Shared.NextBytes(bytes);

        // 首个字节：最低位为 0（单播），次低位为 1（本地管理地址）
        bytes[0] = (byte)((bytes[0] & 0xFE) | 0x02);

        var format = uppercase ? "X2" : "x2";
        var sb = new StringBuilder(17);
        for (var i = 0; i < bytes.Length; i++)
        {
            if (i > 0)
            {
                sb.Append(separator);
            }

            sb.Append(bytes[i].ToString(format));
        }

        return sb.ToString();
    }

    /**
     * 移除文件名称中的非法字符，替换为下划线
     * @param name 原始名称
     * @return 文件名称
     */
    public static string SanitizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "unknown";
        }

        var sb = new StringBuilder(name.Length);
        foreach (var r in name)
        {
            // 非法字符 + 控制字符 (0x00–0x1F) 统一替换
            sb.Append(r < 32 || InvalidChars.Contains(r) ? '_' : r);
        }

        var result = sb.ToString().Trim(' ', '_', '.', '-');
        return result.Length is 0 ? "unknown" : result;
    }

    /**
     * 系统非法字符
     */
    private static readonly HashSet<char> InvalidChars =
    [
        '<', '>', ':', '"', '/', '\\', '|', '?', '*'
    ];

}

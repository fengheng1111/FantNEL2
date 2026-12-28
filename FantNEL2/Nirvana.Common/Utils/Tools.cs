using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.VisualBasic.FileIO;
using Serilog;

namespace Nirvana.Common.Utils;

/**
 * 通用工具
 */
public static class Tools
{

    /**
     * 当前是否为调试版本，仅在 DEBUG 编译下被置为 true
     */
    private static bool _isDebugMode;

    /**
     * 在 DEBUG 编译下标记为调试版本，非 DEBUG 编译时调用会被编译器移除
     */
    [Conditional("DEBUG")]
    private static void SetDebugMode()
    {
        _isDebugMode = true;
    }

    /**
     * 判断当前是否为调试版本
     * @return 是否为调试版本
     */
    public static bool IsDebugVersion()
    {
        SetDebugMode();
        return _isDebugMode;
    }

    /**
     * 同步计算文件的SHA256哈希值
     * @param filePath 文件路径
     * @return 文件的SHA256哈希值（小写十六进制字符串）
     */
    public static string ComputeSha256(string filePath)
    {
        EnsureFileExists(filePath);
        using var sha256 = SHA256.Create();
        using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var hashBytes = sha256.ComputeHash(fileStream);
        return Convert.ToHexStringLower(hashBytes);
    }

    /**
     * 异步计算文件的SHA256哈希值
     * @param filePath 文件路径
     * @return 文件的SHA256哈希值（小写十六进制字符串）
     */
    public static async Task<string> ComputeSha256Async(string filePath)
    {
        EnsureFileExists(filePath);
        using var sha256 = SHA256.Create();
        await using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var hashBytes = await sha256.ComputeHashAsync(fileStream);
        return Convert.ToHexStringLower(hashBytes);
    }

    /**
     * 校验待计算哈希的文件存在
     * @param filePath 文件路径
     */
    private static void EnsureFileExists(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            throw new ArgumentException("文件路径不能为空", nameof(filePath));
        }
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"文件不存在: {filePath}");
        }
    }

    /**
     * 检查指定端口是否可用
     * @param port 要检查的端口号
     * @param address 实际监听地址
     * @return 如果端口可用则返回true，否则返回false
     */
    private static bool IsPortAvailable(int port, IPAddress address)
    {
        // 不能用 IPGlobalProperties.GetActiveTcpListeners()：该 API 在 Android 上标记为不支持，
        // 调用会抛 PlatformNotSupportedException，导致 Android 端 WebServer 无法启动
        // 探测地址必须与实际绑定地址一致：Windows 允许通配地址与具体地址重叠绑定，
        // 用 0.0.0.0 探测回环端口，或只探测回环却绑定 0.0.0.0，都会误判端口可用
        try
        {
            var listener = new TcpListener(address, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException e) when (e.SocketErrorCode is SocketError.AddressFamilyNotSupported)
        {
            // 当前环境不支持该地址族（如未启用 IPv6），视为不占用该端口
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    /**
     * 获取未被占用的端口
     * @param startPort 起始端口号
     * @param address 实际监听地址，需与实际绑定地址一致
     * @return 未被占用的端口号，如果所有端口都被占用则返回-1
     */
    public static int GetUnusedPort(int startPort, IPAddress address)
    {
        return GetUnusedPort(startPort, [address]);
    }

    /**
     * 获取在多个地址上均未被占用的端口
     * @param startPort 起始端口号
     * @param addresses 实际可能监听的地址列表，端口需在这些地址上都可用
     * @return 未被占用的端口号，如果所有端口都被占用则返回-1
     */
    public static int GetUnusedPort(int startPort, IPAddress[] addresses)
    {
        for (var port = startPort; port <= startPort + 1024; port++)
        {
            if (addresses.All(address => IsPortAvailable(port, address)))
            {
                return port;
            }
        }

        return -1;
    }

    /**
     * 获取未被占用的端口，按通配地址探测
     * @param startPort 起始端口号
     * @return 未被占用的端口号，如果所有端口都被占用则返回-1
     */
    public static int GetUnusedPort(int startPort = 25565)
    {
        return GetUnusedPort(startPort, IPAddress.Any);
    }

    /**
     * 创建指向目标目录的符号链接，先移除已有同名文件、目录或链接
     * 符号链接创建失败时回退为复制目录
     * @param linkPath 符号链接路径
     * @param targetPath 目标目录路径
     */
    public static void CreateLinkDirectory(string linkPath, string targetPath)
    {
        Log.Warning("[符号链接]: {TargetPath} -> {LinkPath}", targetPath, linkPath);

        // 安全判断：这个路径是不是 符号链接
        if (IsSymbolicLink(linkPath))
        {
            Directory.Delete(linkPath, false);
        }
        else if (File.Exists(linkPath))
        {
            File.Delete(linkPath);
        }
        else if (Directory.Exists(linkPath))
        {
            Directory.Delete(linkPath, true);
        }

        try
        {
            // 创建新的软链接
            Directory.CreateSymbolicLink(linkPath, targetPath);
            return;
        }
        catch (Exception e)
        {
            Log.Error(e, "[符号链接]链接失败: {LinkPath}", linkPath);
        }

        try
        {
            Directory.CreateDirectory(linkPath);
            Directory.CreateDirectory(targetPath);
            FileSystem.CopyDirectory(targetPath, linkPath);
        }
        catch (Exception copyEx)
        {
            Log.Error(copyEx, "[符号链接]复制目录失败: {LinkPath}", linkPath);
            throw;
        }
    }

    /**
     * 判断指定目录是否为符号链接
     * @param path 目录路径
     * @return 目录存在且带有重解析点属性时返回 true
     */
    private static bool IsSymbolicLink(string path)
    {
        if (!Directory.Exists(path))
        {
            return false;
        }

        var dirInfo = new DirectoryInfo(path);
        return dirInfo.Attributes.HasFlag(FileAttributes.ReparsePoint);
    }

    /**
     * 是否为桌面环境
     */
    public static bool IsDesktop()
    {
        return OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();
    }
}

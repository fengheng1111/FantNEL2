using System;
using System.Threading;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Common.Configuration;

/**
 * X19 盒子相关配置与查询
 */
public static class X19
{

    /**
     * 最新盒子版本号
     */
    private static string? _latestVersion;

    /**
     * 最新盒子版本号锁
     */
    private static readonly Lock LatestVersionLock = new();

    /**
     * 从指定请求实例拉取 /pl/x19_java_patchlist 并解析最新盒子版本号，结果会缓存
     * @param x19Extensions 请求实例
     * @return 最新盒子版本号
     * @throws CodeException 无法从响应中解析版本号
     */
    public static string GetLatestVersion(X19Extensions x19Extensions)
    {
        lock (LatestVersionLock)
        {
            if (_latestVersion is not null)
            {
                return _latestVersion;
            }

            var content = x19Extensions.Get("/pl/x19_java_patchlist");
            ArgumentException.ThrowIfNullOrEmpty(content);

            const string size = "\":{\"size\":";

            var pos = content.LastIndexOf(size, StringComparison.Ordinal);
            if (pos is -1)
            {
                throw ErrorCodes.NotVersionByLauncher.ThrowException(content);
            }

            content = content[..pos];
            pos = content.LastIndexOf('\"');

            _latestVersion = pos >= 0
                ? content[(pos + 1)..]
                : throw ErrorCodes.NotVersionByLauncher.ThrowException(content);
            return _latestVersion;
        }
    }

    /**
     * 获取最新盒子版本号
     * @return 最新盒子版本号
     */
    public static string GetLatestVersion()
    {
        return GetLatestVersion(X19Extensions.Update);
    }

    /**
     * 通过内网查询服务 /internalquery 获取设备 IP，解析失败时返回 127.0.0.1
     * @return 设备IP
     */
    public static string GetDeviceIp()
    {
        var address = X19Extensions.InternalQuery.Get("/internalquery");
        foreach (var raw in address.Split('\n'))
        {
            // 去掉 \r 和首尾空格
            var line = raw.Trim();
            if (line.Length is 0)
            {
                continue;
            }
            var idx = line.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }
            var key = line[..idx].Trim();
            if (key.Equals("gw", StringComparison.OrdinalIgnoreCase))
            {
                return line[(idx + 1)..].Trim();
            }
        }
        return "127.0.0.1";
    }

}

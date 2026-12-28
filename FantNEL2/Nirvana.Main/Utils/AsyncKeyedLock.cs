using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nirvana.Main.Utils;

/**
 * 静态键控异步锁
 * 用于保护以启动器字段值为键的共享资源（版本目录、服务器目录、Java 目录等）
 * _同一 key 不可重入，嵌套调用由最外层统一持有
 * _多个 key 按字符串排序依次获取，避免交叉持锁导致死锁
 */
public static class AsyncKeyedLock
{
    /**
     * 资源锁键定义
     */
    public static class Keys
    {
        /**
         * 游戏版本锁键
         * @param gameVersionId 游戏版本ID（1.8.9 > 1008009）
         */
        public static string GameVersion(int gameVersionId) => $"game:{gameVersionId}";

        /**
         * 服务器锁键
         * @param serverId 服务器ID
         */
        public static string Server(string serverId) => $"server:{serverId}";

        /**
         * 运行目录锁键
         * @param serverId 服务器ID
         * @param characterId 角色ID
         */
        public static string Run(string serverId, string characterId) => $"run:{serverId}:{characterId}";

        /**
         * 国际版本缓存锁键
         * @param internationalVersion 国际版本号
         */
        public static string InternationalVersion(string internationalVersion) => $"intl:{internationalVersion}";

        /**
         * Java 安装目录锁键
         * @param javaVersionMajorVersion Java 主版本号
         */
        public static string Java(int javaVersionMajorVersion) => $"java:{javaVersionMajorVersion}";

        /**
         * 全局基础资源与 libraries 目录锁键（PathUtil.GameResourceBasePath、PathUtil.GameLibrariesPath）
         */
        public const string BaseResources = "base:resources";

        /**
         * 全局 natives 临时链接锁键
         */
        public const string NativesLink = "natives:link";
    }

    /**
     * 每个资源键对应一把信号量
     * key 数量受版本、服务器、角色、Java 版本数量限制，不做回收
     */
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new(StringComparer.Ordinal);

    /**
     * 获取一组资源锁
     * @param keys 资源键
     * @return 锁句柄，释放时逆序释放全部锁
     */
    public static async Task<IDisposable> AcquireAsync(params string[] keys)
    {
        // 去重并按固定顺序排序，保证多个调用方以相同顺序获取锁
        var orderedKeys = keys.Distinct(StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToArray();
        var acquired = new List<(string Key, SemaphoreSlim Semaphore)>(orderedKeys.Length);
        try
        {
            foreach (var key in orderedKeys)
            {
                var semaphore = Locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
                await semaphore.WaitAsync();
                acquired.Add((key, semaphore));
            }
            return new LockHandle(acquired);
        }
        catch
        {
            // 获取过程中出现异常，释放已获取的锁
            for (var i = acquired.Count - 1; i >= 0; i--)
            {
                acquired[i].Semaphore.Release();
            }
            throw;
        }
    }

    /**
     * 资源锁句柄
     */
    private sealed class LockHandle(List<(string Key, SemaphoreSlim Semaphore)> acquired) : IDisposable
    {
        /**
         * 是否已释放
         */
        private bool _disposed;

        /**
         * 释放已获取的全部资源锁
         */
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            // 逆序释放，避免与获取顺序交叉
            for (var i = acquired.Count - 1; i >= 0; i--)
            {
                acquired[i].Semaphore.Release();
            }
        }
    }
}

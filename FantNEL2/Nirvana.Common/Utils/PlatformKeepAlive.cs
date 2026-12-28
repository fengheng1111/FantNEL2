using System;
using System.Collections.Generic;
using System.Threading;
using Serilog;

namespace Nirvana.Common.Utils;

/**
 * 平台后台保活钩子
 * 移动端宿主注册该钩子后，代理运行期间可阻止系统冻结后台进程
 * 允许多个代理同时存在，只有最后一个持有者释放后才关闭保活
 */
public static class PlatformKeepAlive
{
    /**
     * 后台保活切换钩子，参数为是否启用
     */
    private static Action<bool>? _setEnabled;

    /**
     * 当前持有保活的代理，重复获取与重复释放均为空操作
     */
    private static readonly HashSet<object> Owners = new(ReferenceEqualityComparer.Instance);

    /**
     * 并发保护锁，获取与释放可能来自不同代理的线程
     */
    private static readonly Lock OwnersLock = new();

    /**
     * 注册后台保活切换钩子
     * @param action 钩子，参数为是否启用后台保活
     */
    public static void SetHandler(Action<bool> action)
    {
        lock (OwnersLock)
        {
            _setEnabled = action;
        }
    }

    /**
     * 获取一次后台保活，第一个持有者获取时启用
     * @param owner 持有者，通常为代理服务实例
     */
    public static void Acquire(object owner)
    {
        lock (OwnersLock)
        {
            if (!Owners.Add(owner))
            {
                return;
            }
            if (Owners.Count is 1)
            {
                Invoke(true);
            }
        }
    }

    /**
     * 释放一次后台保活，最后一个持有者释放时关闭
     * @param owner 持有者，通常为代理服务实例
     */
    public static void Release(object owner)
    {
        lock (OwnersLock)
        {
            if (!Owners.Remove(owner))
            {
                return;
            }
            if (Owners.Count is 0)
            {
                Invoke(false);
            }
        }
    }

    /**
     * 调用平台钩子，钩子异常不影响代理运行
     */
    private static void Invoke(bool enabled)
    {
        try
        {
            _setEnabled?.Invoke(enabled);
        }
        catch (Exception e)
        {
            Log.Error(e, "切换后台保活状态失败: {Enabled}", enabled);
        }
    }
}

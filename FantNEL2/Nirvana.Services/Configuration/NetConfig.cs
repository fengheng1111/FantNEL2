using System;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Services.Models;
using Serilog;

namespace Nirvana.Services.Configuration;

/**
 * 网络接口配置访问
 * 主配置每次实时获取，更新配置带缓存，过期后先返回旧值并在后台异步刷新
 */
public static class NetConfig
{
    /**
     * 配置项锁
     */
    private static readonly Lock Lock = new();

    /**
     * 可懒加载的主配置项
     */
    private static EntityUpdate? _updateConfig;

    /**
     * 配置项最后更新时间戳
     */
    private static int _updateConfigLastUpdateTime;

    /**
     * 获取主配置
     * @return 主配置 JSON 对象
     */
    public static JsonObject GetMainConfig()
    {
        lock (Lock)
        {
            return X19Extensions.Nirvana.Get<JsonObject>("/api/v1/fantnel/config");
        }
    }

    /**
     * 获取应用更新配置，缓存过期时后台异步刷新
     * @return 更新配置
     */
    public static EntityUpdate GetUpdateConfig()
    {
        return IsConfigExpired(() =>
        {
            _updateConfigLastUpdateTime = Environment.TickCount;
            _updateConfig = X19Extensions.Nirvana.Get<EntityUpdate>("/api/v1/fantnel/update-config");
            return _updateConfig;
        }, _updateConfig, _updateConfigLastUpdateTime);
    }

    /**
     * 判断配置缓存是否过期，过期时触发刷新
     * 缓存为空时同步加载；距上次刷新超过 timeout（默认 5 秒）时在后台异步刷新，本次仍返回旧值
     * @param onExpired 重新加载配置并更新缓存的委托
     * @param config 当前缓存的配置，为空表示尚未加载
     * @param lastUpdateTime 上次刷新时的时间戳
     * @param timeout 过期阈值，单位毫秒
     * @return 当前可用的配置
     */
    private static T IsConfigExpired<T>(Func<T> onExpired, T? config, int lastUpdateTime, int timeout = 5000)
    {
        if (config is null)
        {
            lock (Lock)
            {
                return onExpired();
            }
        }
        if (Environment.TickCount - lastUpdateTime > timeout)
        {
            _ = Task.Run(() =>
            {
                try
                {
                    lock (Lock)
                    {
                        onExpired();
                    }
                }
                catch (Exception e)
                {
                    Log.Error(e, "更新配置项失败");
                }
            });
        }
        return config;
    }

}

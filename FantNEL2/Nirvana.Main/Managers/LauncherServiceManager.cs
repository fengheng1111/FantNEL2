using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Models.Launcher;
using Nirvana.Main.Models.MainQueueTask;
using Nirvana.Main.Services;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 启动器服务管理器
 * 管理代理服务实例的注册、启动、查询和关闭
 */
public static class LauncherServiceManager
{
    /**
     * 已注册的启动器服务列表（运行中的代理实例）
     */
    private static readonly List<LauncherService> LauncherService = [];

    /**
     * 服务列表信号量，只保护列表的增删查，不覆盖耗时的启动流程
     */
    private static readonly SemaphoreSlim ServiceLock = new(1, 1);

    /**
     * 启动代理
     * @param launcher 启动配置
     */
    public static void StartProxy(EntityLauncher launcher)
    {
        // 创建主队列任务
        var mainQueueTask = new EntityMainQueueTask
        {
            Name = launcher.StartName
        };
        // 创建启动服务
        var launcherService = new LauncherService
        {
            Launcher = launcher,
            MainQueueTask = mainQueueTask
        };
        // 添加主队列任务
        MainQueueTaskManager.AddMainQueueTask(mainQueueTask);
        // 添加启动代理服务，并获取旧服务
        var oldService = AddLauncherServiceAndGetOldService(launcherService);
        // 启动流程异步执行，启动资源由 LauncherService 内部按版本、服务器串行
        _ = Task.Run(async () =>
        {
            try
            {
                // 关闭旧服务，确保旧代理释放资源后再启动新代理
                if (oldService is not null)
                {
                    await oldService.EndGameAsync();
                }
                // 排队期间服务可能已被 EndNetGame/EndAllProxyServices 关闭，仍注册时才启动
                if (IsLauncherServiceRegistered(launcherService))
                {
                    // 启动代理
                    await launcherService.StartProxyAsync();
                }
            }
            catch (Exception e)
            {
                // 异常未被处理时队列会一直停留在运行中，这里统一标记为失败并记录日志
                mainQueueTask.Status = MainQueueTaskStatusEnum.Failed;
                Log.Error(e, "启动代理失败: {StartName}", launcher.StartName);
            }
        });
    }

    /**
     * 注册启动器服务，并返回同一启动器被替换的旧服务
     * 同一启动器已有运行中、暂停中或启动中的服务时拒绝并抛出异常
     * @param launcherService 启动器服务
     * @return 被替换的旧服务，没有旧服务时为 null
     */
    private static LauncherService? AddLauncherServiceAndGetOldService(LauncherService launcherService)
    {
        LauncherService? oldService = null;
        ServiceLock.Wait();
        try
        {
            var item = FindLauncherService(launcherService);
            if (item is not null)
            {
                if (item.MainQueueTask.Status is MainQueueTaskStatusEnum.Running or MainQueueTaskStatusEnum.Paused or MainQueueTaskStatusEnum.Starting)
                {
                    // 拒绝时标记新任务失败，避免留下 Pending 任务
                    launcherService.MainQueueTask.Status = MainQueueTaskStatusEnum.Failed;
                    throw ErrorCodes.GameStartRunning.ThrowException();
                }
                LauncherService.Remove(item);
                oldService = item;
            }
            // 注册即进入运行中，避免排队期间被同启动器的新请求替换
            launcherService.MainQueueTask.Status = MainQueueTaskStatusEnum.Running;
            LauncherService.Add(launcherService);
            return oldService;
        }
        finally
        {
            ServiceLock.Release();
        }
    }

    /**
     * 检查启动器服务是否已注册
     * @param launcherService 启动器服务
     * @return 是否已注册
     */
    private static bool IsLauncherServiceRegistered(LauncherService launcherService)
    {
        ServiceLock.Wait();
        try
        {
            return LauncherService.Contains(launcherService);
        }
        finally
        {
            ServiceLock.Release();
        }
    }

    /**
     * 获取指定启动服务
     * @param id 启动器服务ID
     * @return 找到的启动器服务，不存在时返回 null
     */
    public static LauncherService? GetLauncherServiceById(string id)
    {
        return GetLauncherServiceById(Guid.Parse(id));
    }

    /**
     * 获取指定启动服务
     * @param id 启动器服务ID
     * @return 找到的启动器服务，不存在时返回 null
     */
    private static LauncherService? GetLauncherServiceById(Guid id)
    {
        ServiceLock.Wait();
        try
        {
            return FindLauncherServiceById(id);
        }
        finally
        {
            ServiceLock.Release();
        }
    }

    /**
     * 查找指定启动服务（调用方需持有 ServiceLock）
     * @param id 启动器服务ID
     * @return 找到的启动器服务，不存在时返回 null
     */
    private static LauncherService? FindLauncherServiceById(Guid id)
    {
        return LauncherService.FirstOrDefault(item => id == item.Id);
    }

    /**
     * 查找指定启动服务（调用方需持有 ServiceLock）
     * @param launcherService 启动器服务
     * @return 启动器服务
     */
    private static LauncherService? FindLauncherService(LauncherService launcherService)
    {
        // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
        foreach (var item in LauncherService)
        {
            if (launcherService.Launcher.Equals(item.Launcher))
            {
                return item;
            }
        }
        return null;
    }

    /**
     * 获取运行中的代理实例列表
     * @return 代理实例列表
     */
    public static LauncherService[] GetProxyList()
    {
        ServiceLock.Wait();
        try
        {
            return [.. LauncherService.Where(launcherService => launcherService.GameStatus is 2 && launcherService.IsRunningProxy())];
        }
        finally
        {
            ServiceLock.Release();
        }
    }

    /**
     * 关闭网络服或租赁服的服务（当前仅代理服务）
     * 先从服务列表移除，再在服务锁外关闭服务
     * @param id 服务ID
     */
    public static void EndNetGame(string id)
    {
        LauncherService? launcherService;
        ServiceLock.Wait();
        try
        {
            launcherService = FindLauncherServiceById(Guid.Parse(id));
            if (launcherService is not null)
            {
                LauncherService.Remove(launcherService);
            }
        }
        finally
        {
            ServiceLock.Release();
        }
        // 关闭服务不占用服务锁
        if (launcherService is not null)
        {
            _ = launcherService.EndGameAsync();
        }
    }

    /**
     * 关闭所有运行中的代理服务，并清空服务列表
     */
    public static async Task EndAllProxyServicesAsync()
    {
        LauncherService[] launcherServices;
        await ServiceLock.WaitAsync();
        try
        {
            launcherServices = [.. LauncherService];
            LauncherService.Clear();
        }
        finally
        {
            ServiceLock.Release();
        }
        await Task.WhenAll(launcherServices.Select(item => item.EndGameAsync()));
    }

}

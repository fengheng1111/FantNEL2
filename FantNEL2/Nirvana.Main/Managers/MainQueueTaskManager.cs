using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Nirvana.Common.Utils;
using Nirvana.Main.Models.MainQueueTask;

namespace Nirvana.Main.Managers;

/**
 * 主队列任务管理器
 */
public static class MainQueueTaskManager
{
    /**
     * 刷新后台保活状态
     * 运行中或正在启动的任务持有保活，其余状态释放
     * 底层按持有者计数，多个任务与其它服务可同时持有
     * @param task 状态发生变化的主队列任务
     */
    public static void SyncKeepAlive(EntityMainQueueTask task)
    {
        if (task.Status is MainQueueTaskStatusEnum.Running or MainQueueTaskStatusEnum.Starting)
        {
            PlatformKeepAlive.Acquire(task);
        }
        else
        {
            PlatformKeepAlive.Release(task);
        }
    }

    /**
     * 主队列任务队列
     */
    private static readonly List<EntityMainQueueTask> MainQueueTasks = [];

    /**
     * 队列安全锁
     */
    private static readonly Lock Lock = new();

    /**
     * 添加主队列任务
     * @param task 主队列任务
     */
    public static void AddMainQueueTask(EntityMainQueueTask task)
    {
        lock (Lock)
        {
            MainQueueTasks.Add(task);
        }
    }

    /**
     * 获取未结束的主队列任务，排除已完成、失败、已取消的任务
     * @return 未结束的主队列任务列表
     */
    public static EntityMainQueueTask[] GetMainQueueTasks()
    {
        lock (Lock)
        {
            var list = MainQueueTasks.Where(task => task.Status is not (MainQueueTaskStatusEnum.Completed or MainQueueTaskStatusEnum.Failed or MainQueueTaskStatusEnum.Cancelled)).ToArray();
            return list;
        }
    }

    /**
     * 暂停指定主队列任务
     * @param id 主队列任务ID
     */
    public static void PauseMainQueueTask(Guid id)
    {
        lock (Lock)
        {
            var task = MainQueueTasks.Find(t => t.Id == id);
            task?.Pause();
        }
    }

    /**
     * 继续指定主队列任务
     * @param id 主队列任务ID
     */
    public static void ContinueMainQueueTask(Guid id)
    {
        lock (Lock)
        {
            var task = MainQueueTasks.Find(t => t.Id == id);
            task?.Resume();
        }
    }

    /**
     * 取消指定主队列任务
     * @param id 主队列任务ID
     */
    public static void StopMainQueueTask(Guid id)
    {
        lock (Lock)
        {
            var task = MainQueueTasks.Find(t => t.Id == id);
            task?.Cancel();
        }
    }

}

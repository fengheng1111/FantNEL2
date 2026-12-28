using System;
using System.Text.Json.Serialization;
using Nirvana.Main.Managers;

namespace Nirvana.Main.Models.MainQueueTask;

/**
 * 主队列任务，包含任务状态并负责同步后台保活
 */
public class EntityMainQueueTask : EntityMainQueueTaskItem
{
    /**
     * 队列状态
     */
    private MainQueueTaskStatusEnum _status = MainQueueTaskStatusEnum.Pending;

    /**
     * 任务ID
     */
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    /**
     * 队列状态
     */
    [JsonPropertyName("status")]
    public MainQueueTaskStatusEnum Status
    {
        get => _status;
        set
        {
            _status = value;
            // 运行状态变化时同步后台保活，避免切到后台后被系统冻结
            MainQueueTaskManager.SyncKeepAlive(this);
        }
    }

    /**
     * 任务创建时间
     */
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /**
     * 暂停任务
     */
    public new void Pause()
    {
        Status = MainQueueTaskStatusEnum.Paused;
        base.Pause();
    }

    /**
     * 继续任务
     */
    public new void Resume()
    {
        Status = MainQueueTaskStatusEnum.Running;
        base.Resume();
    }

    /**
     * 取消任务
     */
    public new void Cancel()
    {
        Status = MainQueueTaskStatusEnum.Cancelled;
        base.Cancel();
    }

}

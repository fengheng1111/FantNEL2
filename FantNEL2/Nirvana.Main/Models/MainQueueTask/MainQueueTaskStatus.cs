namespace Nirvana.Main.Models.MainQueueTask;

/**
 * 主队列任务状态
 */
public enum MainQueueTaskStatusEnum
{
    /**
     * 待执行
     */
    Pending = 0,

    /**
     * 运行中
     */
    Running = 1,

    /**
     * 暂停
     */
    Paused = 2,

    /**
     * 正在启动
     */
    Starting = 3,

    /**
     * 已完成
     */
    Completed = 4,

    /**
     * 失败
     */
    Failed = 5,

    /**
     * 已取消
     */
    Cancelled = 6
}

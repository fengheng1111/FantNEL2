using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 主界面接口控制器
 * 提供主队列任务的查询、暂停、继续、取消接口
 */
public static class MainController
{

    /**
     * 获取所有主队列任务
     */
    public static async Task GetMainQueueTasks(IHttpContext ctx)
    {
        var tasks = MainQueueTaskManager.GetMainQueueTasks();
        await ErrorCodes.Success.SendJsonAsync(ctx, tasks);
    }

    /**
     * 暂停指定主队列任务
     */
    public static async Task PauseMainQueueTask(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        MainQueueTaskManager.PauseMainQueueTask(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 继续指定主队列任务
     */
    public static async Task ContinueMainQueueTask(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        MainQueueTaskManager.ContinueMainQueueTask(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 取消指定主队列任务
     */
    public static async Task StopMainQueueTask(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        MainQueueTaskManager.StopMainQueueTask(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }
}

using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 安全验证控制器
 * 向浏览器暴露当前待处理的验证信息与确认/取消接口
 */
public static class SecurityVerifyController
{
    /**
     * 获取当前待处理的安全验证信息
     */
    public static async Task GetCurrent(IHttpContext ctx)
    {
        var current = SecurityVerifyService.GetCurrent();
        await ErrorCodes.Success.SendJsonAsync(ctx, current);
    }

    /**
     * 确认已完成验证（后端将复用同一份凭证重新检查）
     */
    public static async Task Confirm(IHttpContext ctx)
    {
        var id = ctx.GetRouteValue("id");
        var resolved = SecurityVerifyService.Resolve(id, true);
        await ErrorCodes.Success.SendJsonAsync(ctx, resolved);
    }

    /**
     * 取消当前验证（登录请求随即失败返回）
     */
    public static async Task Cancel(IHttpContext ctx)
    {
        var id = ctx.GetRouteValue("id");
        var resolved = SecurityVerifyService.Resolve(id, false);
        await ErrorCodes.Success.SendJsonAsync(ctx, resolved);
    }
}

using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main;
using Nirvana.Services.Utils;
using Nirvana.Services.Configuration;
using Nirvana.Services.Messages.Models.Vo;

namespace Nirvana.Services.Controller;

/**
 * 主界面接口控制器
 * 提供主配置获取与外部链接打开接口
 */
public static class IndexController
{
    /**
     * 获取主配置
     */
    public static async Task GetMainConfig(IHttpContext ctx)
    {
        var config = NetConfig.GetMainConfig();
        await ErrorCodes.Success.SendJsonAsync(ctx, config);
    }

    /**
     * 打开指定网页
     */
    public static async Task OpenHref(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<OpenHrefVo>();
        PlatformActions.OpenUrl(obj.Href);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

}

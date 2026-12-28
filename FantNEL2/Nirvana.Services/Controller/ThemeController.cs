using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Utils.Errors;
using Nirvana.Services.Utils;
using Nirvana.Services.Messages.Models.Vo;

namespace Nirvana.Services.Controller;

/**
 * 主题控制器
 * 读写主题配置
 */
public static class ThemeController
{
    /**
     * 获取主题信息
     */
    public static async Task GetTheme(IHttpContext ctx)
    {
        var theme = AppConfig.Config.GetValue<string>("theme");
        await ErrorCodes.Success.SendJsonAsync(ctx, theme);
    }

    /**
     * 设置主题
     */
    public static async Task SetTheme(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<SetThemeVo>();
        AppConfig.Config.SetValue("theme", obj.Name);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

}

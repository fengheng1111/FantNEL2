using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Models.SysConfig;
using Nirvana.Common.Utils.Errors;
using Nirvana.Services.Utils;
using Nirvana.Services.Utils.ViewLogger;

namespace Nirvana.Services.Controller;

/**
 * 系统配置控制器
 * 提供系统配置读写、运行日志与主题读取接口
 */
public static class SysConfigController
{
    /**
     * 获取全部系统配置
     */
    public static async Task GetConfig(IHttpContext ctx)
    {
        var config = AppConfig.Config.GetJsonObject();
        await ErrorCodes.Success.SendJsonAsync(ctx, config);
    }

    /**
     * 设置单个系统配置项
     */
    public static async Task SetConfig(IHttpContext ctx)
    {
        var sysConfig = await GetSysConfigVo(ctx);
        AppConfig.Config.SetValue(sysConfig.Name, sysConfig.Value);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取设置配置Vo
     */
    private static async Task<SysConfigSetVo> GetSysConfigVo(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<SysConfigSetVo>();
        return obj;
    }

    /**
     * 获取日志内容
     */
    public static async Task SysLogs(IHttpContext ctx)
    {
        var logs = InMemorySink.GetLogs();
        await ErrorCodes.Success.SendJsonAsync(ctx, logs);
    }

    /**
     * 清空日志内容
     */
    public static async Task SysLogsClear(IHttpContext ctx)
    {
        InMemorySink.Clear();
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取主题名称
     */
    public static async Task GetThemeName(IHttpContext ctx)
    {
        var theme = AppConfig.Config.GetValue<string>("theme");
        await ErrorCodes.Success.SendJsonAsync(ctx, theme);
    }

}

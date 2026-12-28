using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 插件控制器
 * 提供插件列表查询、安装、卸载、启用、禁用与状态查询接口
 */
public static class SysPluginController
{
    /**
     * 获取可安装插件列表
     */
    public static async Task GetAvailablePluginList(IHttpContext ctx)
    {
        var plugins = await PluginsManager.GetInstallPlugins();
        await ErrorCodes.Success.SendJsonAsync(ctx, plugins);
    }

    /**
     * 安装指定插件
     */
    public static async Task InstallPlugin(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToInt("id");
        await PluginsManager.InstallPluginById(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);

    }

    /**
     * 卸载指定插件
     */
    public static async Task UninstallPlugin(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToInt("id");
        await PluginsManager.UninstallPluginById(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取指定插件的状态信息
     */
    public static async Task GetPluginInfo(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToInt("id");
        var plugin = await PluginsManager.GetEntityPluginStatusById(id);
        await ErrorCodes.Success.SendJsonAsync(ctx, plugin);
    }

    /**
     * 禁用指定插件
     */
    public static async Task DisablePlugin(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToInt("id");
        await PluginsManager.DisablePluginById(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 启用指定插件
     */
    public static async Task EnablePlugin(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToInt("id");
        await PluginsManager.EnablePluginById(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取已安装插件列表
     */
    public static async Task GetPluginList(IHttpContext ctx)
    {
        var plugins = await PluginsManager.GetPlugins();
        await ErrorCodes.Success.SendJsonAsync(ctx, plugins);
    }

}

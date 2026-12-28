using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients.Server;
using Nirvana.Main.Managers;
using Nirvana.Main.Models;
using Nirvana.Main.Models.NetServer;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 网络服控制器
 * 提供网络服列表、搜索、详情、角色管理、代理启动以及服务关闭等接口
 */
public static class NetServerController
{

    /**
     * 分页获取可用的网络服列表
     */
    public static async Task GetNetServerList(IHttpContext ctx)
    {
        var page = ctx.GetRouteValueToInt("page");
        var list = await NetServer.GetAvailableNetGamesAsync(page);
        await ErrorCodes.Success.SendJsonAsync(ctx, list);
    }

    /**
     * 搜索服务器
     */
    public static async Task SearchNetServer(IHttpContext ctx)
    {
        var request = await GetSearchRequest(ctx);
        // 搜索服务器
        var list = await NetServer.SearchNetGamesAsync(request.Keyword);
        // 转换为包含图片的列表
        var imageList = ServersManager.ListToImageList(list);
        await ErrorCodes.Success.SendJsonAsync(ctx, imageList);
    }

    /**
     * 获取搜索参数
    */
    private static async Task<NetServerSearchVo> GetSearchRequest(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<NetServerSearchVo>();
        return obj;
    }

    /**
     * 获取服务器详情
     */
    public static async Task GetNetServerDetail(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var detail = await NetServer.GetNetGameDetailAsync(itemId);
        await ErrorCodes.Success.SendJsonAsync(ctx, detail);
    }

    /**
     * 获取网络服下的角色列表
     */
    public static async Task GetNetServerRoleList(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var characterList = await NetServer.GetUserCharactersAsync(itemId);
        await ErrorCodes.Success.SendJsonAsync(ctx, characterList);
    }

    /**
     * 创建角色
     */
    public static async Task CreateNetServerCharacter(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var request = await ctx.DeserializePostBodySafe<AddUserCharactersVo>();
        if (request.Name.Length < 3)
        {
            throw ErrorCodes.CharacterNameLength.ThrowException(request.Name);
        }
        var result = await NetServer.AddCharacterAsync(itemId, request.Name);
        await ErrorCodes.Success.SendJsonAsync(ctx, result);
    }

    /**
     * 启动代理
     */
    public static async Task StartNetServerProxy(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var request = await ctx.DeserializePostBodySafe<NetServerStartProxyVo>();
        await ServersManager.StartNetProxy(itemId, request.CharacterId);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取服务器下所有已登录账号的角色列表
     */
    public static async Task GetNetServerMultiRoles(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var list = await ServersManager.GetAllAccountCharactersAsync(itemId);
        await ErrorCodes.Success.SendJsonAsync(ctx, list);
    }

    /**
     * 批量启动代理
     */
    public static async Task StartNetServerMultiProxy(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        var request = await ctx.DeserializePostBodySafe<NetServerBatchStartProxyVo>();
        await ServersManager.StartNetProxyBatch(itemId, request.Characters);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取启动代理列表
     */
    public static async Task GetNetServerProxyList(IHttpContext context)
    {
        var proxyList = LauncherServiceManager.GetProxyList();
        await ErrorCodes.Success.SendJsonAsync(context, proxyList);
    }

    /**
     * 关闭服务，可用于关闭游戏或代理
     * @param itemId 服务ID
     */
    public static async Task EndNetServerGame(IHttpContext ctx)
    {
        var itemId = ctx.GetRouteValue("itemId");
        LauncherServiceManager.EndNetGame(itemId);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }
}

using System.Linq;
using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients.Server;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.RentalServer;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 租赁服控制器
 */
public static class RentalServerController
{
    /**
     * 获取租赁服列表
     */
    public static async Task GetRentalServerList(IHttpContext ctx)
    {
        var page = ctx.GetRouteValueToInt("page");
        var items = await RentalServer.GetAvailableServersAsync(page);
        await ErrorCodes.Success.SendJsonAsync(ctx, items);
    }

    /**
     * 搜索租赁服
     */
    public static async Task SearchRentalServer(IHttpContext ctx)
    {
        var request = await ctx.DeserializePostBodySafe<RentalServerSearchVo>();
        var items = await RentalServer.SearchRentalServerAsync(request.Keyword);
        await ErrorCodes.Success.SendJsonAsync(ctx, items);
    }

    /**
     * 获取租赁服详情
     */
    public static async Task GetRentalServerDetail(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var detail = await RentalServersManager.GetDetailAsync(serverId);
        await ErrorCodes.Success.SendJsonAsync(ctx, detail);
    }

    /**
     * 预取租赁服地址与线路，供启动弹窗与多开页选择线路
     */
    public static async Task GetRentalServerAddress(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var request = await ctx.DeserializePostBodySafe<RentalServerAddressRequestVo>();
        var address = await RentalServersManager.GetAddressAsync(serverId, request.Pwd);
        await ErrorCodes.Success.SendJsonAsync(ctx, address);
    }

    /**
     * 获取租赁服角色列表
     */
    public static async Task GetRentalServerPlayers(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var players = await RentalServer.GetPlayersAsync(serverId);
        var list = players.Select(RentalServerPlayerVo.Create).ToArray();
        await ErrorCodes.Success.SendJsonAsync(ctx, list);
    }

    /**
     * 创建租赁服角色
     */
    public static async Task CreateRentalServerPlayer(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var request = await ctx.DeserializePostBodySafe<RentalServerAddPlayerVo>();
        if (request.Name.Length < 3)
        {
            throw ErrorCodes.CharacterNameLength.ThrowException(request.Name);
        }
        var player = await RentalServer.CreatePlayerAsync(serverId, request.Name);
        await ErrorCodes.Success.SendJsonAsync(ctx, RentalServerPlayerVo.Create(player));
    }

    /**
     * 启动租赁服代理
     */
    public static async Task StartRentalServerProxy(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var request = await ctx.DeserializePostBodySafe<RentalServerStartProxyVo>();
        await RentalServersManager.StartRentalProxy(serverId, request.CharacterId, pwd: request.Pwd, line: request.Line);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取租赁服下所有已登录账号的角色列表
     */
    public static async Task GetRentalServerMultiRoles(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var list = await RentalServersManager.GetAllAccountPlayersAsync(serverId);
        await ErrorCodes.Success.SendJsonAsync(ctx, list);
    }

    /**
     * 批量启动租赁服代理
     */
    public static async Task StartRentalServerMultiProxy(IHttpContext ctx)
    {
        var serverId = ctx.GetRouteValue("serverId");
        var request = await ctx.DeserializePostBodySafe<RentalServerBatchStartProxyVo>();
        await RentalServersManager.StartRentalProxyBatch(serverId, request.Characters,
            request.Pwd, request.Line);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }
}

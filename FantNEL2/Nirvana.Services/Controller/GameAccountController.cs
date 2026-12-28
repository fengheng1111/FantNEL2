using System.Linq;
using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Main.Models;
using Nirvana.Main.Models.Nirvana;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 游戏账号控制器
 * 管理本地游戏账号的增删改查、登录、短信验证码、字段隐藏与优先账号设置
 */
public static class GameAccountController
{
    /**
     * 获取游戏账号列表
     */
    public static async Task GetGameAccountList(IHttpContext ctx)
    {
        var accountList = GameAccountManager.GetAccountList();
        // 以运行时类型序列化，避免按基类 EntityAccount 输出丢失 account/password/sAuth 字段
        await ErrorCodes.Success.SendJsonAsync(ctx, accountList.Cast<object>());
    }

    /**
     * 保存游戏账号
     */
    public static async Task SaveGameAccount(IHttpContext ctx)
    {
        var gameAccountVo = await GetGameAccountVo(ctx);
        GameAccountManager.AddGameAccount(gameAccountVo);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 更新游戏账号
     */
    public static async Task UpdateGameAccount(IHttpContext ctx)
    {
        var gameAccountVo = await GetGameAccountVo(ctx);
        GameAccountManager.UpdateGameAccount(gameAccountVo);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 删除游戏账号
     */
    public static async Task DeleteGameAccount(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        GameAccountManager.DeleteGameAccount(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 登录游戏账号
     */
    public static async Task LoginGameAccount(IHttpContext ctx)
    {
        var loginGameAccountVo = await GetLoginGameAccountVo(ctx);
        GameAccountManager.LoginGameAccount(loginGameAccountVo);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 发送短信验证码（网易手机号登录）
     */
    public static async Task SendSmsCode(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        GameAccountManager.SendSmsCode(id);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 设置游戏账号字段隐藏状态
     */
    public static async Task SetGameAccountHide(IHttpContext ctx)
    {
        var id = ctx.GetRouteValueToGuid("id");
        var hideVo = await ctx.DeserializePostBodySafe<GameAccountHideVo>();
        GameAccountManager.SetAccountHideFlags(id, hideVo.HideUserId, hideVo.HideAccount);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 获取登录游戏账号Vo
     */
    private static async Task<LoginGameAccountVo> GetLoginGameAccountVo(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<LoginGameAccountVo>();
        return obj;
    }

    /**
     * 获取游戏账号Vo
     */
    private static async Task<GameAccountVo> GetGameAccountVo(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<GameAccountVo>();
        return obj;
    }

    /**
     * 获取已登录账号列表
     */
    public static async Task GetLoginGameAccountList(IHttpContext ctx)
    {
        var accountList = GameAccountManager.GetLoginAccountList();
        await ErrorCodes.Success.SendJsonAsync(ctx, accountList.Cast<object>());
    }

    /**
     * 从 Nac4399 账号池随机分配并保存账号，不会自动登录
     */
    public static async Task RandomLoginGameAccount(IHttpContext ctx)
    {
        var validateVo = await ctx.DeserializePostBodySafe<Nac4399ValidateVo>();
        var account = await GameAccountManager.RandomLoginNac4399(validateVo);
        await ErrorCodes.Success.SendJsonAsync(ctx, account);
    }

    /**
     * 设置为优先游戏账号
     */
    public static async Task SetPrimaryGameAccount(IHttpContext ctx)
    {
        var id = ctx.GetRouteValue("id");
        var flag = GameAccountManager.SetPriorityAccount(id);
        await ErrorCodes.Success.SendJsonAsync(ctx, flag);
    }

}

using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Nirvana;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 涅槃账号控制器
 * 提供涅槃账号登录与登录信息查询接口
 */
public static class NirvanaController
{
    /**
     * 登录涅槃账号
     */
    public static async Task Login(IHttpContext ctx)
    {
        var request = await GetLoginRequest(ctx);
        var result = await NirvanaManager.Login(request.Account, request.Password);
        await ErrorCodes.Success.SendJsonAsync(ctx, result);
    }

    /**
     * 获取登录参数
    */
    private static async Task<LoginNirvanaVo> GetLoginRequest(IHttpContext ctx)
    {
        var obj = await ctx.DeserializePostBodySafe<LoginNirvanaVo>();
        return obj;
    }

    /**
     * 获取涅槃账号登录信息
     */
    public static async Task LoginInfo(IHttpContext context)
    {
        var result = await NirvanaManager.LoginInfo();
        await ErrorCodes.Success.SendJsonAsync(context, result);
    }
}

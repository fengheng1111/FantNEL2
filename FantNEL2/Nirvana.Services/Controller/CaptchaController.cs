using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 4399 验证码控制器
 * 提供验证码图片、验证码ID 与自动识别结果的获取及刷新接口
 */
public static class CaptchaController
{
    /**
     * 获取4399验证码图片
     */
    public static async Task GetCaptcha4399(IHttpContext ctx)
    {
        var captchaBytes = CaptchaManager.GetCaptcha4399Bytes();
        ctx.Response.ContentType = "image/png";
        await using var stream = ctx.OpenResponseStream();
        await stream.WriteAsync(captchaBytes);
    }

    /**
     * 获取4399验证码图片ID
     */
    public static async Task GetCaptcha4399Id(IHttpContext ctx)
    {
        var captchaId = CaptchaManager.GetCaptcha4399Id();
        await ErrorCodes.Success.SendJsonAsync(ctx, captchaId);
    }

    /**
     * 刷新4399验证码并返回新的验证码ID
     */
    public static async Task RefreshCaptcha4399(IHttpContext ctx)
    {
        CaptchaManager.RefreshCaptcha4399();
        var captchaId = CaptchaManager.GetCaptcha4399Id();
        await ErrorCodes.Success.SendJsonAsync(ctx, captchaId);
    }

    /**
     * 获取4399验证码图片内容
     */
    public static async Task GetCaptcha4399Content(IHttpContext ctx)
    {
        var context = await CaptchaManager.GetCaptcha4399ContentAsync();
        await ErrorCodes.Success.SendJsonAsync(ctx, context);
    }
}

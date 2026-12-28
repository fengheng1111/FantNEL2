using System;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;

namespace Nirvana.Main.Managers;

/**
 * 4399 登录验证码管理器
 * 维护验证码图片与验证码 ID，供 4399 账号登录时使用
 */
public static class CaptchaManager
{
    // 验证码读写锁，保护验证码图片与验证码 ID
    private static readonly Lock LoginLock = new();

    // 4399 验证码图片字节
    private static byte[] _captcha4399Bytes = [];

    // 4399 验证码 ID
    private static string _session4399Id = string.Empty;

    /**
     * 刷新 4399 验证码
     * 生成新的验证码 ID 并拉取验证码图片
     */
    public static void RefreshCaptcha4399()
    {
        lock (LoginLock)
        {
            _session4399Id = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            _captcha4399Bytes = X19Extensions.Pt4399.GetBytes("/ptlogin/captcha.do?captchaId=" + _session4399Id);
        }
    }

    /**
     * 获取 4399 验证码图片字节
     * @return 验证码图片字节
     */
    public static byte[] GetCaptcha4399Bytes()
    {
        lock (LoginLock)
        {
            GetCaptcha4399Id();
            return _captcha4399Bytes;
        }
    }

    /**
     * 获取 4399 验证码 ID
     * 尚未生成验证码时自动刷新
     * @return 验证码 ID
     */
    public static string GetCaptcha4399Id()
    {
        lock (LoginLock)
        {
            if (string.IsNullOrWhiteSpace(_session4399Id))
            {
                RefreshCaptcha4399();
            }
            return _session4399Id;
        }
    }

    /**
     * 异步识别 4399 验证码图片内容
     * @return 验证码内容识别结果
     */
    public static async Task<string> GetCaptcha4399ContentAsync()
    {
        var response = await X19Extensions.Nirvana.PostSync<ApiResponse<string>>("/api/fantnel/captcha", _captcha4399Bytes);
        return response.GetData();
    }

    /**
     * 同步获取 4399 验证码内容（阻塞等待识别结果）
     * @return 验证码内容识别结果
     */
    public static string GetCaptcha4399Content()
    {
        var response = GetCaptcha4399ContentAsync().GetAwaiter().GetResult();
        return response;
    }

}

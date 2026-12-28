using System;
using System.Threading.Tasks;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities.Nirvana;
using Nirvana.Main.Entities.Nirvana.Nac;
using Nirvana.Main.Models.Nirvana;

namespace Nirvana.Main.Managers;

/**
 * 涅槃账号管理器
 * 负责涅槃账号登录、账号信息查询、剩余天数获取与 Nac4399 账号池分配
 */
public static class NirvanaManager
{
    /**
     * 登录涅槃账号
     * token 长度大于 10 时保存账号与 token 到配置
     * @param username 用户名
     * @param password 密码
     * @return 登录结果
    */
    public static async Task<LoginNirvana> Login(string username, string password)
    {
        var result = await X19Extensions.Nirvana.PostSync<ApiResponse<LoginNirvana>>("/api/v1/auth/sessions", new LoginNirvanaDto
        {
            Account = username,
            Password = password
        });
        // token 长度大于 10 时保存账号与 token 到配置
        var loginResult = result.GetData();
        // ReSharper disable once InvertIf
        if (loginResult.Token.Length > 10)
        {
            AppConfig.Config.SetValue("nirvana_account", username);
            AppConfig.Config.SetValue("nirvana_token", loginResult.Token);
        }
        return loginResult;
    }

    /**
     * 获取涅槃账号登录信息
     * 账号已过期时清除本地保存的账号与 token，并继续抛出异常
     * @return 涅槃账号信息
     */
    public static async Task<NirvanaAccountVo> LoginInfo()
    {
        try
        {
            // 从配置读取账号与 token
            var (account, token) = AppConfig.GetAccount();
            // 登录账号
            var result = await LoginInfo(account, token);
            // 转换为登录信息模型
            var vo = new NirvanaAccountVo
            {
                Days = result.Days,
                Nac4399Free = result.Nac4399Free,
                Nac4399Count = result.Nac4399Count
            };
            return vo;
        }
        catch (CodeException codeException)
        {
            // ReSharper disable once InvertIf
            if (codeException.Response.Message.Contains("已过期"))
            {
                AppConfig.Config.SetValue("nirvana_account", string.Empty);
                AppConfig.Config.SetValue("nirvana_token", string.Empty);
            }
            throw;
        }
    }

    /**
     * 获取涅槃账号剩余天数
     * @return 剩余天数，查询失败时返回 0
     */
    public static async Task<double> LoginDay()
    {
        try
        {
            // 获取涅槃账号登录信息
            var result = await LoginInfo();
            // 返回剩余天数
            return result.Days;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    /**
     * 获取涅槃账号登录信息
     * @param account 涅槃账号
     * @param token 涅槃账号 token
     * @return 涅槃账号信息
     */
    private static async Task<NirvanaAccountInfo> LoginInfo(string account, string token)
    {
        var result = await X19Extensions.Nirvana.GetSync<ApiResponse<NirvanaAccountInfo>>($"/api/v1/accounts/{account}?mode=fantnel&token={token}");
        return result.GetData();
    }

    /**
     * 从 Nac4399 账号池分配随机账号
     * @param validateVo 极验验证结果
     * @return 分配到的账号
     */
    public static async Task<Nac4399Account> AllocateNac4399(Nac4399ValidateVo validateVo)
    {
        // 从配置读取账号与 token
        var (account, token) = AppConfig.GetAccount();
        // 携带极验验证结果请求账号池分配
        var result = await X19Extensions.Nirvana.PostSync<ApiResponse<Nac4399Account>>("/api/v1/nac4399/accounts/allocations", new Nac4399Request
        {
            Account = account,
            Token = token,
            LotNumber = validateVo.LotNumber,
            CaptchaOutput = validateVo.CaptchaOutput,
            PassToken = validateVo.PassToken,
            GenTime = validateVo.GenTime
        });
        return result.GetData();
    }

}

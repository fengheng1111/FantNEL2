using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities;
using Nirvana.Main.Entities.Logins.Authentication;
using Nirvana.Main.Managers;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Clients;

/**
 * WPFLauncher 客户端类
 * 用于与 WPFLauncher 服务进行通信
 */
public static class FLauncher
{

    /**
     * 使用Cookie登录
     * @param cookie sAuth 字符串或 EntityX19CookieRequest JSON
     * @return 登录成功后的用户信息
     */
    public static EntityAuthenticationOtp LoginWithCookie(string cookie)
    {
        return LoginWithCookieAsync(cookie).GetAwaiter().GetResult();
    }

    /**
     * 使用Cookie登录
     * @param cookie sAuth 字符串或 EntityX19CookieRequest JSON
     * @return 登录成功后的用户信息
     */
    private static async Task<EntityAuthenticationOtp> LoginWithCookieAsync(string cookie)
    {
        EntityX19CookieRequest? req;
        try
        {
            req = JsonSerializer.Deserialize<EntityX19CookieRequest>(cookie);
        }
        catch
        {
            req = new EntityX19CookieRequest { SAuth = cookie };
        }

        return req is null ? throw ErrorCodes.FormatError.ThrowException(cookie) : await LoginWithCookieAsync(req);
    }

    /**
     * 使用Cookie登录
     * @param cookie Cookie数据
     * @return 登录成功后的用户信息
     */
    private static async Task<EntityAuthenticationOtp> LoginWithCookieAsync(EntityX19CookieRequest cookie)
    {
        var entity = JsonSerializer.Deserialize<EntityX19Cookie>(cookie.SAuth);
        // 非网易渠道账号需先通过 MgbSdk 完成会话认证
        if (entity is not { LoginChannel: "netease" })
        {
            await MgbSdk.AuthSession(cookie.SAuth);
        }
        Log.Information("[Login] Login with Cookie...");
        // 获取OTP登录信息
        var otp = await LoginOtpAsync(cookie);
        // 认证OTP登录信息
        var authenticationOtp = await AuthenticationOtpAsync(cookie, otp);
        // 返回认证成功后的用户信息
        return authenticationOtp;
    }

    /**
     * 获取OTP登录信息
     * @param cookie Cookie数据
     * @return OTP登录信息
     */
    private static async Task<EntityLoginOtp> LoginOtpAsync(EntityX19CookieRequest cookie)
    {
        var rawText = await X19Extensions.Core.PostSync("/login-otp", cookie);
        var entity = JsonSerializer.Deserialize<EntityFLauncher<EntityLoginOtp>>(rawText);
        return entity is null ? throw ErrorCodes.LoginError.ThrowException(rawText) : entity.GetData();
    }

    /**
     * 认证OTP登录信息
     * @param cookieRequest Cookie请求
     * @param loginOtp OTP登录信息
     * @return 认证成功后的用户信息
     */
    private static async Task<EntityAuthenticationOtp> AuthenticationOtpAsync(EntityX19CookieRequest cookieRequest, EntityLoginOtp loginOtp)
    {
        var entityX19Cookie = JsonSerializer.Deserialize<EntityX19Cookie>(cookieRequest.SAuth);
        if (entityX19Cookie is null)
        {
            throw ErrorCodes.FormatError.ThrowException(cookieRequest.SAuth);
        }
        // 构造认证详情
        var authenticationDetail = new EntityAuthenticationDetail(entityX19Cookie);
        // 构造认证数据
        var authenticationData = new EntityAuthenticationData
        {
            Version = new EntityAuthenticationVersion(),
            SaData = JsonSerializer.Serialize(authenticationDetail),
            SAuth = cookieRequest.SAuth,
            Aid = loginOtp.Aid.ToString(),
            OtpToken = loginOtp.OtpToken
        };
        // 发送加密认证请求
        var entity = await PostEncryptedAsync("/authentication-otp", authenticationData);
        Log.Information("[Login] authentication-otp code={Code}, message={Message}", entity.Code, entity.Message);
        return entity.GetData();
    }

    /**
     * 发送加密认证请求并解析响应
     * @param path 请求路径
     * @param authenticationData 认证数据
     * @param signContent 参与 Token 签名的明文内容
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @return 认证响应
     */
    private static async Task<EntityFLauncher<EntityAuthenticationOtp>> PostEncryptedAsync(
        string path,
        EntityAuthenticationData authenticationData,
        string signContent = "",
        Action<EntityX19Action>? onAction = null)
    {
        // 构造认证请求体
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(authenticationData));
        // 加密认证请求体
        var encryptedBody = HttpUtil.HttpEncrypt(body);
        // 发送认证请求
        var (response, action) = await X19Extensions.Core.BytesPostBytesSyncWithAction(path, encryptedBody, signContent, onAction);
        // 解密认证响应体
        var decryptedResponse = HttpUtil.HttpDecrypt(response);
        // 检查认证响应体是否为空
        if (decryptedResponse is null)
        {
            Log.Error("[Login] {Path} decrypt failed, response={Response}", path, Convert.ToHexString(response));
            throw ErrorCodes.DecryptError.ThrowException(authenticationData);
        }
        // 解析认证响应体
        var utf8Response = Encoding.UTF8.GetString(decryptedResponse);
        var entity = JsonSerializer.Deserialize<EntityFLauncher<EntityAuthenticationOtp>>(utf8Response);
        // 检查认证响应体是否为空
        if (entity is null)
        {
            throw ErrorCodes.LoginError.ThrowException(utf8Response);
        }
        // 同步请求信息，供实体获取账号ID
        entity.SyncAction(action);
        return entity;
    }

    /**
     * 更新账号信息
     * @param userId 账号ID
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @return 更新后的账号
     */
    public static EntityAuthenticationOtp AuthenticationUpdate(string userId, Action<EntityX19Action>? onAction = null)
    {
        return AuthenticationUpdateAsync(userId, onAction).GetAwaiter().GetResult();
    }

    /**
     * 更新账号信息
     * @param userId 账号ID
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @param retried 是否已因续期重试过
     * @return 更新后的账号
     */
    private static async Task<EntityAuthenticationOtp> AuthenticationUpdateAsync(string userId, Action<EntityX19Action>? onAction = null, bool retried = false)
    {
        // 构造认证数据
        var authenticationData = new EntityAuthenticationData
        {
            EntityId = userId
        };
        // 发送加密认证请求
        var json = JsonSerializer.Serialize(authenticationData);
        var entity = await PostEncryptedAsync("/authentication/update", authenticationData, json, onAction);
        Log.Information("[Login] authentication/update code={Code}, message={Message}", entity.Code, entity.Message);
        // 账号凭证失效时先用 sAuth 续期，续期成功后使用新凭证重新发送一次请求
        if (!retried && entity.IsOutLogin() && await GameAccountManager.TryRenewForRetryAsync(userId))
        {
            return await AuthenticationUpdateAsync(userId, onAction, true);
        }
        return entity.GetData();
    }

}

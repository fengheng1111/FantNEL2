using System;
using System.Text.Json;
using System.Threading.Tasks;
using Nirvana.Common.Configuration;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities.Logins.MgbSdks;
using Nirvana.Main.Models.Login;
using Serilog;

namespace Nirvana.Main.Clients;

/**
 * MGB SDK 客户端
 * 负责校验 sAuth 会话并生成登录所需的 sAuth 参数
 */
public static class MgbSdk
{

    /**
     * 校验 sAuth 会话
     * code=200 时通过；code=403 时等待用户完成账号安全验证后用同一份 sAuth 重试
     * @param cookie 登录凭证
     */
    public static async Task AuthSession(string cookie)
    {
        while (true)
        {
            var rawText = await X19Extensions.MgbSdk.PostSync("x19/sdk/uni_sauth", cookie);
            var session = JsonSerializer.Deserialize<EntityMgbSdkBase>(rawText);
            ErrorCodes.FormatError.IsNull(session, rawText);
            if (session.Code is 200)
            {
                return;
            }
            // 业务码 403 为账号安全验证，等待用户完成验证后复用同一份 sAuth 重新检查
            if (session.Code is 403)
            {
                var securityCheck = new EntityMgbSdkSecurityCheck
                {
                    Code = session.Code,
                    Status = session.Status,
                    Message = string.IsNullOrWhiteSpace(session.Message)
                        ? "网易 SDK 要求完成账号安全验证，请按平台指引完成后重新检查"
                        : session.Message
                };
                Log.Information("[MgbSdk] 触发账号安全验证，等待用户完成验证");
                if (await SecurityVerifyService.VerifyMgbSdkAsync(securityCheck))
                {
                    Log.Information("[MgbSdk] 安全验证完成，使用同一份 sAuth 重新检查");
                    continue;
                }
            }
            var message = session.Status;
            if (session.Message is not null && session.Message.Length > 4)
            {
                message = session.Message;
            }
            var errorCode = new ErrorCode(session.Code, message);
            throw errorCode.ThrowException(rawText);
        }
    }

    /**
     * 生成sAuth参数
     * @param sdkUid SDK UID
     * @param sessionId 会话 ID
     * @param channel 渠道，同时用作登录渠道与应用渠道
     * @param platform 平台，同时用作平台与来源平台
     * @param setup 可选回调，用于补充或覆盖 sAuth 字段（如设备ID）
     * @return sAuth 参数
     */
    public static string GenerateSAuth(string sdkUid, string sessionId, string channel, string platform, Action<EntityMgbSdkSAuthJson>? setup = null)
    {
        var deviceIp = X19.GetDeviceIp();
        var sAuth = new EntityMgbSdkSAuthJson(deviceIp)
        {
            AppChannel = channel,
            LoginChannel = channel,
            SdkUid = sdkUid,
            SessionId = sessionId,
            Platform = platform,
            SourcePlatform = platform
        };
        setup?.Invoke(sAuth);
        return JsonSerializer.Serialize(sAuth);
    }

}

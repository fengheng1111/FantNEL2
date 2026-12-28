using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Main.Managers;

namespace Nirvana.Main.Entities;

/**
 * 启动器接口通用响应
 */
public class EntityFLauncherResponse : EntityX19Action
{
    /**
     * 业务状态码
     */
    [JsonPropertyName("code")]
    public int Code { get; set; }

    /**
     * 业务提示信息
     */
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /**
     * 上游附加错误详情，可能包含业务拒绝原因
     */
    [JsonPropertyName("details")]
    public string Details { get; set; } = string.Empty;

    /**
     * 退出登录错误码
     */
    private static readonly Dictionary<int, string> OutLoginCodes = new()
    {
        {10, "账号状态已过期"},
        {22, "您的帐号在另一处登录"}
    };

    /**
     * 安全处理响应：检测到退出登录错误码时异步续期或退出账号
     */
    public void SafeEntity()
    {
        // 是否未命中退出登录错误码
        var isMatch = OutLoginCodesIsMatch();
        if (isMatch)
        {
            // 不匹配，是正常响应
            return;
        }
        // 获取退出登录账号ID
        var userId = GetUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }
        // 获取错误消息
        var message = GetMessage();
        // 退出登录账号。异步执行，避免当前异步续体等待账号锁，
        // 而调用方正持有账号锁同步等待该续体完成，造成跨线程死锁
        _ = Task.Run(async () =>
        {
            // 账号状态过期或在另一处登录（token 已失效）时先使用 sAuth 尝试续期，续期失败再退出登录
            var result = await GameAccountManager.RenewAccountAsync(userId);
            if (result is RenewAccountResult.Success or RenewAccountResult.Ignored)
            {
                return;
            }
            GameAccountManager.OutLoginAccount(userId, message, Code);
        });
    }

    /**
     * 是否为退出登录错误码
     * @return 是否为退出登录错误码
     */
    public bool IsOutLogin()
    {
        return !OutLoginCodesIsMatch();
    }

    /**
     * 获取错误消息
     * @return 错误消息
     */
    protected string GetMessage()
    {
        var message = Message;
        // ReSharper disable once InvertIf
        if (string.IsNullOrWhiteSpace(message))
        {
            // 查找退出登录消息
            foreach (var code in OutLoginCodes.Where(code => Code == code.Key))
            {
                // 没有消息，使用默认消息
                message = code.Value;
                break;
            }
        }
        return string.IsNullOrWhiteSpace(Details) ? message : $"{message}（{Details}）";
    }

    /**
     * 退出登录错误码是否均不匹配
     * @return 是否未命中退出登录错误码
     */
    private bool OutLoginCodesIsMatch()
    {
        // 遍历退出登录错误码，判断当前错误码是否均不匹配
        return OutLoginCodes.All(a => Code != a.Key);
    }

}

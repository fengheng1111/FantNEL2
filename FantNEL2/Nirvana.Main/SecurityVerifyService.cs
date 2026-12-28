using System;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Main.Models.Login;
using Serilog;

namespace Nirvana.Main;

/**
 * 安全验证会话管理
 * 浏览器模式下登录请求保持挂起，由前端轮询获取当前待处理的验证信息并通过接口确认或取消
 */
public static class SecurityVerifyService
{
    /**
     * 验证等待超时时间
     */
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    /**
     * 并发锁
     */
    private static readonly Lock Gate = new();

    /**
     * 当前挂起的验证
     */
    private static Pending? _pending;

    /**
     * 挂起中的验证状态
     */
    private sealed record Pending(
        string Id,
        string Kind,
        string Message,
        string? Url,
        TaskCompletionSource<bool> Tcs);

    /**
     * 当前待处理验证的信息（返回给前端）
     */
    public sealed class SecurityVerifyInfo
    {
        /**
         * 验证唯一标识
         */
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;

        /**
         * 验证类型：mgb 为网易 SDK 手机短信验证，risk 为网页验证
         */
        [JsonPropertyName("kind")]
        public string Kind { get; init; } = string.Empty;

        /**
         * 展示给用户的指引内容（可能包含 <ntsdk> 短信链接）
         */
        [JsonPropertyName("message")]
        public string Message { get; init; } = string.Empty;

        /**
         * 网页验证地址，仅 risk 类型存在
         */
        [JsonPropertyName("url")]
        public string? Url { get; init; }
    }

    /**
     * 等待用户完成网易 SDK 账号安全验证
     * @param check 安全验证信息
     * @return 用户是否已完成验证
     */
    public static Task<bool> VerifyMgbSdkAsync(EntityMgbSdkSecurityCheck check)
    {
        Log.Information("[安全验证] 等待用户完成网易账号安全验证，code={Code}", check.Code);
        return WaitAsync("mgb", check.Message, null);
    }

    /**
     * 等待用户完成网页安全验证（易盾 / 网易登录验证页）
     * @param url 验证页地址，由前端打开系统浏览器
     * @return 用户是否已完成验证
     */
    public static Task<bool> VerifyRiskAsync(string url)
    {
        Log.Information("[安全验证] 等待用户完成网页安全验证");
        return WaitAsync("risk", "请在打开的验证页面完成安全验证，完成后点击“我已完成，重新检查”。", url);
    }

    /**
     * 创建挂起的验证并等待用户确认或取消
     * 重复触发或超时未完成时返回 false
     * @param kind 验证类型
     * @param message 指引内容
     * @param url 验证页地址
     * @return 用户是否已完成验证
     */
    private static async Task<bool> WaitAsync(string kind, string message, string? url)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new Pending(Guid.NewGuid().ToString("N"), kind, message, url, tcs);
        lock (Gate)
        {
            // 重复触发时先结束上一次等待，避免旧请求一直挂起
            _pending?.Tcs.TrySetResult(false);
            _pending = pending;
        }
        using var timeout = new CancellationTokenSource(Timeout);
        await using var registration = timeout.Token.Register(() => tcs.TrySetResult(false));
        try
        {
            return await tcs.Task;
        }
        finally
        {
            lock (Gate)
            {
                // 仅在当前验证仍是本次请求时清理，避免并发触发时误清后一次验证
                if (ReferenceEquals(_pending, pending))
                {
                    _pending = null;
                }
            }
        }
    }

    /**
     * 获取当前待处理的验证信息
     * @return 当前验证信息，无挂起验证时返回 null
     */
    public static SecurityVerifyInfo? GetCurrent()
    {
        lock (Gate)
        {
            return _pending is null
                ? null
                : new SecurityVerifyInfo
                {
                    Id = _pending.Id,
                    Kind = _pending.Kind,
                    Message = _pending.Message,
                    Url = _pending.Url
                };
        }
    }

    /**
     * 确认或取消指定验证
     * @param id 验证唯一标识
     * @param completed 是否已完成验证
     * @return 是否成功命中当前挂起的验证
     */
    public static bool Resolve(string id, bool completed)
    {
        lock (Gate)
        {
            if (_pending is null || _pending.Id != id)
            {
                return false;
            }
            return _pending.Tcs.TrySetResult(completed);
        }
    }
}

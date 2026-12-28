using System;
using System.Text.Json;
using System.Threading.Tasks;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Main.Entities.Yggdrasil;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Yggdrasil;
using Serilog;

namespace Nirvana.Main.Connection;

/**
 * 游戏连接验证
 * 将游戏验证档案提交给 FantNEL2 验证服务，完成服务器登录验证
 */
public static class NetEaseConnection
{

    /**
     * 异步验证游戏验证请求，捕获并记录异常，不会向外抛出
     * @param serverId 服务器验证 ID
     * @param gameAuth 游戏验证信息
     * @param onSuccess 验证结果回调，参数为是否验证成功
     * @return 异步任务
     */
    public static async Task AuthenticateSafeAsync(string serverId, EntityGameAuth gameAuth, Action<bool>? onSuccess = null)
    {
        try
        {
            await AuthenticateAsync(serverId, gameAuth, onSuccess);
        }
        catch (Exception e)
        {
            Log.Error(e, "[Authentication] Failed");
        }
    }

    /**
     * 异步验证游戏验证请求，并将验证结果回调给调用方
     * @param serverId 服务器验证 ID
     * @param gameAuth 游戏验证信息
     * @param onSuccess 验证结果回调，参数为是否验证成功
     * @return 异步任务
     */
    public static async Task AuthenticateAsync(string serverId, EntityGameAuth gameAuth, Action<bool>? onSuccess = null)
    {
        await AuthenticateAsync(serverId, gameAuth, success =>
        {
            onSuccess?.Invoke(success);
            return true;
        });
    }

    /**
     * 异步验证游戏验证请求，并通过回调传递验证结果
     * @param serverId 服务器验证 ID
     * @param gameAuth 游戏验证信息
     * @param onSuccess 接收验证结果并返回自定义值的回调，返回值不会被使用
     * @return 异步任务
     */
    private static async Task AuthenticateAsync<T>(string serverId, EntityGameAuth gameAuth, Func<bool, T> onSuccess)
    {
        var gameProfile = new GameProfile(gameAuth);
        var success = await AuthenticatorAsync(gameProfile, serverId);
        onSuccess.Invoke(success);
    }

    /**
     * 请求 FantNEL2 验证接口验证游戏档案
     * 接口业务码为 1 视为验证成功；失败时检查账号登录状态并记录日志，请求异常时直接视为失败
     * @param gameProfile 游戏验证档案
     * @param serverId 服务器验证 ID
     * @return 是否验证成功
     */
    private static async Task<bool> AuthenticatorAsync(GameProfile gameProfile, string serverId)
    {
        Log.Warning("[Authentication] Authenticating Server: {ServerId}", serverId);
        // 序列化游戏档案（当前未使用序列化结果）
        // ReSharper disable once UnusedVariable
        var gameProfileStr = JsonSerializer.Serialize(gameProfile);
        try
        {
            var data = await X19Extensions.Nirvana.PostSync<BaseResponseA>($"/api/v1/fulcrum/authenticated/{serverId}", gameProfile);
            if (data.Code is 1)
            {
                Log.Information("[Authentication] Success!");
                return true;
            }
            // 检查账号登录状态（未登录时会抛出异常，由下方 catch 捕获并返回失败）
            GameAccountManager.CheckAccountStatus(gameProfile.Account);
            Log.Error("[Authentication]: {@GameProfile}", gameProfile);
            Log.Error("[Authentication] Failed: {Message}", data.Message);
            return false;
        }
        catch (Exception e)
        {
            Log.Error(e, "[Authentication]: {@GameProfile}", gameProfile);
            return false;
        }
    }
}

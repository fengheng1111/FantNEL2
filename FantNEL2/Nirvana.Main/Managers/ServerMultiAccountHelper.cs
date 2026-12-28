using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Models.Main;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 服务器多开公共逻辑
 * 网络服与租赁服的批量启动、多账号角色查询流程一致，仅数据来源不同，统一在此实现
 */
internal static class ServerMultiAccountHelper
{
    /**
     * 校验多开会员权益
     * 多开为会员功能，涅槃账号剩余天数不足时禁止启动
     */
    public static async Task EnsureMultiAccountAvailableAsync()
    {
        var days = await NirvanaManager.LoginDay();
        if (days <= 0)
        {
            throw ErrorCodes.NirvanaDaysInsufficientMulti.ThrowException(days);
        }
    }

    /**
     * 批量执行角色启动动作
     * 每个角色启动前切换到对应账号，单个角色失败不影响其余角色
     * @param items 待启动项列表
     * @param getAccountId 获取项归属账号 ID
     * @param getCharacterId 获取项角色 ID，用于失败日志
     * @param actionName 动作名称，用于失败日志
     * @param action 单个项的执行逻辑
     */
    public static async Task RunBatchAsync<TItem>(
        IEnumerable<TItem> items,
        Func<TItem, string> getAccountId,
        Func<TItem, string> getCharacterId,
        string actionName,
        Func<TItem, Task> action)
    {
        foreach (var item in items)
        {
            // 单个角色启动失败不影响其余角色
            try
            {
                // 切换优先账号，保证角色属于该账号
                if (!GameAccountManager.SetPriorityAccount(getAccountId(item)))
                {
                    throw ErrorCodes.LogInNot.ThrowException(getAccountId(item));
                }
                await action(item);
            }
            catch (Exception e)
            {
                Log.Error(e, "启动{ActionName}失败: {AccountId}, {CharacterId}", actionName, getAccountId(item), getCharacterId(item));
            }
        }
    }

    /**
     * 遍历所有已登录账号，按优先账号执行查询
     * 网关请求头按优先账号生成，查询每个账号前需切换优先账号，查询结束后恢复原优先账号
     * @param query 单账号查询逻辑
     * @param errorMessage 查询失败日志文案
     * @return 各账号的查询结果
     */
    public static async Task<TResult[]> QueryByLoginAccountsAsync<TResult>(
        Func<EntityAccount, Task<TResult>> query,
        string errorMessage)
    {
        // 记录当前优先账号，查询结束后恢复，避免影响其他页面
        var original = GameAccountManager.GetAccountBase();
        var result = new List<TResult>();
        try
        {
            // 已登录账号快照
            var accounts = GameAccountManager.GetLoginAccountList();
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var account in accounts)
            {
                try
                {
                    // 登录凭证失效的账号无法查询角色，跳过
                    if (!GameAccountManager.SetPriorityAccount(account.Id))
                    {
                        continue;
                    }
                    // 查询角色
                    result.Add(await query(account));
                }
                catch (Exception e)
                {
                    Log.Error(e, errorMessage + ": {AccountName}", account.Name);
                }
            }
        }
        finally
        {
            // 恢复原优先账号
            if (original is not null)
            {
                GameAccountManager.SetPriorityAccount(original.Id);
            }
        }
        return [.. result];
    }
}

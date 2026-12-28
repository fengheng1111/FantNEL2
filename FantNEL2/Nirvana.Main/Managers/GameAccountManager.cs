using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Models;
using Nirvana.Common.Models.Main;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients;
using Nirvana.Main.Clients.Server;
using Nirvana.Main.Entities;
using Nirvana.Main.Entities.Logins.Authentication;
using Nirvana.Main.Models;
using Nirvana.Main.Models.Main;
using Nirvana.Main.Models.Nirvana;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 账号续期结果
 */
public enum RenewAccountResult
{
    // 续期成功
    Success,
    // 续期失败或缺少 sAuth
    Failed,
    // 忽略本次续期：配置中找不到对应账号，或续期期间账号状态已变化
    Ignored
}

/**
 * 游戏账号管理器
 * 管理账号配置与已登录账号列表，处理登录、自动更新、凭证续期及优先账号切换
 */
public static class GameAccountManager
{
    /**
     * 全局账号锁，保护已登录账号列表、续期任务表与账号配置的读写
     */
    private static readonly Lock Lock = new();

    /**
     * 已登录账户列表，第一个元素为优先账号（请求头默认使用该账号）
     */
    private static readonly List<EntityAccount> GameAccountList = [];

    /**
     * 正在进行的账号续期任务，key 为用户ID；并发请求可等待同一续期任务完成
     */
    private static readonly Dictionary<string, Task<RenewAccountResult>> RenewingTasks = [];

    /**
     * 4399 网页端账号类型名称列表，登录时需走 4399 安全验证流程
     */
    private static readonly string[] Com4399Names = ["4399com", "com4399", "4399pe", "pe4399"];
    /**
     * 4399 WPF 端账号类型名称列表
     */
    private static readonly string[] Wpf4399Names = ["4399wpf", "wpf4399"];
    /**
     * 163 邮箱账号类型名称列表
     */
    private static readonly string[] Email163Names = ["163email", "email163"];
    /**
     * 163 手机号账号类型名称列表
     */
    private static readonly string[] Sms163Names = ["163sms", "sms163", "phone163", "163phone"];

    /**
     * 获取账户列表，包含未登录账号
     * @return 账户列表
     */
    public static List<EntityAccount> GetAccountList()
    {
        return ProcessAccountConfig(accounts => accounts);
    }

    /**
     * 静态构造函数：注册网关请求头回调与凭证失效后的续期重试处理
     */
    static GameAccountManager()
    {
        X19Extensions.Gateway.SetOnAction(action =>
        {
            // 官方每个请求都会带 X_TRACE_ID，购买等写接口依赖该链路追踪头
            // 官方格式为 32 位大小写字母 + 数字，不能使用 GUID 十六进制
            action.Headers.Add("X_TRACE_ID", RandomUtil.GetRandomString(32));
            try
            {
                var account = GetAccount();
                action.Headers.Add("user-id", account.GetUserId());
                action.Headers.Add("user-token", TokenUtil.Compute(action.Url.AbsolutePath, action.Content, account.GetToken()));
            }
            catch (Exception)
            {
                // ignored
            }
        });
        // 请求返回账号凭证失效时尝试续期，续期成功后由请求层重新发送原请求
        X19Extensions.Gateway.SetRetryHandler(RetryAfterRenewAsync);
    }

    /**
     * 自动登录账号，4399 账号会自动处理验证码
     * @param accountId 账号ID字符串
     */
    public static void AutoLogin(string accountId)
    {
        // 解析账号 ID
        var account = Guid.Parse(accountId);
        // 自动登录账号
        AutoLogin(account);
    }

    /**
     * 自动登录账号，4399 账号会自动获取验证码
     * @param accountId 账号ID
     */
    private static void AutoLogin(Guid accountId)
    {
        // 先获取账号类型快照，后续登录可能等待安全验证，不能持锁阻塞其他账号操作
        string? accountType = null;
        ProcessAccountConfig(accounts =>
        {
            ProcessAccountById(accountId, entity => accountType = entity.Type, accounts);
            return true;
        });
        if (accountType is null)
        {
            return;
        }
        // 构建登录账号请求
        var loginGameAccountVo = new LoginGameAccountVo
        {
            Id = accountId
        };
        // 检查是否需要验证码
        if (accountType.Contains("4399"))
        {
            CaptchaManager.RefreshCaptcha4399();
            loginGameAccountVo.SessionId = CaptchaManager.GetCaptcha4399Id();
            loginGameAccountVo.Captcha = CaptchaManager.GetCaptcha4399Content();
        }
        // 登录账号
        LoginGameAccount(loginGameAccountVo);
    }

    /**
     * 检查账号是否已登录
     * @param accountId 账号ID
     * @return 是否已登录
     */
    public static bool GetContainAccountListById(Guid accountId)
    {
        lock (Lock)
        {
            return GameAccountList.Any(account => accountId.Equals(account.Id));
        }
    }

    /**
     * 获取已登录账号列表
     * 返回快照副本，避免调用方枚举期间被登录、登出或切换优先账号修改而抛出枚举异常
     * @return 已登录账号数组副本
     */
    public static EntityAccount[] GetLoginAccountList()
    {
        lock (Lock)
        {
            return [.. GameAccountList];
        }
    }

    /**
     * 获取优先账号（已登录账号列表第一个）
     * @return 优先账号，未登录时抛出异常
     */
    public static EntityAccount GetAccount()
    {
        lock (Lock)
        {
            // 检查账号列表是否为空
            var accounts = ErrorCodes.LogInNot.IsList(GetLoginAccountList());
            var account = accounts.First();
            // 取已登录账号列表第一个作为优先账号
            return account;
        }
    }

    /**
     * 获取优先账号，未登录时返回 null
     * @return 优先账号或 null
     */
    public static EntityAccount? GetAccountBase()
    {
        lock (Lock)
        {
            // 检查账号列表是否为空
            var accounts = GetLoginAccountList();
            var account = accounts.FirstOrDefault();
            // 取已登录账号列表第一个，未登录时返回 null
            return account;
        }
    }

    /**
     * 退出登录账号
     * 清除账号配置中的凭证并移出已登录账号列表
     * @param userId 账号用户ID
     * @param message 退出原因说明
     * @param code 退出码
     */
    public static void OutLoginAccount(string userId, string? message = null, int? code = null)
    {
        lock (Lock)
        {
            // 先清除账号配置中的登录凭证。此时账号仍在 GameAccountList 中，
            // ProcessAccountConfig 内的 AutoDefaultLogin 会跳过该账号，避免重新自动登录并递归更新
            ProcessAccountConfig((config, accounts) =>
            {
                ProcessAccountByUserId(userId, account =>
                {
                    // 账号过期或退出登录时清空 sAuth，避免残留失效凭证
                    if (account is EntityAccountS accountS)
                    {
                        accountS.SAuth = null;
                    }
                    account.Token = null;
                }, accounts);
                SaveAccountConfig(config, accounts);
            });
            // 从已登录列表移除并记录退出日志
            ProcessAccountByUserId(userId, account =>
            {
                account.Token = null;
                Log.Warning("账号 {AccountName} 退出登录，消息({Code})：{Message}", account.Name, code, message);
                GameAccountList.Remove(account);
            }, GetLoginAccountList());
        }
    }

    /**
     * 账号续期
     * token 过期后使用账号已保存的 sAuth 重新登录，刷新已登录账号与配置中的登录凭证
     * 同一 userId 已有续期任务时复用同一个任务；sAuth 登录在账号锁外执行，避免阻塞其他账号操作
     * @param userId 账号用户ID
     * @return 续期结果；未找到可续期账号时返回 Ignored，缺少 sAuth 时返回 Failed
     */
    public static Task<RenewAccountResult> RenewAccountAsync(string userId)
    {
        EntityAccountS snapshot;
        string sAuth;
        string? snapshotToken;
        lock (Lock)
        {
            // 同一 userId 正在续期时复用进行中的任务，避免并发重复续期
            if (RenewingTasks.TryGetValue(userId, out var running))
            {
                return running;
            }
            // 同 userId 可能在多个账号中相同，只处理账号配置中能找到 Id 的第一个可续期已登录账号
            EntityAccountS? target = null;
            var matched = false;
            ProcessAccountConfig(accounts =>
            {
                // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
                foreach (var item in GameAccountList)
                {
                    if (!userId.Equals(item.UserId) || accounts.All(account => !item.Id.Equals(account.Id)))
                    {
                        continue;
                    }
                    matched = true;
                    // ReSharper disable once InvertIf
                    if (item is EntityAccountS accountS && !string.IsNullOrWhiteSpace(accountS.SAuth))
                    {
                        target = accountS;
                        break;
                    }
                }
                return true;
            });
            if (target is null || string.IsNullOrWhiteSpace(target.SAuth))
            {
                // 配置中找不到账号时视为过期响应滞后，忽略；已登录账号存在但无法取得 sAuth（非 Cookie 账号或缺少 sAuth）时返回失败，由调用方正常退出登录
                if (matched)
                {
                    Log.Warning("[Account] 账号 {UserId} 缺少 sAuth，无法续期", userId);
                    return Task.FromResult(RenewAccountResult.Failed);
                }
                Log.Warning("[Account] 账号 {UserId} 未找到可续期账号，跳过续期", userId);
                return Task.FromResult(RenewAccountResult.Ignored);
            }
            snapshot = target;
            // 锁内复制 sAuth 与当前 token，sAuth 登录可能触发安全验证并等待用户操作，登录请求在锁外执行
            sAuth = target.SAuth;
            snapshotToken = target.Token;
            var task = Task.Run(() => RenewAccountCore(userId, snapshot, sAuth, snapshotToken));
            RenewingTasks.Add(userId, task);
            return task;
        }
    }

    /**
     * 账号续期核心逻辑，在后台线程执行
     * 续期期间账号已退出登录或凭证已被更新时忽略本次续期
     * @param userId 账号用户ID
     * @param snapshot 续期目标账号
     * @param sAuth 账号 sAuth
     * @param snapshotToken 续期前账号 token
     * @return 续期结果
     */
    private static RenewAccountResult RenewAccountCore(string userId, EntityAccountS snapshot, string sAuth, string? snapshotToken)
    {
        try
        {
            // 使用 sAuth 重新登录
            var entityAuthenticationOtp = FLauncher.LoginWithCookie(sAuth);
            lock (Lock)
            {
                // 续期期间账号可能已退出登录或凭证已被其他流程更新，忽略本次续期，避免写回过期结果或复活已退出账号
                if (!GameAccountList.Contains(snapshot) || !string.Equals(snapshot.Token, snapshotToken, StringComparison.Ordinal))
                {
                    Log.Information("[Account] 账号 {AccountName} 续期期间状态已变化，忽略本次续期", snapshot.Name);
                    return RenewAccountResult.Ignored;
                }
                // 更新已登录账号信息
                snapshot.UserId = entityAuthenticationOtp.EntityId;
                snapshot.Token = entityAuthenticationOtp.Token;
                // 只更新账号配置中能找到 Id 的第一个账号，查不到则忽略
                ProcessAccountConfig((config, accounts) =>
                {
                    var entity = accounts.FirstOrDefault(item => snapshot.Id.Equals(item.Id));
                    if (entity is null)
                    {
                        return;
                    }
                    entity.UserId = snapshot.UserId;
                    entity.Token = snapshot.Token;
                    SaveAccountConfig(config, accounts);
                });
                Log.Information("[Account] 账号 {AccountName} 续期成功", snapshot.Name);
                return RenewAccountResult.Success;
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "[Account] 账号 {UserId} 续期失败", userId);
            return RenewAccountResult.Failed;
        }
        finally
        {
            lock (Lock)
            {
                RenewingTasks.Remove(userId);
            }
        }
    }

    /**
     * 请求返回账号凭证失效时尝试续期，供请求层在续期成功后重新发送原请求
     * 当前线程持有账号锁或无法立即获取账号锁时放弃续期，避免与续期流程互相等待
     * @param userId 发起请求的账号用户ID
     * @return 是否续期成功并可重新发送请求
     */
    public static async Task<bool> TryRenewForRetryAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId) || !CanRenewImmediately())
        {
            return false;
        }
        return await RenewAccountAsync(userId) is RenewAccountResult.Success;
    }

    /**
     * 网关请求返回账号凭证失效时尝试续期，续期成功后由请求层重新发送原请求
     * 通过请求头 user-id 找到对应账号后调用续期逻辑
     * @param action 已同步请求信息的响应
     * @return 是否重新发送请求
     */
    private static Task<bool> RetryAfterRenewAsync(EntityX19Action action)
    {
        if (action is not EntityFLauncherResponse response || !response.IsOutLogin())
        {
            return Task.FromResult(false);
        }
        return TryRenewForRetryAsync(action.Headers.GetValueOrDefault("user-id") ?? string.Empty);
    }

    /**
     * 当前调用线程是否可以在不与其他流程死锁的情况下等待续期完成
     * 调用链若持有账号锁同步等待本次请求完成，再等待续期会与续期所需的账号锁互相等待
     * @return 是否可以立即续期
     */
    private static bool CanRenewImmediately()
    {
        if (Lock.IsHeldByCurrentThread)
        {
            return false;
        }
        if (!Lock.TryEnter())
        {
            return false;
        }
        Lock.Exit();
        return true;
    }

    /**
     * 按用户 ID 处理所有匹配的账号
     * 同一 userId 可能对应多个账号，全部依次处理
     * @param userId 账号用户ID
     * @param action 处理操作
     * @param accounts 账号列表
     */
    private static void ProcessAccountByUserId(string userId, Action<EntityAccount> action, params EntityAccount[] accounts)
    {
        lock (Lock)
        {
            foreach (var account in accounts.Where(account => userId.Equals(account.UserId)).ToArray())
            {
                action.Invoke(account);
            }
        }
    }

    /**
     * 按用户 ID 处理所有匹配的账号
     * 同一 userId 可能对应多个账号，全部依次处理
     * @param userId 账号用户ID
     * @param action 处理操作
     * @param accounts 账号列表
     */
    private static void ProcessAccountByUserId(string userId, Action<EntityAccount> action, List<EntityAccount> accounts)
    {
        lock (Lock)
        {
            foreach (var account in accounts.Where(account => userId.Equals(account.UserId)).ToArray())
            {
                action.Invoke(account);
            }
        }
    }

    /**
     * 根据账号 ID 处理指定账号
     * @param id 账号 ID
     * @param action 处理操作
     * @param accounts 账号列表
     */
    private static void ProcessAccountById(Guid id, Action<EntityAccount> action, List<EntityAccount> accounts)
    {
        lock (Lock)
        {
            // 复制快照，避免回调中移除元素导致枚举异常
            foreach (var account in accounts.Where(account => id.Equals(account.Id)).ToArray())
            {
                action.Invoke(account);
            }
        }
    }

    /**
     * 默认登录账户
     * 遍历账号，已有登录凭证且不在已登录列表的账号加入已登录列表，并启动后台自动更新
     */
    private static void AutoDefaultLogin(params List<EntityAccount> entity)
    {
        // 遍历账号，检查登录凭证
        lock (Lock)
        {
            // 检查账号是否可用，可用则添加到已登录账户列表
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var item in entity)
            {
                // 检查账号是否有登录凭证
                if (item.IsNotLogin())
                {
                    continue;
                }
                // 已登录账户列表，包含该账号时跳过
                if (IsLoginAccount(item))
                {
                    continue;
                }
                AddLoginAccount(item);
                // 自动更新账号信息，网络请求放到账号锁外执行，避免阻塞其他账号操作及续期流程
                _ = Task.Run(() => AutoUpdateAccount(item));
            }
        }
    }

    /**
     * 检查账号的用户 ID 是否已在已登录账户列表中
     * @param account 账号
     * @return 是否已登录
     */
    private static bool IsLoginAccount(EntityAccount account)
    {
        lock (Lock)
        {
            return GameAccountList.Any(item => account.GetUserId().Equals(item.UserId));
        }
    }

    /**
     * 保存账户配置，按账号类型拆分写入 accounts 与 sAuths
     */
    private static void SaveAccountConfig(AppConfig config, List<EntityAccount> saveAccounts)
    {
        lock (Lock)
        {
            var accounts = new List<EntityAccountA>();
            var sAuths = new List<EntityAccountS>();

            foreach (var item in saveAccounts)
            {
                // 根据账号类型复原处理账号
                ProcessAccount(item, accounts.Add, sAuths.Add);
            }

            config.SetValue("accounts", accounts);
            config.SetValue("sAuths", sAuths);
        }
    }

    /**
     * 添加游戏账号
     * @param account 账号视图
     */
    public static void AddGameAccount(GameAccountVo account)
    {
        ProcessAccount(account, AddGameAccount, AddGameAccount);
    }

    /**
     * 根据账号视图的 Mode 创建对应账号实体并分发处理
     * Mode 为 accounts 时创建普通账号，为 cookie 时创建 Cookie 账号，其他值抛出异常
     * @param gameAccountVo 账号视图
     * @param actionA 处理账号 A 的委托
     * @param actionSAuth 处理账号 S 的委托
     */
    private static void ProcessAccount(GameAccountVo gameAccountVo, Action<EntityAccountA> actionA, Action<EntityAccountS> actionSAuth)
    {
        lock (Lock)
        {
            switch (gameAccountVo.Mode)
            {
                case "accounts":
                    {
                        var entity = new EntityAccountA
                        {
                            Id = gameAccountVo.Id,
                            Name = gameAccountVo.Name,
                            Type = gameAccountVo.Type,
                            Account = gameAccountVo.Account,
                            Password = gameAccountVo.Password
                        };
                        actionA.Invoke(entity);
                        return;
                    }
                case "cookie":
                    {
                        var entity = new EntityAccountS
                        {
                            Id = gameAccountVo.Id,
                            Name = gameAccountVo.Name,
                            Type = gameAccountVo.Type,
                            SAuth = gameAccountVo.SAuth
                        };
                        actionSAuth.Invoke(entity);
                        return;
                    }
                default:
                    {
                        throw ErrorCodes.InvalidAccountMode.ThrowException(gameAccountVo.Id);
                    }
            }
        }
    }

    /**
     * 添加游戏账号到配置并保存
     */
    private static void AddGameAccount(EntityAccount account)
    {
        // 获取所有账号
        ProcessAccountConfig((config, accounts) =>
        {
            // 添加账号
            accounts.Add(account);
            // 保存配置
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 按账号实际类型（A 或 S）分发处理
     * @param account 账号
     * @param actionA 处理账号 A 的委托，可为 null
     * @param actionSAuth 处理账号 S 的委托，可为 null
     */
    private static void ProcessAccount(EntityAccount account, Action<EntityAccountA>? actionA, Action<EntityAccountS>? actionSAuth = null)
    {
        ProcessAccount(account, a =>
        {
            actionA?.Invoke(a);
            return true;
        }, s =>
        {
            actionSAuth?.Invoke(s);
            return true;
        });
    }

    /**
     * 按账号实际类型（A 或 S）分发处理并返回结果
     * @param account 账号
     * @param actionA 处理账号 A 的委托
     * @param actionSAuth 处理账号 S 的委托
     * @return 对应委托的返回值
     */
    private static T ProcessAccount<T>(EntityAccount account, Func<EntityAccountA, T> actionA, Func<EntityAccountS, T> actionSAuth)
    {
        return account switch
        {
            EntityAccountA entity => actionA.Invoke(entity),
            EntityAccountS entity => actionSAuth.Invoke(entity),
            _ => throw ErrorCodes.InvalidAccountMode.ThrowException(account.Id)
        };
    }

    /**
     * 更新游戏账号
     * @param account 账号视图
     */
    public static void UpdateGameAccount(GameAccountVo account)
    {
        ProcessAccount(account, UpdateGameAccount, UpdateGameAccount);
    }

    /**
     * 更新游戏账号，保留原有隐藏显示设置与已保存的 sAuth，并保持列表顺序不变
     */
    private static void UpdateGameAccount(EntityAccount account)
    {
        // 获取所有账号
        ProcessAccountConfig((config, accounts) =>
        {
            // 获取目标账号
            ProcessAccountById(account.Id, entity =>
            {
                // 保留隐藏显示设置，避免编辑账号时被重置
                account.HideUserId = entity.HideUserId;
                account.HideAccount = entity.HideAccount;
                // 未重新提供 sAuth 时保留已保存的 sAuth，避免影响账号续期
                if (account is EntityAccountS accountS && entity is EntityAccountS entityS && string.IsNullOrWhiteSpace(accountS.SAuth))
                {
                    accountS.SAuth = entityS.SAuth;
                }
                // 更新账号，保持列表排序不变
                accounts[accounts.IndexOf(entity)] = account;
            }, accounts);
            // 保存配置
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 设置账号字段的隐藏状态
     * @param id 账号ID
     * @param hideUserId 是否隐藏用户ID
     * @param hideAccount 是否隐藏账号
     */
    public static void SetAccountHideFlags(Guid id, bool hideUserId, bool hideAccount)
    {
        // 更新账号配置
        ProcessAccountConfig((config, accounts) =>
        {
            ProcessAccountById(id, entity =>
            {
                entity.HideUserId = hideUserId;
                entity.HideAccount = hideAccount;
            }, accounts);
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 删除游戏账号
     * @param id 账号ID
     */
    public static void DeleteGameAccount(Guid id)
    {

        // 获取所有账号
        ProcessAccountConfig((config, accounts) =>
        {
            // 获取目标账号
            ProcessAccountById(id, entity =>
            {
                // 删除账号
                accounts.Remove(entity);
            }, accounts);
            // 保存配置
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 处理账户配置：读取 account.json 并在账号锁内执行处理逻辑
     * 读取时按 auto_login_game / auto_login_game_cookie 配置自动将可用账号加入已登录列表
     * @param action 处理账户配置的委托
     * @return 委托返回值
     */
    private static T ProcessAccountConfig<T>(Func<AppConfig, List<EntityAccount>, T> action)
    {
        lock (Lock)
        {
            // 获取所有账号
            var config = CreateAppConfig();

            // 获取账号A
            var accounts = config.GetValue<List<EntityAccountA>>("accounts");
            // 统一账号类型
            var accountList = accounts.Cast<EntityAccount>().ToList();

            // 如果自动登录游戏且不自动登录 Cookie
            if (AppConfig.Config.EqualsTo("auto_login_game", true) && AppConfig.Config.EqualsTo("auto_login_game_cookie", false))
            {
                // 默认登录账户
                AutoDefaultLogin(accountList);
            }

            // 获取账号S
            var sAuths = config.GetValue<List<EntityAccountS>>("sAuths");
            // 统一账号类型合并
            accountList.AddRange(sAuths);

            // 如果自动登录游戏且自动登录 Cookie
            if (AppConfig.Config.EqualsTo("auto_login_game", true) && AppConfig.Config.EqualsTo("auto_login_game_cookie", true))
            {
                // 默认登录账户
                AutoDefaultLogin(accountList);
            }

            return action(config, accountList);
        }
    }

    /**
     * 创建账号配置对象（account.json），默认包含空的 accounts 与 sAuths 列表
     * @return 账号配置对象
     */
    private static AppConfig CreateAppConfig()
    {
        lock (Lock)
        {
            var config = AppConfig.Create("account.json", new ConfigValue<List<EntityAccountA>>("accounts")
            {
                Default = []
            }, new ConfigValue<List<EntityAccountS>>("sAuths")
            {
                Default = []
            });
            return config;
        }
    }

    /**
     * 处理账户配置，仅向委托提供合并后的账号列表（A 与 S 账号）
     * @param action 处理账号列表的委托
     * @return 委托返回值
     */
    private static T ProcessAccountConfig<T>(Func<List<EntityAccount>, T> action)
    {
        var config = ProcessAccountConfig((_, accounts) => accounts);
        return action(config);
    }

    /**
     * 处理账户配置，不关心委托返回值
     * @param action 处理账户配置的委托
     */
    private static void ProcessAccountConfig(Action<AppConfig, List<EntityAccount>> action)
    {
        ProcessAccountConfig((config, accounts) =>
        {
            action(config, accounts);
            return true;
        });
    }

    /**
     * 处理账户配置，仅向委托提供合并后的账号列表（A 与 S 账号）
     * @param action 处理账号列表的委托
     */
    private static void ProcessAccountConfig(Action<List<EntityAccount>> action)
    {
        ProcessAccountConfig(accounts =>
        {
            action(accounts);
            return true;
        });
    }

    /**
     * 登录游戏账号
     * 账号密码（A）类型账号交给对应平台在账号锁外登录（当前支持 4399 与网易），Cookie（S）类型账号直接使用 sAuth 登录
     * @param loginGameAccountVo 登录参数
     */
    public static void LoginGameAccount(LoginGameAccountVo loginGameAccountVo)
    {
        // 获取所有账号
        var netEaseAccount = ProcessAccountConfig(accounts =>
        {
            EntityAccountA? accountA = null;
            // 获取目标账号
            ProcessAccountById(loginGameAccountVo.Id, entity =>
            {
                // 类型判断
                ProcessAccount(entity, a =>
                {
                    accountA = a;
                });
            }, accounts);
            return accountA;
        });
        if (netEaseAccount is not null)
        {
            // 网易账号登录可能触发安全验证并等待用户操作，先获取账号快照在锁外执行，避免阻塞其他账号操作
            if (Email163Names.Contains(netEaseAccount.Type) || Sms163Names.Contains(netEaseAccount.Type))
            {
                LoginNetEaseAccount(loginGameAccountVo, netEaseAccount);
            }
            // 4399 登录可能触发账号安全验证并等待用户操作，同样在锁外执行，避免阻塞其他账号操作
            if (Com4399Names.Contains(netEaseAccount.Type))
            {
                LoginCom4399Account(loginGameAccountVo, netEaseAccount);
            }
            return;
        }
        // 获取所有账号
        ProcessAccountConfig((config, accounts) =>
        {
            // 获取目标账号
            ProcessAccountById(loginGameAccountVo.Id, entity =>
            {
                // 登录账号
                var sAuth = ProcessAccount(entity, _ => throw ErrorCodes.InvalidAccountMode.ThrowException(entity.Id), s => ErrorCodes.AccountError.IsNullOrWhiteSpace(s.SAuth));
                // 登录成功
                var entityAuthenticationOtp = FLauncher.LoginWithCookie(sAuth);
                ApplyLoginResult(entity, sAuth, entityAuthenticationOtp);
            }, accounts);
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 登录 4399 账号
     * 安全验证需要等待用户在指引页操作，不能在持有账号锁时阻塞
     * @param loginGameAccountVo 登录参数
     * @param account 账号
     */
    private static void LoginCom4399Account(LoginGameAccountVo loginGameAccountVo, EntityAccountA account)
    {
        // 登录账号
        var sAuth = Com4399.LoginWithPassword(account.GetAccount(), account.GetPassword(), loginGameAccountVo.GetSessionId(), loginGameAccountVo.GetCaptcha());
        // 登录成功
        var entityAuthenticationOtp = FLauncher.LoginWithCookie(sAuth);
        ProcessAccountConfig((config, accounts) =>
        {
            ProcessAccountById(loginGameAccountVo.Id, entity => ApplyLoginResult(entity, sAuth, entityAuthenticationOtp), accounts);
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 登录网易账号（163 邮箱 / 163 手机号）
     * 安全验证需要等待用户在验证页操作，不能在持有账号锁时阻塞
     * @param loginGameAccountVo 登录参数
     * @param account 账号
     */
    private static void LoginNetEaseAccount(LoginGameAccountVo loginGameAccountVo, EntityAccountA account)
    {
        // 登录账号
        var sAuth = Email163Names.Contains(account.Type)
            ? FNetEase.LoginEmail(account.GetAccount(), account.GetPassword())
            : FNetEase.VerifySmsCode(account.GetAccount(), loginGameAccountVo.GetSmsCode());
        // 登录成功
        var entityAuthenticationOtp = FLauncher.LoginWithCookie(sAuth);
        ProcessAccountConfig((config, accounts) =>
        {
            ProcessAccountById(loginGameAccountVo.Id, entity => ApplyLoginResult(entity, sAuth, entityAuthenticationOtp), accounts);
            SaveAccountConfig(config, accounts);
        });
    }

    /**
     * 写入登录成功后的账号凭证并启动自动更新
     * @param entity 账号
     * @param sAuth 登录凭证
     * @param entityAuthenticationOtp 登录成功后的用户信息
     */
    private static void ApplyLoginResult(EntityAccount entity, string sAuth, EntityAuthenticationOtp entityAuthenticationOtp)
    {
        entity.UserId = entityAuthenticationOtp.EntityId;
        entity.Token = entityAuthenticationOtp.Token;
        // 保存 sAuth，token 过期后可用于账号续期
        if (entity is EntityAccountS entityS)
        {
            entityS.SAuth = sAuth;
        }
        AddLoginAccount(entity);
        // 启动账号自动更新任务
        StartAutoUpdate(entity);
    }

    /**
     * 向指定账号绑定的手机号发送短信验证码（仅账号密码类型账号有效）
     * @param accountId 账号ID
     */
    public static void SendSmsCode(Guid accountId)
    {
        ProcessAccountConfig(accounts =>
        {
            ProcessAccountById(accountId, entity =>
            {
                if (entity is EntityAccountA account)
                {
                    FNetEase.SendSmsCode(account.GetAccount());
                }
            }, accounts);
        });
    }

    /**
     * 从 Nac4399 账号池分配随机账号并保存为本地账号
     * 流程：分配账号 -> 保存账号；不会自动执行登录
     * @param validateVo 极验验证结果
     * @return 新保存的账号
     */
    public static async Task<EntityAccount> RandomLoginNac4399(Nac4399ValidateVo validateVo)
    {
        // 从账号池分配随机账号
        var allocated = await NirvanaManager.AllocateNac4399(validateVo);
        // 创建账号
        var entity = new EntityAccountA
        {
            Id = Guid.NewGuid(),
            Name = $"Nac4399-{allocated.Account}",
            Type = "com4399",
            Account = allocated.Account,
            Password = allocated.Password
        };
        // 保存账号
        AddGameAccount(entity);
        return entity;
    }

    /**
     * 设置优先账号
     * @param id 账号ID字符串
     * @return 账号已登录并成功置顶时返回 true
     */
    public static bool SetPriorityAccount(string id)
    {
        var accountId = Guid.Parse(id);
        return SetPriorityAccount(accountId);
    }

    /**
     * 设置优先账号，将该账号移动到已登录账号列表首位
     * @param id 账号ID
     * @return 账号已登录并成功置顶时返回 true，未登录时返回 false
     */
    public static bool SetPriorityAccount(Guid id)
    {
        // 是否操作成功
        var flag = false;
        // 获取目标账号
        ProcessAccountById(id, entity =>
        {
            // ReSharper disable once InvertIf
            if (entity.IsLogin())
            {
                flag = true;
                GameAccountList.Remove(entity);
                GameAccountList.Insert(0, entity);
            }
        }, GameAccountList);
        return flag;
    }

    /**
     * 添加已登录账号
     * 同一 userId 只保留最新登录的账号并置为优先账号，同时后台预取租赁服可用状态
     */
    private static void AddLoginAccount(EntityAccount account)
    {
        lock (Lock)
        {
            // 同 userId 只保留最新登录的账号，避免 GameAccountList 出现重复账号
            GameAccountList.RemoveAll(item => account.UserId is not null && account.UserId.Equals(item.UserId));
            GameAccountList.Insert(0, account);
        }
        // 后台预取租赁服可用状态
        _ = Task.Run(() => _ = RentalServer.GetAvailableServersAsync(1));
    }

    /**
     * 根据用户ID获取已登录账号
     * @param userId 用户ID
     * @return 账号，未找到时抛出异常
     */
    public static EntityAccount GetAccountByUserId(string userId)
    {
        lock (Lock)
        {
            var account = GameAccountList.FirstOrDefault(a => userId.Equals(a.UserId));
            return ErrorCodes.AccountNotFound.IsNull(account, userId);
        }
    }

    /**
     * 检查账号登录状态
     * 先尝试将该账号设为优先账号并确认能获取到网络服列表，否则抛出未登录异常
     * @param account 账号
     */
    public static void CheckAccountStatus(EntityAccountBase account)
    {
        lock (Lock)
        {
            // 设置优先账号
            // ReSharper disable once InvertIf
            if (SetPriorityAccount(account.Id))
            {
                // 设置优先账号成功
                var netServersItem = NetServer.GetAvailableNetGames();
                if (netServersItem.Length > 0)
                {
                    return;
                }
            }
            throw ErrorCodes.LogInNot.ThrowException(account.Id);
        }
    }

    /**
     * 启动账号自动更新任务
     * 每个账号独立定时，到点直接执行，不受轮询间隔影响
     * @param account 账号
     */
    private static void StartAutoUpdate(EntityAccount account)
    {
        lock (Lock)
        {
            _ = Task.Run(() => AutoUpdateAccountTaskAsync(account));
        }
    }

    /**
     * 账号自动更新任务
     * 等待固定间隔后检查涅槃账号可用天数并更新账号信息
     * @param account 账号
     */
    private static async Task AutoUpdateAccountTaskAsync(EntityAccount account)
    {
        // 账号已退出登录，不执行更新
        if (account.IsNotLogin())
        {
            return;
        }
        // 等待到更新时间
        await Task.Delay(TimeSpan.FromMinutes(28));
        // 等待期间账号可能已退出登录，不再执行更新
        if (account.IsNotLogin())
        {
            return;
        }
        // 检查涅槃账号是否过期
        var accountDay = await NirvanaManager.LoginDay();
        if (accountDay < 1)
        {
            // 未购买时不再弹出试用确认框，直接跳过自动更新
            Log.Warning("自动更新账号信息需要购买后才能使用，当前天数为 {AccountDay}，跳过自动更新: {AccountId}", accountDay, account.Id);
            return;
        }
        // 更新账号信息
        AutoUpdateAccount(account);
    }

    /**
     * 自动更新单个账号
     * 请求在账号锁外执行，写回前校验账号状态与凭证未被其他流程修改，并启动下一轮定时任务
     * @param account 账号
     */
    private static void AutoUpdateAccount(EntityAccount account)
    {
        // 是否找到目标账号配置
        var found = false;
        // 是否已启动下一轮自动更新任务
        var restarted = false;
        // 最近一次请求实际使用的 token，用于写回前校验凭证是否被其他流程更新
        var requestToken = account.Token;
        try
        {
            // 检查账号配置中是否存在目标账号，网络请求不在账号锁内执行，避免阻塞其他账号操作及续期流程
            found = ProcessAccountConfig(configAccounts => configAccounts.Any(item => account.Id.Equals(item.Id)));
            if (!found)
            {
                return;
            }
            // 更新账号信息，请求头按本次请求附加，避免修改全局请求头影响其他登录/续期请求
            var otp = FLauncher.AuthenticationUpdate(account.GetUserId(), action =>
            {
                try
                {
                    var token = account.GetToken();
                    requestToken = token;
                    action.Headers.Add("user-id", account.GetUserId());
                    action.Headers.Add("user-token", TokenUtil.Compute(action.Url.AbsolutePath, action.Content, token));
                }
                catch (Exception)
                {
                    // ignored
                }
            });
            // 更新已登录账号信息与账号配置信息
            ProcessAccountConfig((config, configAccounts) =>
            {
                ProcessAccountById(account.Id, item =>
                {
                    // 自动更新期间账号可能已退出登录或凭证已被其他流程更新，忽略本次更新，避免写回旧凭证或复活已退出账号
                    if (!GameAccountList.Contains(account) || !string.Equals(account.Token, requestToken, StringComparison.Ordinal))
                    {
                        Log.Information("[Account] 账号 {AccountName} 自动更新期间状态已变化，忽略本次更新", account.Name);
                        return;
                    }
                    // 更新已登录账号信息
                    account.UserId = otp.EntityId;
                    account.Token = otp.Token;
                    // 更新账号配置信息
                    item.UserId = account.UserId;
                    item.Token = account.Token;
                    // 启动账号自动更新任务
                    StartAutoUpdate(account);
                    restarted = true;
                    Log.Information("[Account] 账号 {AccountName} 自动更新成功", account.Name);
                }, configAccounts);
                if (restarted)
                {
                    SaveAccountConfig(config, configAccounts);
                }
            });
        }
        catch (Exception e)
        {
            Log.Warning(e, "[Account] 账号 {AccountName} 自动更新失败", account.Name);
        }
        finally
        {
            // 自动更新失败后继续下一轮定时任务，token 过期时由续期流程恢复凭证
            if (found && !restarted && account.IsLogin() && GetContainAccountListById(account.Id))
            {
                StartAutoUpdate(account);
            }
        }
    }

}

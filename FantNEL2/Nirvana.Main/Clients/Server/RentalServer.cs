using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities;
using Nirvana.Main.Entities.RentalServer;
using Nirvana.Main.Entities.RentalServer.Address;
using Nirvana.Main.Entities.RentalServer.Detail;
using Nirvana.Main.Entities.RentalServer.Owner;
using Nirvana.Main.Entities.RentalServer.PlayRecord;
using Nirvana.Main.Entities.RentalServer.Player;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.MainQueueTask;
using Serilog;

namespace Nirvana.Main.Clients.Server;

/**
 * 租赁服客户端
 * 与网络服不同，租赁服走 rental-server 系列接口，游戏类型固定为 8
 */
public static class RentalServer
{
    /**
     * 租赁服游戏类型
     */
    public const int GameType = 8;

    /**
     * 租赁服列表缓存
     *
     */
    private static readonly List<EntityRentalServerItem> Servers = [];

    /**
     * 租赁服列表锁
     */
    private static readonly Lock Lock = new();

    /**
     * 公开列表请求锁
     * 定时刷新与按需搜索共用该锁，保证同一时刻只发起一个请求
     */
    private static readonly SemaphoreSlim RequestLock = new(1, 1);

    /**
     * 两次公开列表请求的最小间隔
     */
    private static readonly TimeSpan MinRequestInterval = TimeSpan.FromSeconds(1);

    /**
     * 上一次公开列表请求的时间（UTC Ticks）
     */
    private static long _lastRequestTicks;

    /**
     * 本地 JSON 缓存是否已加载
     */
    private static bool _cacheLoaded;

    /**
     * 是否已执行过租赁服搜索
     */
    private static volatile bool _searched;

    /**
     * 添加租赁服
     * 已存在时更新为最新数据
     * @param server 租赁服
     */
    private static void Add(EntityRentalServerItem server)
    {
        lock (Lock)
        {
            var index = Servers.FindIndex(item => item.EntityId.Equals(server.EntityId));
            if (index >= 0)
            {
                // 已存在时覆盖为最新数据，避免缓存中的在线人数等信息过期
                Servers[index] = server;
                return;
            }
            Servers.Add(server);
        }
    }

    /**
     * 添加租赁服
     * 如果租赁服已存在，则不添加
     * @param servers 租赁服列表
     */
    private static void Add(params EntityRentalServerItem[] servers)
    {
        foreach (var server in servers)
        {
            Add(server);
        }
    }

    /**
     * 根据 ID 获取租赁服详情
     * @param id 租赁服 ID
     * @return 租赁服详情
     */
    private static EntityRentalServerItem? GetServerById(string id)
    {
        lock (Lock)
        {
            return Servers.FirstOrDefault(item => item.EntityId.Equals(id));
        }
    }

    /**
     * 从本地缓存获取租赁服列表
     * @param page 页码，从 1 开始
     * @return 租赁服列表，缓存不足时返回 null
     */
    private static EntityRentalServerItem[]? GetServers(int page)
    {
        var offset = (page - 1) * 10;
        lock (Lock)
        {
            if (Servers.Count >= offset + 10)
            {
                return [.. Servers.Skip(offset).Take(10)];
            }
            // 随机获取
            if (Servers.Count > 10)
            {
                // 从缓存中随机抽取 10 条，避免每次翻页顺序固定
                return [.. Servers.OrderBy(_ => Random.Shared.Next()).Take(10)];
            }
        }
        return null;
    }

    /**
     * 读取本地 JSON 缓存中的租赁服列表
     * 每个进程只加载一次
     */
    private static async Task LoadCacheAsync()
    {
        if (_cacheLoaded)
        {
            return;
        }
        _cacheLoaded = true;
        try
        {
            if (!File.Exists(PathUtil.RentalServerListCachePath))
            {
                return;
            }
            var json = await File.ReadAllTextAsync(PathUtil.RentalServerListCachePath);
            var items = JsonSerializer.Deserialize<EntityRentalServerItem[]>(json);
            if (items is not null)
            {
                // 打乱顺序，避免每次启动展示顺序固定
                Random.Shared.Shuffle(items);
                Add(items);
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "[租赁服] 读取列表缓存失败");
        }
    }

    /**
     * 保存租赁服列表到本地 JSON 缓存
     */
    private static async Task SaveCacheAsync()
    {
        try
        {
            // 创建缓存目录
            Directory.CreateDirectory(PathUtil.GameResourcePath);
            string json;
            lock (Lock)
            {
                json = JsonSerializer.Serialize(Servers);
            }
            await File.WriteAllTextAsync(PathUtil.RentalServerListCachePath, json);
        }
        catch (Exception e)
        {
            Log.Warning(e, "[租赁服] 保存列表缓存失败");
        }
    }

    /**
     * 获取租赁服列表
     * @param page 页码，从 1 开始
     * @return 租赁服列表
     */
    public static async Task<EntityRentalServerItem[]> GetAvailableServersAsync(int page)
    {
        // 避免未登录时，返回缓存数据
        await NetServer.GetAvailableNetGamesAsync();
        // 从缓存中获取
        var servers = GetServers(page);
        if (servers is not null)
        {
            return servers;
        }
        // 用 RequestLock 保证“检查缓存 + 请求 + 启动刷新循环”原子执行
        await RequestLock.WaitAsync();
        try
        {
            // 抢到锁后再次检查缓存，避免并发调用重复请求、重复启动刷新循环
            servers = GetServers(page);
            if (servers is not null)
            {
                return servers;
            }
            // 读取本地 JSON 缓存，避免等待网络请求
            await LoadCacheAsync();
            // 开启异步任务，获取租赁服列表到缓存
            _ = Task.Run(AvailableServersAsync);
            // JSON 缓存可用时直接返回
            servers = GetServers(page);
            if (servers is not null)
            {
                return servers;
            }
            // 从网络获取，速度较慢
            return await FetchAvailableAsync();
        }
        finally
        {
            RequestLock.Release();
        }
    }

    /**
     * 后台循环刷新公开租赁服列表
     * 最多循环 40 次，每次间隔约 4 秒
     */
    private static async Task AvailableServersAsync()
    {
        // 主队列任务与任务项，首次搜索后才创建
        EntityMainQueueTask? mainQueueTask = null;
        EntityMainQueueTaskItem? taskItem = null;
        try
        {
            for (var i = 0; i < 40; i++)
            {
                // 执行过一次搜索后才添加主队列任务，避免仅浏览时出现同步任务
                if (_searched && mainQueueTask is null)
                {
                    // 创建主队列任务
                    mainQueueTask = new EntityMainQueueTask
                    {
                        Name = "租赁服缓存同步",
                        Status = MainQueueTaskStatusEnum.Running
                    };
                    // 添加主队列任务
                    MainQueueTaskManager.AddMainQueueTask(mainQueueTask);
                    // 添加队列任务项
                    taskItem = mainQueueTask.AddItem(new EntityMainQueueTaskItem
                    {
                        Name = "同步任务"
                    });
                }
                // 更新任务项进度
                taskItem?.SetDownloadProgress(i * 2.5d);
                Thread.Sleep(4000);
                await GetAvailableAsync();
            }
        }
        finally
        {
            // 完成任务项
            taskItem?.SetDownloadProgress(100);
        }
    }

    /**
     * 获取公开租赁服列表，速度较慢
     * @param keyword 服务器名称关键词，为空时不过滤
     * @return 租赁服列表
     */
    private static async Task<EntityRentalServerItem[]> GetAvailableAsync(string? keyword = null)
    {
        await RequestLock.WaitAsync();
        try
        {
            return await FetchAvailableAsync(keyword);
        }
        finally
        {
            RequestLock.Release();
        }
    }

    /**
     * 请求公开租赁服列表并写入缓存
     * 调用方必须已持有 RequestLock
     * @param keyword 服务器名称关键词，为空时不过滤
     * @return 租赁服列表
     */
    private static async Task<EntityRentalServerItem[]> FetchAvailableAsync(string? keyword = null)
    {
        // 与上一次请求间隔不足时先等待，避免定时刷新与按需搜索叠加导致请求过于频繁
        var idle = GetRequestIdleTime();
        if (idle < MinRequestInterval)
        {
            await Task.Delay(MinRequestInterval - idle);
        }
        var response = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityRentalServerItem>>("/rental-server/query/available-public-server", new EntityRentalServersRequest
        {
            WorldNameKey = string.IsNullOrWhiteSpace(keyword) ? null : keyword
        });
        Interlocked.Exchange(ref _lastRequestTicks, DateTime.UtcNow.Ticks);
        var items = response.GetData();
        // 添加服务器到缓存
        Add(items);
        // 写入本地 JSON 缓存，供下次启动直接使用
        await SaveCacheAsync();
        return items;
    }

    /**
     * 距上一次公开列表请求的时间间隔
     * @return 时间间隔，从未请求过时返回最大值
     */
    private static TimeSpan GetRequestIdleTime()
    {
        var ticks = Interlocked.Read(ref _lastRequestTicks);
        return ticks is 0 ? TimeSpan.MaxValue : DateTime.UtcNow - new DateTime(ticks, DateTimeKind.Utc);
    }

    /**
     * 获取租赁服详情
     * @param serverId 服务器ID
     * @return 租赁服详情
     */
    public static async Task<EntityRentalServerDetailItem> GetDetailAsync(string serverId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityRentalServerDetailItem>>("/rental-server-details/get", new EntityRentalServerDetailRequest
        {
            ServerId = serverId
        });
        return response.GetData();
    }

    /**
     * 获取租赁服进入地址
     * 无密码的服务器 pwd 传空字符串；密码错误时由上游返回错误信息
     * @param serverId 服务器ID
     * @param pwd 服务器密码
     * @return 进入地址
     */
    public static async Task<EntityRentalServerAddressItem> GetAddressAsync(string serverId, string? pwd = null)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityRentalServerAddressItem>>("/rental-server-world-enter/get", new EntityRentalServerAddressRequest
        {
            ServerId = serverId,
            Pwd = pwd ?? string.Empty
        });
        return response.GetData();
    }

    /**
     * 获取当前账号在指定租赁服下的角色列表
     * @param serverId 服务器ID
     * @return 角色列表
     */
    public static async Task<EntityRentalServerPlayerItem[]> GetPlayersAsync(string serverId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityRentalServerPlayerItem>>("/rental-server-player/query/search-by-user-server", new EntityRentalServerPlayerRequest
        {
            ServerId = serverId
        });
        return response.GetData();
    }

    /**
     * 创建租赁服角色
     * @param serverId 服务器ID
     * @param name 角色名称
     * @return 创建后的角色
     */
    public static async Task<EntityRentalServerPlayerItem> CreatePlayerAsync(string serverId, string name)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityRentalServerPlayerItem>>("/rental-server-player", new EntityRentalServerPlayerCreateRequest
        {
            ServerId = serverId,
            UserId = GameAccountManager.GetAccount().GetUserId(),
            Name = name,
            EntityId = null
        });
        return response.GetData();
    }

    /**
     * 获取指定角色
     * @param serverId 服务器ID
     * @param playerId 角色ID
     * @return 角色
     */
    public static async Task<EntityRentalServerPlayerItem> GetPlayerAsync(string serverId, string playerId)
    {
        var list = await GetPlayersAsync(serverId);
        var player = list.FirstOrDefault(x => playerId.Equals(x.EntityId));
        return ErrorCodes.NotFoundName.IsNull(player, playerId);
    }

    /**
     * 获取房主信息
     * @param ownerId 房主用户ID
     * @return 房主信息
     */
    public static async Task<EntityRentalServerOwnerItem> GetOwnerAsync(string ownerId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityRentalServerOwnerItem>>("/user/query/search-by-uid", new EntityRentalServerOwnerRequest
        {
            UserId = ownerId
        });
        return response.GetData();
    }

    /**
     * 获取当前账号在指定租赁服下的游玩记录
     * @param serverId 服务器ID
     * @return 游玩记录
     */
    public static async Task<EntityRentalServerPlayRecordItem> GetPlayRecordAsync(string serverId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityRentalServerPlayRecordItem>>("/game-play-record/query/search-by-id-type", new EntityRentalServerPlayRecordRequest
        {
            Gid = serverId,
            Gtype = GameType
        });
        return response.GetData();
    }

    /**
     * 搜索租赁服，根据名称、ID、服务器名称搜索租赁服
     * @param keyword 搜索关键词
     * @return 租赁服列表
     */
    public static async Task<EntityRentalServerItem[]> SearchRentalServerAsync(string keyword)
    {
        // 标记已执行过搜索，后台同步循环据此添加主队列任务
        _searched = true;
        var list = new List<EntityRentalServerItem>();
        lock (Lock)
        {
            list.AddRange(Servers.Where(server => server.ServerName.Contains(keyword)));
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var server in Servers)
            {
                // ReSharper disable once InvertIf
                if (server.Name.Contains(keyword))
                {
                    var flag = list.All(item => !item.EntityId.Equals(server.EntityId));
                    if (flag)
                    {
                        list.Add(server);
                    }
                }
            }
            // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
            foreach (var server in Servers)
            {
                // ReSharper disable once InvertIf
                if (server.EntityId.Contains(keyword))
                {
                    var flag = list.All(item => !item.EntityId.Equals(server.EntityId));
                    if (flag)
                    {
                        list.Add(server);
                    }
                }
            }
        }
        // ReSharper disable once InvertIf
        if (GetServerById(keyword) is null)
        {
            var items = await GetAvailableAsync(keyword);
            list.AddRange(items);
        }
        return [.. list];
    }

}

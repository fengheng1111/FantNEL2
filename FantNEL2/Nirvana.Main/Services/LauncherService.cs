using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients;
using Nirvana.Main.Models.Launcher;
using Nirvana.Main.Models.MainQueueTask;
using Nirvana.Main.Models.Yggdrasil;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Services;

/**
 * 启动器服务
 * 负责准备代理运行资源、启动代理并管理运行状态与结束流程
 */
public class LauncherService : GameSetupService
{

    /**
     * 启动器服务ID
     */
    [JsonPropertyName("id")]
    public Guid Id { get; init; } = Guid.NewGuid();

    /**
     * 代理服务存储
     */
    private volatile InterceptorService? _interceptorService;

    /**
     * 代理服务
     */
    [JsonPropertyName("interceptor_service")]
    // ReSharper disable once MemberCanBePrivate.Global
    public InterceptorService? InterceptorService
    {
        get => _interceptorService;
        set => _interceptorService = value;
    }

    /**
     * 游戏状态
     * 0:未启动
     * 2:代理模式
     */
    [JsonPropertyName("game_status")]
    public int GameStatus
    {
        get => Volatile.Read(ref field);
        private set => Volatile.Write(ref field, value);
    }

    /**
     * 启动/结束状态锁
     * 只保护取消标记与代理服务引用，不覆盖耗时的启动流程
     */
    private readonly Lock _stateLock = new();

    /**
     * 是否已请求结束
     * 结束请求可能落在启动流程任意阶段，启动流程在关键节点检查并自行清理
     */
    private bool _cancelled;

    /**
     * 是否已请求结束
     */
    private bool IsCancelled()
    {
        lock (_stateLock)
        {
            return _cancelled;
        }
    }

    /**
     * 结束请求到达时中止启动流程
     */
    private void ThrowIfCancelled()
    {
        lock (_stateLock)
        {
            if (_cancelled)
            {
                throw new TaskCanceledException();
            }
        }
    }

    /**
     * 检查基础资源和补丁资源
     * 调用方需持有 gameVersionId 资源锁
     */
    private async Task CheckBaseResourceAsync(int gameVersionId)
    {
        await CheckBaseResourceAsync(Launcher.GameVersion, gameVersionId, MainQueueTask);
    }

    /**
     * 检查基础资源和补丁资源
     * @param gameVersion 游戏版本号
     * @param gameVersionId 游戏版本ID
     * @param mainQueueTask 显示下载进度的主队列任务
     */
    private static async Task CheckBaseResourceAsync(string gameVersion, int gameVersionId, EntityMainQueueTask mainQueueTask)
    {
        // 基础资源与 libraries 目录为所有版本共享，必须全局串行
        using var resourceLock = await AsyncKeyedLock.AcquireAsync(AsyncKeyedLock.Keys.BaseResources);

        // 获取基础游戏资源信息
        var gameResourceBase = await RLauncher.GetGamePatchInfoAsync();
        // 检查基础游戏资源本地资源过期
        var isExpiredBase = await CheckResourceExpiration("base", PathUtil.GameResourceBasePath, gameResourceBase.Md5);
        if (isExpiredBase)
        {
            // 添加主队列
            var taskItem = mainQueueTask.AddItem(new EntityMainQueueTaskItem
            {
                Name = "基础游戏资源"
            });
            // 下载基础游戏资源
            await DownloadGamePatchAndApplyAndSetProgress("base", taskItem, gameResourceBase.Url, gameResourceBase.Md5, gameResourceBase.Name, PathUtil.GameResourceBasePath);
        }

        // 获取游戏资源信息
        var gameResource = await RLauncher.GetGamePatchInfoAsync(gameVersionId);
        // 检查游戏资源本地资源过期
        var isExpiredGame = await CheckResourceExpiration($"game_{gameVersion}", PathUtil.GameResourceBasePath, gameResource.Md5);
        if (isExpiredGame)
        {
            // 添加主队列
            var taskItem = mainQueueTask.AddItem(new EntityMainQueueTaskItem
            {
                Name = $"游戏资源|{gameVersion}"
            });
            // 下载游戏资源
            await DownloadGamePatchAndApplyAndSetProgress($"game_{gameVersion}", taskItem, gameResource.Url, gameResource.Md5, gameResource.Name, PathUtil.GameResourceBasePath);
        }

        // 登录补丁路径
        var gameCorePath = GetAuthCorePath(gameVersion);
        // 检查游戏登录补丁本地资源过期
        var isExpiredGameLogin = await CheckResourceExpiration($"auth_core_{gameVersion}", gameCorePath, gameResource.CoreLibMd5);
        if (isExpiredGameLogin)
        {
            // 清空目录内容
            if (Directory.Exists(gameCorePath))
            {
                Directory.Delete(gameCorePath, true);
            }
            // 添加主队列
            var taskItem = mainQueueTask.AddItem(new EntityMainQueueTaskItem
            {
                Name = $"游戏登录补丁|{gameVersion}"
            });
            // 下载游戏登录补丁
            await DownloadGamePatchAndApplyAndSetProgress($"auth_core_{gameVersion}", taskItem, gameResource.CoreLibUrl, gameResource.CoreLibMd5, gameResource.CoreLibName, gameCorePath);
        }
        // 每次准备资源都校验并回填登录补丁：libraries 中的同名文件可能在版本资源更新后变回原版，
        // 而 auth_core 的 MD5 标记不会因此失效；内容一致时跳过，避免重复拷贝
        // 安装游戏登录补丁
        FileUtil.ReplaceFilesByFileName(PathUtil.GameLibrariesPath, gameCorePath, "*.jar", (filePath, libraryPath) =>
        {
            Log.Information("替换文件资源|{FilePath} > {LibraryPath}", filePath, libraryPath);
        }, compareContent: true);

        // 盒子版本 JSON 可能带尾随逗号，统一规范化为严格 JSON
        await NormalizeVersionJsonFilesAsync();
    }

    /**
     * 获取游戏验证核心资源路径
     * @return 游戏验证核心资源路径
     */
    private string GetAuthCorePath()
    {
        return GetAuthCorePath(Launcher.GameVersion);
    }

    /**
     * 获取游戏验证核心资源路径
     * @param gameVersion 游戏版本号
     * @return 游戏验证核心资源路径
     */
    private static string GetAuthCorePath(string gameVersion)
    {
        return Path.Combine(PathUtil.GameAuthResourcePath, "auth_core_" + gameVersion);
    }

    /**
     * 检查服务器资源信息
     * 调用方需持有 ServerId 资源锁
     * @return 服务器资源路径
     */
    private async Task<string> CheckServerResource()
    {
        // 添加主队列任务项
        var taskItem = MainQueueTask.AddItem(new EntityMainQueueTaskItem
        {
            Name = $"检查服务器资源|{Launcher.ServerName}"
        });
        // 获取下载服务器资源信息
        var downloadServerResource = await RLauncher.GetDownloadServerResourceAsync(Launcher.ServerId);
        // 服务器资源路径
        var serverResourcePath = Path.Combine(PathUtil.ServerResourcePath, "server_" + Launcher.ServerId);
        // 清理过期的服务器资源
        foreach (var subEntity in downloadServerResource.SubEntities)
        {
            // 如果资源过期，下载资源
            var isExpiredServerResource = await CheckResourceExpiration($"server_{subEntity.ResMd5}", serverResourcePath, subEntity.ResMd5);
            // ReSharper disable once InvertIf
            if (isExpiredServerResource)
            {
                // 删除过期资源
                if (Directory.Exists(serverResourcePath))
                {
                    Directory.Delete(serverResourcePath, true);
                }
            }
        }
        // 需要刷新服务器资源缓存
        var isNeedRefresh = false;
        // 开始检查服务器资源过期
        foreach (var subEntity in downloadServerResource.SubEntities)
        {
            // 如果资源过期，下载资源
            var isExpiredServerResource = await CheckResourceExpiration($"server_{subEntity.ResMd5}", serverResourcePath, subEntity.ResMd5);
            // ReSharper disable once InvertIf
            if (isExpiredServerResource)
            {
                // 下载服务器资源
                await DownloadGamePatchAndApplyA($"服务器资源|{subEntity.ResName}", $"server_{subEntity.ResMd5}", taskItem, subEntity.ResUrl, subEntity.ResMd5, subEntity.ResName, serverResourcePath);
                // 标记需要刷新服务器资源缓存
                isNeedRefresh = true;
            }
        }
        // 如果需要刷新服务器资源缓存，重新缓存服务器资源信息
        if (isNeedRefresh)
        {
            await ReGetServerMods(serverResourcePath);
        }
        // 设置任务进度为 100%
        taskItem.SetDownloadProgress(100);
        return serverResourcePath;
    }

    /**
     * 获取服务器模组信息，会进行正常检查和下载
     * 调用方需持有 ServerId 资源锁
     * @return 服务器模组列表
     */
    private async Task<EntityCacheMod[]> GetServerModsAsync()
    {
        // 获取服务器资源路径并检查资源
        var serverResourcePath = await CheckServerResource();
        return await ReadServerModsAsync(serverResourcePath);
    }

    /**
     * 读取已检查完成的服务器模组信息
     * 调用方需持有 ServerId 资源锁
     * @param serverResourcePath 服务器资源路径
     */
    private static async Task<EntityCacheMod[]> ReadServerModsAsync(string serverResourcePath)
    {
        // 缓存服务器模组信息路径
        var cacheModsPath = Path.Combine(serverResourcePath, "cache_mods.json");
        // 服务器模组信息缓存不存在，抛出异常
        if (!File.Exists(cacheModsPath))
        {
            throw ErrorCodes.ServerModsNotFound.ThrowException(cacheModsPath);
        }
        var cacheModsJson = await File.ReadAllTextAsync(cacheModsPath);
        // 反序列化服务器模组信息
        var entityCacheMods = JsonSerializer.Deserialize<EntityCacheMod[]>(cacheModsJson);
        // 服务器模组信息反序列化失败，抛出异常
        return ErrorCodes.ServerModsNotFound.IsNull(entityCacheMods, cacheModsJson);
    }

    /**
     * 获取游戏验证模组信息，不会进行下载
     * @return 游戏验证模组列表
     */
    private async Task<EntityCacheMod[]> GetGameAuthModsAsync()
    {
        // 获取游戏版本ID
        var gameVersionId = GetGameVersionId();
        // 获取游戏验证资源信息列表
        var gameAuthItemList = await RLauncher.GetGameAuthItemListAsync(gameVersionId, Launcher.GameType);
        // 资源列表Id
        var gameAuthItemResourceIds = gameAuthItemList.IidList;
        // 获取游戏验证资源信息列表
        var gameAuthList = await RLauncher.GetGameItemAsync(gameAuthItemResourceIds);
        // 游戏验证模组列表
        var modList = new List<EntityCacheMod>();
        // 检查游戏验证资源信息列表
        foreach (var gameAuthItem in gameAuthList)
        {
            modList.AddRange(gameAuthItem.SubEntities.Select(subEntity => new EntityCacheMod
            {
                ModPath = $"{gameAuthItem.ItemId}@{gameAuthItem.MTypeId}@{gameAuthItem.EntityId}.jar",
                Id = $"{gameAuthItem.ItemId}@{gameAuthItem.MTypeId}@{gameAuthItem.EntityId}.jar",
                Iid = gameAuthItem.ItemId,
                Md5 = subEntity.JarMd5.ToUpperInvariant()
            }));
        }
        return [.. modList];
    }

    /**
     * 获取游戏完整模组信息
     * 调用方需持有 ServerId 资源锁
     * @param serverResourcePath 已检查完成的服务器资源路径，为空时重新检查
     * @return 合并后的完整模组列表
     */
    private async Task<EntityCacheMod[]> GetGameModsAsync(string? serverResourcePath = null)
    {
        // 获取游戏验证模组信息
        var gameAuthMods = await GetGameAuthModsAsync();
        // 获取服务器模组信息
        var serverMods = serverResourcePath is null
            ? await GetServerModsAsync()
            : await ReadServerModsAsync(serverResourcePath);
        // 合并游戏验证模组和服务器模组
        return [.. gameAuthMods.Union(serverMods)];
    }

    /**
     * 重新获取服务器模组信息
     * 调用方需持有 ServerId 资源锁
     * @param serverResourcePath 服务器资源路径
     */
    private static async Task ReGetServerMods(string serverResourcePath)
    {
        // 缓存服务器模组信息路径
        var cacheModsPath = Path.Combine(serverResourcePath, "cache_mods.json");
        // 服务器模组路径
        var modsPath = Path.Combine(serverResourcePath, ".minecraft", "mods");
        // 重新获取服务器模组信息
        var array = Directory.EnumerateFiles(modsPath, "*.jar", SearchOption.AllDirectories);
        // 服务器模组信息列表
        var entityCacheMods = new List<EntityCacheMod>();
        // 遍历所有模组文件
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var modPath in array)
        {
            // 获取模组文件名
            var modFileName = Path.GetFileName(modPath);
            // 跳过空尾随分隔符、根路径等情况
            if (string.IsNullOrWhiteSpace(modFileName))
            {
                continue;
            }
            // 模组文件名未包含版本号，跳过
            if (!modFileName.Contains('@'))
            {
                Log.Warning("模组文件名未包含版本号，跳过: {ModFileName}", modFileName);
                continue;
            }
            entityCacheMods.Add(new EntityCacheMod
            {
                ModPath = modFileName,
                Id = modFileName,
                Iid = modFileName.Split('@')[0],
                Md5 = FileUtil.ComputeMd5FromFile(modPath)
            });
        }
        // 序列化服务器模组信息
        var cacheModsJson = JsonSerializer.Serialize(entityCacheMods);
        // 写入服务器模组信息缓存
        await File.WriteAllTextAsync(cacheModsPath, cacheModsJson);
    }

    /**
     * 结束当前实例：取消队列任务、关闭代理并释放保活
     */
    public async Task EndGameAsync()
    {
        // 取消队列任务，避免正在启动的下载被暂停后永久阻塞
        MainQueueTask.Cancel();

        // 标记结束并取出代理服务，启动流程在后续节点自行退出
        InterceptorService? interceptorService;
        lock (_stateLock)
        {
            _cancelled = true;
            interceptorService = InterceptorService;
            InterceptorService = null;
        }
        // 关闭代理
        if (interceptorService is not null)
        {
            await interceptorService.ShutdownAsync();
        }
    }

    /**
     * 启动代理：准备运行资源并创建代理服务
     */
    public async Task StartProxyAsync()
    {
        // 结束请求可能早于启动流程
        ThrowIfCancelled();

        // 1.8.9 > 1008009
        // 优先获取游戏补丁ID，避免不支持的版本号
        var gameVersionId = GetGameVersionId();

        // 设置游戏状态为代理模式
        GameStatus = 2;

        // 设置任务状态为运行中
        MainQueueTask.Status = MainQueueTaskStatusEnum.Running;

        // 版本资源按游戏版本串行
        using (await AsyncKeyedLock.AcquireAsync(AsyncKeyedLock.Keys.GameVersion(gameVersionId)))
        {
            ThrowIfCancelled();
            // 检查基础资源和补丁资源
            await CheckBaseResourceAsync(gameVersionId);
            // 在锁内读取版本 JSON，避免读到正在替换的文件
            await GetVersionObj();
        }

        // 服务器资源按服务器串行
        EntityCacheMod[] modList;
        if (Launcher.IsRental)
        {
            // 租赁服没有服务器资源项，只使用游戏验证模组
            modList = await GetGameAuthModsAsync();
        }
        else
        {
            using (await AsyncKeyedLock.AcquireAsync(AsyncKeyedLock.Keys.Server(Launcher.ServerId)))
            {
                ThrowIfCancelled();
                // 获取游戏模组信息
                modList = await GetGameModsAsync();
            }
        }

        // 资源准备完成后再次检查结束请求
        ThrowIfCancelled();

        var interceptorService = new InterceptorService(new EntityGameInterceptor
        {
            GameVersionId = gameVersionId,
            AuthCorePath = GetAuthCorePath(),
            ServerId = Launcher.ServerId,
            GameVersion = Launcher.GameVersion,
            ModList = modList,
            UserId = Launcher.UserId,
            ServerIp = Launcher.ServerIp,
            ServerPort = Launcher.ServerPort,
            ServerName = Launcher.ServerName,
            NickName = Launcher.CharacterName
        });
        // 等待代理绑定完成，绑定失败会抛出异常并终止启动流程
        await interceptorService.CreateInterceptorAsync();
        var accountType = Launcher.GetAccount().Type;
        Log.Information("代理账号信息: 角色={Role}, 账号类型={AccountType}, 渠道={Channel}, 目标={Host}:{Port}, 模组数={ModCount}",
            Launcher.CharacterName, accountType, accountType.Contains("4399") ? "4399pc" : "netease", Launcher.ServerIp, Launcher.ServerPort, modList.Length);

        // 创建代理与结束请求可能并发，在状态锁内确认是否已被结束
        bool cancelled;
        lock (_stateLock)
        {
            cancelled = _cancelled;
            if (!cancelled)
            {
                InterceptorService = interceptorService;
            }
        }
        if (cancelled)
        {
            await interceptorService.ShutdownAsync();
            throw new TaskCanceledException();
        }

        // 设置任务状态为已完成
        MainQueueTask.Status = MainQueueTaskStatusEnum.Completed;
        MainQueueTask.SetDownloadProgress(100);
    }

    /**
     * 代理是否正在运行
     */
    public bool IsRunningProxy()
    {
        var interceptorService = InterceptorService;
        return interceptorService is not null && interceptorService.IsRunning();
    }

}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Development;
using Nirvana.Main.Entities.Plugins;
using Nirvana.Main.Interceptor;
using Nirvana.Main.Models.MainQueueTask;
using Nirvana.Main.Models.Plugin;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 插件管理器
 * 负责插件加载、安装、卸载、启禁用及自动更新
 */
public static class PluginsManager
{
    // 插件状态与缓存锁
    private static readonly Lock Lock = new();

    // 安装信号量，串行化安装流程
    private static readonly SemaphoreSlim InstallSemaphore = new(1, 1);

    // 已加载插件状态缓存（含禁用插件）
    private static readonly List<PluginState> PluginStates = [];

    // 启用插件快照缓存：事件派发高频调用，避免每个数据包扫描插件目录并计算 SHA256
    private static volatile PluginState[]? _enabledStatesCache;

    // 启用插件快照缓存时间（Environment.TickCount64）
    private static long _enabledStatesCacheAtMs;

    // 启用插件快照缓存有效期（毫秒），保证外部替换插件文件后仍能被发现
    private const int EnabledStatesCacheTtlMs = 2000;

    /**
     * 静态构造函数：清理上次卸载遗留的 .deleted 插件文件
     */
    static PluginsManager()
    {
        // 插件目录可能尚未创建（首次启动时），无需清理
        if (!Directory.Exists(PathUtil.PluginsPath))
        {
            return;
        }
        var deletedFiles = Directory.GetFiles(PathUtil.PluginsPath, "*.deleted");
        foreach (var deletedFile in deletedFiles)
        {
            try
            {
                File.Delete(deletedFile);
            }
            catch (Exception e)
            {
                Log.Error(e, "删除插件失败: {FilePath}", deletedFile);
            }
        }
    }

    /**
     * 获取所有启用插件状态（事件派发使用）
     * @return 所有启用插件状态
     */
    public static PluginState[] GetPluginStates()
    {
        // 高频率调用走缓存快照，避免每个数据包读取插件目录与计算插件文件 SHA256
        var now = Environment.TickCount64;
        var cache = _enabledStatesCache;
        if (cache is not null && now - Volatile.Read(ref _enabledStatesCacheAtMs) < EnabledStatesCacheTtlMs)
        {
            return cache;
        }
        lock (Lock)
        {
            now = Environment.TickCount64;
            cache = _enabledStatesCache;
            if (cache is not null && now - _enabledStatesCacheAtMs < EnabledStatesCacheTtlMs)
            {
                return cache;
            }
            cache = [.. GetAllPluginStates().Where(pluginState => pluginState.IsEnabled)];
            _enabledStatesCache = cache;
            Volatile.Write(ref _enabledStatesCacheAtMs, now);
            return cache;
        }
    }

    /**
     * 清空启用插件快照缓存（插件安装、卸载、启禁用后立即生效）
     */
    private static void InvalidateEnabledStatesCache()
    {
        lock (Lock)
        {
            _enabledStatesCache = null;
        }
    }

    /**
     * 获取所有插件状态，包含禁用插件（插件管理使用）
     * @return 所有插件状态
     */
    private static PluginState[] GetAllPluginStates()
    {
        lock (Lock)
        {
            // 插件目录不存在，返回空数组
            if (!Directory.Exists(PathUtil.PluginsPath))
            {
                return [];
            }
            // 正在安装插件，返回缓存快照，避免读取到正在写入的插件文件
            if (InstallSemaphore.CurrentCount is 0)
            {
                return [.. PluginStates];
            }
            // 加载所有插件
            var pluginStates = new List<PluginState>();
            // 获取所有插件文件路径
            var pluginFiles = Directory.GetFiles(PathUtil.PluginsPath, "*.dll");
            // 遍历所有插件文件路径
            foreach (var pluginFile in pluginFiles)
            {
                try
                {
                    // 计算插件SHA256哈希值
                    var sha256 = Tools.ComputeSha256(pluginFile);
                    // 检查插件是否已加载
                    var pluginState = GetPluginStateBySha256(sha256);
                    if (pluginState is not null)
                    {
                        // 已加载插件（含禁用），直接加入结果
                        pluginStates.Add(pluginState);
                        continue;
                    }
                    // 加载插件
                    pluginState = new PluginState(pluginFile, sha256);
                    // 尝试加载插件类型，验证程序集可正常读取
                    EventManager.GetTypes(pluginState);
                    // 获取插件ID属性
                    var pluginIdAttribute = EventManager.GetAttribute<PluginIdAttribute>(pluginState);
                    if (pluginIdAttribute is null)
                    {
                        continue;
                    }
                    // 检查是否已加载相同ID插件（不同文件或版本）
                    var sameIdPluginState = PluginStates.FirstOrDefault(state => GetPluginId(state)?.Id == pluginIdAttribute.Id);
                    if (sameIdPluginState is not null)
                    {
                        // 旧插件文件仍存在，跳过当前插件
                        if (File.Exists(sameIdPluginState.FilePath))
                        {
                            continue;
                        }
                        // 旧插件文件已不存在，移除旧状态，加载当前插件
                        PluginStates.Remove(sameIdPluginState);
                    }
                    // 移除同路径的旧版本状态（文件被外部替换）
                    PluginStates.RemoveAll(state => state.FilePath == pluginFile);
                    // 恢复禁用状态
                    if (GetDisabledPluginIds().Contains(pluginIdAttribute.Id))
                    {
                        pluginState.IsEnabled = false;
                    }
                    // 插件ID属性存在，添加到插件状态列表
                    PluginStates.Add(pluginState);
                    pluginStates.Add(pluginState);
                }
                catch (Exception e)
                {
                    Log.Error(e, "加载插件失败: {FilePath}", pluginFile);
                }
            }
            return [.. pluginStates];
        }
    }

    /**
     * 获取待删除文件路径（时间戳精确到毫秒并附加GUID，避免同一秒内重复操作导致目标文件名冲突）
     * @param filePath 文件路径
     * @return 待删除文件路径
     */
    private static string GetDeletedFilePath(string filePath)
    {
        return $"{filePath}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid():N}.deleted";
    }

    /**
     * 获取已禁用插件ID
     * @return 已禁用插件ID数组
     */
    private static int[] GetDisabledPluginIds()
    {
        return AppConfig.Config.GetValue<int[]>("disabled_plugin_ids");
    }

    /**
     * 添加已禁用插件ID并保存配置
     * @param id 插件ID
     */
    private static void AddDisabledPluginId(int id)
    {
        var disabledPluginIds = GetDisabledPluginIds();
        if (disabledPluginIds.Contains(id))
        {
            return;
        }
        AppConfig.Config.SetValue("disabled_plugin_ids", new List<int>(disabledPluginIds) { id }.ToArray());
    }

    /**
     * 移除已禁用插件ID并保存配置
     * @param id 插件ID
     */
    private static void RemoveDisabledPluginId(int id)
    {
        var disabledPluginIds = GetDisabledPluginIds();
        if (!disabledPluginIds.Contains(id))
        {
            return;
        }
        AppConfig.Config.SetValue("disabled_plugin_ids", disabledPluginIds.Where(disabledPluginId => disabledPluginId != id).ToArray());
    }

    /**
     * 获取指定SHA256哈希值的插件状态
     * @param sha256 插件SHA256哈希值
     * @return 插件状态，未加载时返回 null
     */
    private static PluginState? GetPluginStateBySha256(string sha256)
    {
        return PluginStates.Find(p => p.Sha256 == sha256);
    }

    /**
     * 获取指定插件状态的插件ID
     * @param pluginState 插件状态
     * @return 插件ID特性，未标注时返回 null
     */
    private static PluginIdAttribute? GetPluginId(PluginState pluginState)
    {
        var pluginIdAttribute = EventManager.GetAttribute<PluginIdAttribute>(pluginState);
        return pluginIdAttribute;
    }

    /**
     * 获取指定插件状态（包含禁用插件）
     * @param id 插件ID
     * @return 插件状态，不存在时返回 null
     */
    private static PluginState? GetPluginStateById(int id)
    {
        var pluginStates = GetAllPluginStates();
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var pluginState in pluginStates)
        {
            var pluginId = GetPluginId(pluginState);
            if (pluginId is null)
            {
                continue;
            }
            if (pluginId.Id == id)
            {
                return pluginState;
            }
        }
        return null;
    }

    /**
     * 获取所有可安装插件
     * @param sort 排序方式 download | time
     * @return 所有可安装插件
     */
    public static async Task<EntityPlugin[]> GetInstallPlugins(string sort = "time")
    {
        var response = await X19Extensions.Nirvana.GetSync<ApiResponse<EntityPlugin[]>>($"/api/v1/plugins?sort={sort}");
        return response.GetData();
    }

    /**
     * 自动更新已安装插件
     * 先比对本地 SHA256 与商店最新版本，一致时跳过，不一致时才进入安装流程
     * 单个插件更新失败不影响其它插件，也不阻断启动流程
     */
    public static async Task AutoUpdatePlugins()
    {
        // 自动更新配置关闭时跳过
        if (!AppConfig.Config.EqualsTo("auto_update_plugin", true))
        {
            return;
        }
        // 收集已安装插件 ID（去重，包含禁用的插件，更新后保留禁用记录）
        var pluginIds = new HashSet<int>();
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var pluginState in GetAllPluginStates())
        {
            var pluginId = GetPluginId(pluginState);
            if (pluginId is not null)
            {
                pluginIds.Add(pluginId.Id);
            }
        }
        if (pluginIds.Count is 0)
        {
            return;
        }
        Log.Information("[自动更新] 开始检查已安装插件: {Count}", pluginIds.Count);
        var updatedCount = 0;
        foreach (var id in pluginIds)
        {
            try
            {
                // 先获取商店最新版本信息，仅在不一致时才安装，避免无更新时进入安装流程
                EntityPlugin plugin;
                try
                {
                    plugin = await GetEntityPluginById(id);
                }
                catch (CodeException)
                {
                    // 本地自编译/未上架插件在商店中不存在，跳过自动更新
                    Log.Information("[自动更新] 跳过未上架的本地插件: {Id}", id);
                    continue;
                }
                var installedPluginState = GetPluginStateById(id);
                if (installedPluginState is not null && string.Equals(installedPluginState.Sha256, plugin.DownloadSha256, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                // 版本不一致，重新下载安装
                await InstallPluginById(id);
                updatedCount++;
                Log.Information("[自动更新] 插件已更新: {Id}", id);
            }
            catch (Exception e)
            {
                // 商店不可用、下载失败等只记录日志，不影响启动
                Log.Error(e, "自动更新插件失败: {Id}", id);
            }
        }
        Log.Information("[自动更新] 检查完成，已更新 {Count} 个插件", updatedCount);
    }

    /**
     * 安装指定插件（会先安装其依赖插件）
     * @param id 插件ID
     */
    public static Task InstallPluginById(int id)
    {
        return InstallPluginById(id, []);
    }

    /**
     * 安装指定插件（会先安装其依赖插件）
     * @param id 插件ID
     * @param visiting 正在安装的插件ID集合，用于循环依赖防护
     */
    private static async Task InstallPluginById(int id, HashSet<int> visiting)
    {
        // 循环依赖防护
        if (!visiting.Add(id))
        {
            return;
        }
        var plugin = await GetEntityPluginById(id);
        // 先安装依赖插件
        foreach (var dependency in plugin.Dependencies)
        {
            await InstallPluginById(dependency.Id, visiting);
        }
        // 已安装且与下载版本一致，跳过安装
        var installedPluginState = GetPluginStateById(id);
        if (installedPluginState is not null &&
            string.Equals(installedPluginState.Sha256, plugin.DownloadSha256, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        // 串行化安装流程
        await InstallSemaphore.WaitAsync();
        // 临时目录
        var tempPath = Path.Combine(Path.GetTempPath(), "nirvana", "plugins");
        // 临时文件名称
        var tempFileName = $"{plugin.DownloadSha256}_{Guid.NewGuid():N}.dll";
        // 临时文件路径
        var tempFilePath = Path.Combine(tempPath, tempFileName);
        // 创建主队列任务
        var mainQueueTask = new EntityMainQueueTask
        {
            Name = $"安装插件|{plugin.Name}",
            Status = MainQueueTaskStatusEnum.Running
        };
        try
        {
            // 添加主队列任务
            MainQueueTaskManager.AddMainQueueTask(mainQueueTask);
            // 下载插件
            await mainQueueTask.DownloadAsync(plugin.DownloadUrl, tempFileName, tempPath);
            // 校验下载文件完整性
            if (!string.Equals(await Tools.ComputeSha256Async(tempFilePath), plugin.DownloadSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"插件文件校验失败: {plugin.Name}");
            }
            // 创建插件目录，如果不存在则创建
            Directory.CreateDirectory(PathUtil.PluginsPath);
            // 防止插件名称包含路径分隔符导致路径穿越
            var filePath = Path.Combine(PathUtil.PluginsPath, Path.GetFileName(plugin.Name) + ".dll");
            // 避免读取到正在复制的插件
            lock (Lock)
            {
                // 下载成功后再卸载旧版本，避免安装失败丢失旧插件
                // 保留禁用记录，避免用户手动禁用的插件被更新后自动启用
                UninstallPluginByIdSingle(id, false);
                // 避免文件名冲突（同名不同ID的插件）
                if (File.Exists(filePath))
                {
                    File.Move(filePath, GetDeletedFilePath(filePath));
                }
                // 移动临时文件到插件目录
                File.Move(tempFilePath, filePath);
            }
            // 标记队列任务完成
            mainQueueTask.Status = MainQueueTaskStatusEnum.Completed;
            mainQueueTask.SetDownloadProgress(100);
        }
        catch (Exception e)
        {
            // 异常未被处理时队列会一直停留在运行中，这里统一标记为失败并记录日志
            mainQueueTask.Status = MainQueueTaskStatusEnum.Failed;
            Log.Error(e, "安装插件失败: {Plugin}", plugin.Name);
            // 清理临时文件
            try
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
            catch (Exception deleteException)
            {
                Log.Error(deleteException, "清理临时文件失败: {FilePath}", tempFilePath);
            }
            throw;
        }
        finally
        {
            InstallSemaphore.Release();
        }
    }

    /**
     * 卸载指定插件
     * @param pluginState 插件状态
     * @param clearDisabledRecord 是否清除禁用记录（升级安装时保留，避免用户手动禁用的插件被更新后自动启用）
     */
    private static void UninstallPluginById(PluginState pluginState, bool clearDisabledRecord)
    {
        lock (Lock)
        {
            // 禁用插件
            pluginState.IsEnabled = false;
            // 将文件名改为待删除名称
            File.Move(pluginState.FilePath, GetDeletedFilePath(pluginState.FilePath));
            // 从插件状态列表中移除插件
            PluginStates.Remove(pluginState);
            InvalidateEnabledStatesCache();
            // 清除禁用记录
            // ReSharper disable once InvertIf
            if (clearDisabledRecord)
            {
                var pluginId = GetPluginId(pluginState);
                if (pluginId is not null)
                {
                    RemoveDisabledPluginId(pluginId.Id);
                }
            }
        }
    }

    /**
     * 卸载指定插件
     * @param id 插件ID
     * @param clearDisabledRecord 是否清除禁用记录
     */
    private static void UninstallPluginByIdSingle(int id, bool clearDisabledRecord = true)
    {
        // 获取插件状态
        var pluginState = GetPluginStateById(id);
        if (pluginState is null)
        {
            return;
        }
        UninstallPluginById(pluginState, clearDisabledRecord);
    }

    /**
     * 卸载指定插件（会先卸载依赖它的插件）
     * @param id 插件ID
     */
    public static async Task UninstallPluginById(int id)
    {
        // 获取所有插件状态
        var pluginStates = GetAllPluginStates();
        // 获取所有插件信息
        var plugins = await GetEntityPlugins(pluginStates);
        // 卸载插件
        await UninstallPluginById(id, plugins, []);
    }

    /**
     * 递归卸载指定插件：先卸载依赖它的插件，再卸载自身
     * @param id 插件ID
     * @param plugins 所有插件信息
     * @param visited 已访问的插件ID集合，用于循环依赖防护
     */
    private static async Task UninstallPluginById(int id, EntityPlugin[] plugins, HashSet<int> visited)
    {
        // 循环依赖防护
        if (!visited.Add(id))
        {
            return;
        }
        // 遍历所有插件，找出依赖当前插件的插件
        // 先卸载这些插件，再卸载当前插件
        foreach (var plugin in plugins)
        {
            // 跳过当前插件自身，避免自依赖导致无限递归
            if (plugin.Id == id)
            {
                continue;
            }
            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var dependency in plugin.Dependencies)
            {
                // 卸载依赖当前插件的插件
                // ReSharper disable once InvertIf
                if (dependency.Id == id)
                {
                    await UninstallPluginById(plugin.Id, plugins, visited);
                    break;
                }
            }
        }
        UninstallPluginByIdSingle(id);
    }

    /**
     * 获取指定插件的状态信息（含是否安装、启用及依赖是否可用）
     * @param id 插件ID
     * @return 插件状态信息
     */
    public static async Task<EntityPluginStatus> GetEntityPluginStatusById(int id)
    {
        var pluginState = GetPluginStateById(id);
        EntityPlugin plugin;
        try
        {
            // 获取商店插件信息
            plugin = await GetEntityPluginById(id);
        }
        catch (CodeException) when (pluginState is not null)
        {
            // 商店中不存在的本地插件，使用本地元数据构造信息
            plugin = CreateLocalPluginEntity(id, pluginState);
        }
        // 检查所有层级依赖是否可用
        var dependenciesAvailable = await AreDependenciesAvailable(plugin);
        // 创建插件状态
        return EntityPluginStatus.Create(plugin, pluginState, dependenciesAvailable);
    }

    /**
     * 为未上架的本地插件构造插件信息
     * @param id 插件ID
     * @param pluginState 本地插件状态
     * @return 插件信息
     */
    private static EntityPlugin CreateLocalPluginEntity(int id, PluginState pluginState)
    {
        var pluginId = GetPluginId(pluginState);
        var fileInfo = new FileInfo(pluginState.FilePath);
        var updatedAt = fileInfo.Exists ? fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : string.Empty;
        return new EntityPlugin
        {
            Id = id,
            Name = Path.GetFileNameWithoutExtension(pluginState.FilePath),
            Version = pluginId?.Version ?? string.Empty,
            Description = "本地插件（未上架）",
            Tag = string.Empty,
            Status = 1,
            IsOfficial = 2,
            DownloadCount = 0,
            AuthorName = "本地",
            DownloadUrl = string.Empty,
            DownloadSha256 = pluginState.Sha256,
            FileSize = fileInfo.Exists ? (int)fileInfo.Length : null,
            CreatedAt = updatedAt,
            UpdatedAt = updatedAt,
            Dependencies = []
        };
    }

    /**
     * 获取指定插件信息
     * @param id 插件ID
     * @return 插件信息
     */
    private static async Task<EntityPlugin> GetEntityPluginById(int id)
    {
        var response = await X19Extensions.Nirvana.GetSync<ApiResponse<EntityPlugin>>($"/api/v1/plugins/{id}");
        return response.GetData();
    }

    /**
     * 按插件ID批量查询插件信息
     * @param pluginIds 插件ID列表
     * @return 插件信息列表
     */
    private static async Task<EntityPlugin[]> GetEntityPluginsByIds(params int[] pluginIds)
    {
        var response = await X19Extensions.Nirvana.PostSync<ApiResponse<EntityPlugin[]>>("/api/v1/plugins/queries", new EntityPluginsQueriesRequest
        {
            PluginIds = pluginIds
        });
        return response.GetData();
    }

    /**
     * 按插件状态批量查询插件信息
     * @param pluginStates 插件状态列表
     * @return 插件信息列表
     */
    private static async Task<EntityPlugin[]> GetEntityPlugins(params PluginState[] pluginStates)
    {
        var pluginIds = new List<int>();
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var pluginState in pluginStates)
        {
            var pluginId = GetPluginId(pluginState);
            if (pluginId is null)
            {
                continue;
            }
            pluginIds.Add(pluginId.Id);
        }
        if (pluginIds.Count is 0)
        {
            return [];
        }
        try
        {
            return await GetEntityPluginsByIds([.. pluginIds]);
        }
        catch (CodeException)
        {
            // 批量查询中存在未上架的本地插件时，逐条查询存在的插件，未上架的跳过
            var plugins = new List<EntityPlugin>();
            foreach (var pluginId in pluginIds)
            {
                try
                {
                    plugins.Add(await GetEntityPluginById(pluginId));
                }
                catch (CodeException)
                {
                    // 跳过未上架的本地插件
                }
            }
            return [.. plugins];
        }
    }

    /**
     * 检查插件所有层级的依赖是否均可用
     * 插件接口返回的依赖信息只包含一层，需要逐层查询下一层依赖
     * @param plugin 插件信息
     * @return 插件所有层级的依赖是否均可用
     */
    private static async Task<bool> AreDependenciesAvailable(EntityPlugin plugin)
    {
        // 已访问的插件ID集合，用于循环依赖防护
        var visited = new HashSet<int> { plugin.Id };
        // 待检查的依赖（去重）
        var pending = plugin.Dependencies.Where(dependency => visited.Add(dependency.Id)).ToList();
        while (pending.Count > 0)
        {
            // 任一依赖已禁用或已删除，插件不可用
            if (pending.Any(dependency => dependency.Status is not 1))
            {
                return false;
            }
            // 批量查询当前层依赖，获取下一层依赖信息
            var dependencies = await GetEntityPluginsByIds([.. pending.Select(dependency => dependency.Id)]);
            var dependencyIds = dependencies.Select(dependency => dependency.Id).ToHashSet();
            // 查询结果缺少依赖，说明依赖已禁用或已删除
            if (pending.Any(dependency => !dependencyIds.Contains(dependency.Id)))
            {
                return false;
            }
            // 收集下一层依赖
            pending = [.. dependencies.SelectMany(dependency => dependency.Dependencies).Where(dependency => visited.Add(dependency.Id))];
        }
        return true;
    }

    /**
     * 禁用指定插件（同时禁用依赖它的插件）
     * @param id 插件ID
     */
    public static async Task DisablePluginById(int id)
    {
        // 获取所有插件状态
        var pluginStates = GetAllPluginStates();
        // 获取所有插件信息
        var plugins = await GetEntityPlugins(pluginStates);
        // 禁用插件
        await DisablePluginById(id, plugins, []);
    }

    /**
     * 递归禁用指定插件：先禁用依赖它的插件，再禁用自身
     * @param id 插件ID
     * @param plugins 所有插件信息
     * @param visited 已访问的插件ID集合，用于循环依赖防护
     */
    private static async Task DisablePluginById(int id, EntityPlugin[] plugins, HashSet<int> visited)
    {
        // 循环依赖防护
        if (!visited.Add(id))
        {
            return;
        }
        // 遍历所有插件，找出依赖当前插件的插件
        // 先禁用这些插件，再禁用当前插件
        foreach (var plugin in plugins)
        {
            // 跳过当前插件自身，避免自依赖导致无限递归
            if (plugin.Id == id)
            {
                continue;
            }
            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var dependency in plugin.Dependencies)
            {
                // 禁用依赖当前插件的插件
                // ReSharper disable once InvertIf
                if (dependency.Id == id)
                {
                    await DisablePluginById(plugin.Id, plugins, visited);
                    break;
                }
            }
        }
        var pluginState = GetPluginStateById(id);
        if (pluginState is null)
        {
            return;
        }
        pluginState.IsEnabled = false;
        InvalidateEnabledStatesCache();
        // 持久化禁用状态
        AddDisabledPluginId(id);
    }

    /**
     * 启用指定插件（同时启用其依赖插件）
     * @param id 插件ID
     */
    public static Task EnablePluginById(int id)
    {
        return EnablePluginById(id, []);
    }

    /**
     * 启用指定插件（同时启用其依赖插件）
     * @param id 插件ID
     * @param visited 已访问的插件ID集合，用于循环依赖防护
     */
    private static async Task EnablePluginById(int id, HashSet<int> visited)
    {
        // 循环依赖防护
        if (!visited.Add(id))
        {
            return;
        }
        var pluginState = GetPluginStateById(id);
        if (pluginState is null)
        {
            return;
        }
        try
        {
            // 先启用当前插件的依赖插件，保证依赖可用
            var plugin = await GetEntityPluginById(id);
            foreach (var dependency in plugin.Dependencies)
            {
                await EnablePluginById(dependency.Id, visited);
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "获取插件依赖失败，跳过依赖启用: {Id}", id);
        }
        pluginState.IsEnabled = true;
        InvalidateEnabledStatesCache();
        // 持久化启用状态
        RemoveDisabledPluginId(id);
    }

    /**
     * 获取所有已安装插件（包含禁用插件）
     * @return 插件状态信息列表
     */
    public static async Task<EntityPluginStatus[]> GetPlugins()
    {
        var states = GetAllPluginStates();
        var plugins = await GetEntityPlugins(states);
        var statuses = new List<EntityPluginStatus>();
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var state in states)
        {
            var pluginId = GetPluginId(state);
            if (pluginId is null)
            {
                continue;
            }
            var matched = false;
            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var plugin in plugins)
            {
                // ReSharper disable once InvertIf
                if (plugin.Id == pluginId.Id)
                {
                    // 检查所有层级依赖是否可用
                    var dependenciesAvailable = await AreDependenciesAvailable(plugin);
                    var status = EntityPluginStatus.Create(plugin, state, dependenciesAvailable);
                    statuses.Add(status);
                    matched = true;
                    break;
                }
            }
            if (!matched)
            {
                // 商店中不存在的本地插件，使用本地元数据展示
                var localPlugin = CreateLocalPluginEntity(pluginId.Id, state);
                statuses.Add(EntityPluginStatus.Create(localPlugin, state, true));
            }
        }
        return [.. statuses];
    }
}

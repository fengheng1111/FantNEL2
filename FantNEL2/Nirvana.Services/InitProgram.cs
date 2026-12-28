using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Configuration;
using Nirvana.Common.Models;
using Nirvana.Common.Utils;
using Nirvana.Main;
using Nirvana.Main.Managers;
using Nirvana.Services.Configuration;
using Nirvana.Services.Models;
using Nirvana.Services.Utils.ViewLogger;
using Serilog;

namespace Nirvana.Services;

/**
 * 控制台启动初始化
 * 依次检查应用与各类资源更新，启动内置 Web 服务并打开浏览器，同时在后台运行心跳、账号预加载与插件更新
 */
public static class InitProgram
{
    /**
     * 初始化并启动服务
     * @param autoOpenBrowser 是否自动打开系统默认浏览器
     * @param cancellationToken 退出信号
     * @return 是否需要继续运行（进入更新流程或更新失败时返回 false）
     */
    public static async Task<bool> RunAsync(bool autoOpenBrowser, CancellationToken cancellationToken)
    {
        // 初始化日志系统
        Logger.LogoInit();

        var arch = RuntimeInformation.ProcessArchitecture.ToString();
        var osDescription = RuntimeInformation.OSDescription;
        Log.Information("[初始化] 操作系统 {SystemName} \"{Arch}\"", osDescription, arch);

        // 检查应用是否需要更新
        if (await CheckAppUpdateAsync())
        {
            return false;
        }

        // 检查UI资源更新
        if (await CheckUiResourceUpdateAsync())
        {
            return false;
        }

        // 检查静态资源更新
        if (await CheckStaticResourceUpdateAsync())
        {
            return false;
        }

        // 启动内置 Web 服务，端口可能在探测后被其他实例抢占，此时更换端口重试
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    WebManager.MainWeb.Start();
                    break;
                }
                catch (Exception ex) when (attempt < 5)
                {
                    Log.Warning(ex, "[初始化] WebServer 端口被占用，更换端口重试");
                    WebManager.RebuildMainWeb();
                }
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] FantNEL2 服务启动失败");
            return false;
        }

        // 页面地址：支持通过 --splash_uri 指定页面地址（如 Vite 开发服务器 http://localhost:5173/）
        var pageUri = CommandTools.GetCommandValue("splash_uri", () => WebConstants.Pages.Index.CreateUri().AbsoluteUri);
        Log.Information("[初始化] 内置服务器: {Main}", WebManager.MainWeb.Uri);
        Log.Information("[初始化] FantNEL2 已启动，请在浏览器中访问: {Url}", pageUri);

        // 自动打开系统默认浏览器
        if (autoOpenBrowser)
        {
            try
            {
                PlatformActions.OpenUrl(pageUri);
            }
            catch (Exception e)
            {
                Log.Warning(e, "[初始化] 自动打开浏览器失败，请手动访问: {Url}", pageUri);
            }
        }

        // 涅槃在线检测
        _ = Task.Run(TickOnline, CancellationToken.None);

        // 提前进行默认登录，增加用户舒适度
        _ = Task.Run(GameAccountManager.GetAccountList, cancellationToken);

        // 自动更新已安装插件（配置开启时后台执行，失败不影响启动）
        _ = Task.Run(PluginsManager.AutoUpdatePlugins, cancellationToken);

        return true;
    }

    /**
     * 涅槃在线检测
     * 约每 60 秒发送一次在线检测请求，连接复用导致的瞬时错误立即重试一次
     * 连续 maxFailCount 次失败后，额外延迟 20 秒再重试
     */
    private static async void TickOnline()
    {
        try
        {
            var flag = 0; // 连续失败次数，请求成功后清零
            const int maxFailCount = 3; // 最大失败次数
            while (true)
            {
                // 连续失败 maxFailCount 次后，延迟 20 秒后重试
                if (flag >= maxFailCount)
                {
                    Log.Error("[在线检测] 连续 {Count} 次失败，20 秒后重试", maxFailCount);
                    // 延迟 20 秒后重试
                    await Task.Delay(1000 * 20);
                }
                // 尝试发送在线检测请求
                try
                {
                    flag++;
                    var heartbeat = new Dictionary<string, string>
                    {
                        { "system", RuntimeInformation.OSDescription },
                        { "arch", RuntimeInformation.ProcessArchitecture.ToString() },
                        { "version", GlobalConfig.Version }
                    };
                    // 连接池可能复用了已被服务端关闭的连接，此类瞬时错误立即重试一次
                    for (var attempt = 0; ; attempt++)
                    {
                        try
                        {
                            await X19Extensions.Nirvana.PostSync("/api/v1/statistics/online/fulcrum/heartbeat", heartbeat);
                            break;
                        }
                        catch (Exception e) when (attempt is 0 && e is HttpRequestException or HttpIOException)
                        {
                            // 首次失败，立即重试
                        }
                    }
                    flag = 0;
                    // 59 秒
                    await Task.Delay(1000 * 59);
                }
                catch (Exception e)
                {
                    Log.Warning(e, "[在线检测] 错误信息: ");
                }
                // 1 + 59 = 60 秒
                await Task.Delay(1000);
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "[在线检测] 出错信息: ");
        }
    }

    /**
     * 检查UI资源是否需要更新
     * @return 更新失败需要中止启动返回 true，否则返回 false
     */
    private static Task<bool> CheckUiResourceUpdateAsync()
    {
        return CheckResourceUpdateAsync("update_ui_false", "/api/v1/fantnel/update/ui.fantnel",
            PathUtil.WebSitePath, "UI资源", false);
    }

    /**
     * 检查静态资源是否需要更新
     * @return 更新失败需要中止启动返回 true，否则返回 false
     */
    private static Task<bool> CheckStaticResourceUpdateAsync()
    {
        return CheckResourceUpdateAsync("update_static_false", "/api/v1/fulcrum/update/static",
            PathUtil.WebSitePath, "静态资源", false);
    }

    /**
     * 检查更新器资源是否需要更新
     * @return 跳过检查或更新失败需要中止启动返回 true，否则返回 false
     */
    private static Task<bool> CheckUpdaterResourceUpdateAsync()
    {
        return CheckResourceUpdateAsync("update_updater_false", "/api/v1/fulcrum/update/update.portable",
            PathUtil.UpdateResourcePath, "更新器资源", true);
    }

    /**
     * 检查并下载资源更新
     * @param command 关闭更新检查的启动参数
     * @param apiPath 资源更新接口
     * @param resourcePath 资源本地目录
     * @param resourceName 资源名称，用于提示与日志
     * @param stopOnSkip 命令跳过检查时是否返回 true 以中止启动流程
     * @return 需要中止启动返回 true（跳过检查且 stopOnSkip 为 true，或更新接口异常），否则返回 false
     */
    private static async Task<bool> CheckResourceUpdateAsync(
        string command,
        string apiPath,
        string resourcePath,
        string resourceName,
        bool stopOnSkip)
    {
        // 根据启动参数关闭对应资源更新检查
        if (CommandTools.ContainsCommand(command))
        {
            Log.Information("[初始化] 关闭{Name}更新检查", resourceName);
            return stopOnSkip;
        }

        var jsonObj = X19Extensions.Nirvana.Get<ApiResponse<EntityResourceUpdate[]>>(apiPath);
        if (jsonObj.Code is not 1 || jsonObj.Data is null)
        {
            Log.Error("[初始化] {Name}更新失败: {Message}", resourceName, jsonObj.Message);
            return true;
        }

        // 下载更新资源
        var data = jsonObj.Data;
        var downloadGroup = new EntityDownloadGroup();
        await EntityResourceUpdate.AutoCheckUpdateAsync(data, resourcePath, downloadGroup, () =>
        {
            Log.Information("[初始化] {Name}更新进度[{Completed}/{Total}]: {Progress:F2}%", resourceName, downloadGroup.CompletedCount, data.Length, downloadGroup.CompletedProgress);
        });

        return false;
    }

    /**
     * 检查应用是否需要更新
     * @return 版本校验通过返回 false；更新失败或已进入更新流程返回 true
     */
    private static async Task<bool> CheckAppUpdateAsync()
    {
        // 根据启动参数关闭更新检查
        if (CommandTools.ContainsCommand("update_false") || Tools.IsDebugVersion())
        {
            Log.Information("[初始化] 关闭应用更新检查");
            return false;
        }

        // 获取最新版本，测试服务器连接是否正常
        try
        {
            Log.Information("[初始化] 应用最新版本 {Version}", NetConfig.GetUpdateConfig().Version);
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] 获取应用最新版本失败，无法连接 \"npyyds.top\"，请检查网络");
            return true;
        }

        // 检查统一版本是否一致
        if (GlobalConfig.Version.Equals(NetConfig.GetUpdateConfig().Version))
        {
            Log.Information("[初始化] 应用版本检验通过 {Version}", GlobalConfig.Version);
            return false;
        }

        // 版本不一致，需要更新
        Log.Information("[初始化] 应用版本检验不通过 {Version}", GlobalConfig.Version);
        // 更新应用
        return await UpdateAsync();
    }

    /**
     * 桌面端更新应用：比对本地文件哈希，仅下载差异文件到暂存目录并启动更新器
     * @return 已进入更新流程返回 true，本地文件无需更新返回 false
     */
    private static async Task<bool> UpdateAsyncDesktop()
    {
        // 获取便携版更新文件列表
        ApiResponse<EntityResourceUpdate[]> jsonObj;
        try
        {
            jsonObj = X19Extensions.Nirvana.Get<ApiResponse<EntityResourceUpdate[]>>("/api/v1/fantnel/update/portable");
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] 获取应用更新列表失败，请检查网络");
            return true;
        }
        if (jsonObj.Code is not 1 || jsonObj.Data is null)
        {
            Log.Error("[初始化] 应用更新失败: {Message}", jsonObj.Message);
            return true;
        }

        // 逐个检测本地文件，本地未修改的文件无需重新下载
        var pendingUpdates = new List<EntityResourceUpdate>();
        foreach (var entityUpdate in jsonObj.Data)
        {
            // 本地文件路径
            var localPath = Path.Combine(AppContext.BaseDirectory, entityUpdate.FileBasePath);
            // 本地文件存在且 SHA256 一致，说明未修改，无需更新
            if (File.Exists(localPath))
            {
                // 计算本地文件 SHA256 值
                var localSha256 = await Tools.ComputeSha256Async(localPath);
                if (localSha256.Equals(entityUpdate.Sha256))
                {
                    continue;
                }
            }
            pendingUpdates.Add(entityUpdate);
        }

        // 本地文件全部与远端一致，无需更新，继续启动
        if (pendingUpdates.Count is 0)
        {
            Log.Information("[初始化] 本地文件与远端一致，无需更新");
            return false;
        }

        Log.Information("[初始化] 需要更新 {Count}/{Total} 个文件", pendingUpdates.Count, jsonObj.Data.Length);

        // 检测更新器资源是否需要更新
        if (await CheckUpdaterResourceUpdateAsync())
        {
            return true;
        }

        // 下载更新资源到暂存目录，避免覆盖正在运行的程序文件
        var downloadGroup = new EntityDownloadGroup();
        try
        {
            await EntityResourceUpdate.AutoCheckUpdateAsync([.. pendingUpdates], PathUtil.PortableUpdatePath, downloadGroup, () =>
            {
                Log.Information("[初始化] 应用更新进度[{Completed}/{Total}]: {Progress:F2}%", downloadGroup.CompletedCount, pendingUpdates.Count, downloadGroup.CompletedProgress);
            });
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] 下载应用更新资源失败，请检查网络");
            return true;
        }

        // 写入更新清单，供更新器校验暂存文件，仅包含需要更新的文件
        try
        {
            Directory.CreateDirectory(PathUtil.UpdatePath);
            await File.WriteAllTextAsync(PathUtil.PortableUpdateManifestPath, JsonSerializer.Serialize(pendingUpdates));
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] 写入更新清单失败，请尝试手动更新");
            return true;
        }

        // 打开更新器：更新器资源由服务器下发，文件名沿用 Fulcrum.Desktop.Update.dll
        var updaterPath = Path.Combine(PathUtil.UpdateResourcePath, "Fulcrum.Desktop.Update.dll");
        if (!File.Exists(updaterPath))
        {
            Log.Error("[初始化] 未找到更新器，请尝试手动更新: {Path}", updaterPath);
            return true;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            // 使用 ShellExecute 让主程序按桌面应用方式启动
            UseShellExecute = true,
            WorkingDirectory = PathUtil.UpdateResourcePath,
            CreateNoWindow = true
        };
        // dotnet 的第一个参数为更新器 DLL 路径
        startInfo.ArgumentList.Add(updaterPath);
        // 传递主程序进程与应用目录，更新器等待主程序退出后再覆盖文件
        startInfo.ArgumentList.Add("--pid");
        startInfo.ArgumentList.Add(Environment.ProcessId.ToString());
        startInfo.ArgumentList.Add("--source");
        startInfo.ArgumentList.Add(PathUtil.PortableUpdatePath);
        startInfo.ArgumentList.Add("--manifest");
        startInfo.ArgumentList.Add(PathUtil.PortableUpdateManifestPath);
        startInfo.ArgumentList.Add("--target");
        startInfo.ArgumentList.Add(AppContext.BaseDirectory);
        // 更新器通过 dotnet 启动主程序 DLL
        startInfo.ArgumentList.Add("--app-path");
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "FantNEL2.Desktop.dll"));

        try
        {
            Log.Information("[初始化] 正在启动更新器...");
            Process.Start(startInfo);
            Log.Information("[初始化] 已启动更新器: {Path}", updaterPath);
        }
        catch (Exception e)
        {
            Log.Error(e, "[初始化] 启动更新器失败，请尝试手动更新");
            return true;
        }

        Environment.Exit(0);
        return true;
    }

    /**
     * 应用更新入口
     * @return 已进入更新流程返回 true，本地文件无需更新返回 false
     */
    private static Task<bool> UpdateAsync()
    {
        // 桌面端更新应用
        return UpdateAsyncDesktop();
    }

}

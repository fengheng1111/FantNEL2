using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Main;
using Nirvana.Main.Managers;
using Nirvana.Services;
using Serilog;

namespace FantNEL2.Desktop;

/**
 * 控制台宿主入口：注册平台钩子，启动 EmbedIO 并在系统默认浏览器中打开操作页面
 */
public static class Program
{

    /**
     * 是否已执行退出清理
     */
    private static bool _cleaned;

    /**
     * SIGTERM 信号注册
     */
    private static PosixSignalRegistration? _sigterm;

    /**
     * 应用入口：注册打开网页钩子并启动控制台服务
     * @param args 启动参数，支持 --no-open 禁用自动打开浏览器
     * @return 进程退出码
     */
    public static async Task<int> Main(string[] args)
    {
        PlatformActions.SetOpenUrl(OpenInBrowser);

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Cleanup();
        if (!OperatingSystem.IsWindows())
        {
            try
            {
                _sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
                {
                    ctx.Cancel = true;
                    cts.Cancel();
                });
            }
            catch (Exception e)
            {
                Log.Warning(e, "[启动器] 注册 SIGTERM 处理失败");
            }
        }

        try
        {
            var autoOpen = !HasFlag(args, "--no-open");
            var started = await InitProgram.RunAsync(autoOpen, cts.Token);
            if (!started)
            {
                Cleanup();
                return 0;
            }

            // 等待退出信号（Ctrl+C / SIGTERM / 进程退出）
            try
            {
                await Task.Delay(Timeout.Infinite, cts.Token);
            }
            catch (OperationCanceledException)
            {
                // 正常退出流程
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "[启动器] 启动失败");
            Cleanup();
            return 1;
        }

        Cleanup();
        _sigterm?.Dispose();
        return 0;
    }

    /**
     * 退出清理：关闭所有运行中的代理服务
     */
    private static void Cleanup()
    {
        if (_cleaned)
        {
            return;
        }
        _cleaned = true;
        try
        {
            Log.Information("[启动器] 正在关闭运行中的代理服务");
            LauncherServiceManager.EndAllProxyServicesAsync().GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Log.Error(e, "[启动器] 关闭代理服务失败");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    /**
     * 判断启动参数是否存在指定标志
     * @param args 启动参数
     * @param flag 标志名称
     * @return 是否存在
     */
    private static bool HasFlag(string[] args, string flag)
    {
        return Array.Exists(args, arg => arg.Equals(flag, StringComparison.OrdinalIgnoreCase));
    }

    /**
     * 使用系统默认浏览器打开指定网页
     * @param url 网页地址
     */
    private static void OpenInBrowser(string url)
    {
        try
        {
            ProcessStartInfo startInfo;
            if (OperatingSystem.IsWindows())
            {
                startInfo = new ProcessStartInfo(url)
                {
                    UseShellExecute = true
                };
            }
            else if (OperatingSystem.IsMacOS())
            {
                startInfo = new ProcessStartInfo("open")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                startInfo.ArgumentList.Add(url);
            }
            else
            {
                startInfo = new ProcessStartInfo("xdg-open")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                startInfo.ArgumentList.Add(url);
            }
            Process.Start(startInfo);
        }
        catch (Exception e)
        {
            Log.Warning(e, "[启动器] 打开系统浏览器失败，请手动访问: {Url}", url);
        }
    }

}

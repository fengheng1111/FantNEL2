using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using EmbedIO;
using Serilog;
using Nirvana.Common.Configuration;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Services.Controller;

namespace Nirvana.Services;

/**
 * 内置 Web 服务器管理，负责路由注册、启动与端口冲突时的重建
 */
public class WebManager
{
    /**
     * 服务器基础地址
     */
    public readonly Uri Uri;

    /**
     * 服务器实例
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public readonly WebServer WebServer;

    /**
     * 静态文件目录
     */
    private readonly string? _staticDir;

    /**
     * 路由注册委托，接收 WebServer 后注册各页面与 API 路由
     */
    private readonly Action<WebServer> _webApiModuleFactory;

    /**
     * 主服务器端口探测的起始端口，探测成功后顺延到下一个端口
     */
    private static int _nextStartPort = 13521;

    /**
     * 全局主 Web 服务器实例，类型初始化时创建
     */
    public static WebManager MainWeb { get; private set; } = CreateMainWeb();

    /**
     * 创建主 Web 服务器，探测可用端口并注册全部页面与 API 路由
     * @return 新的主 Web 服务器实例
     * @throws InvalidOperationException 没有可用本地端口时抛出
     */
    private static WebManager CreateMainWeb()
    {
        var port = Tools.GetUnusedPort(_nextStartPort, [IPAddress.Loopback, IPAddress.IPv6Loopback]);
        if (port < 0)
        {
            throw new InvalidOperationException("没有可用的本地端口");
        }
        _nextStartPort = port + 1;
        return new WebManager(port, webServer =>
    {
        // 获取主题信息
        webServer.WithAction(WebConstants.Pages.Theme.LocalPath, HttpVerbs.Get, ThemeController.GetTheme);
        // 设置主题
        webServer.WithAction(WebConstants.Pages.Theme.LocalPath, HttpVerbs.Put, ThemeController.SetTheme);
        // 获取主信息
        webServer.WithAction(WebConstants.Pages.MainConfig.LocalPath, HttpVerbs.Get, IndexController.GetMainConfig);
        // 打开指定网页
        webServer.WithAction(WebConstants.Pages.OpenHref.LocalPath, HttpVerbs.Post, IndexController.OpenHref);
        // 获取所有主队列任务
        webServer.WithAction(WebConstants.Pages.MainQueueTasks.LocalPath, HttpVerbs.Get, MainController.GetMainQueueTasks);
        // 暂停指定主队列任务
        webServer.WithAction(WebConstants.Pages.MainQueueTaskPause.LocalPath, HttpVerbs.Post, MainController.PauseMainQueueTask);
        // 继续指定主队列任务
        webServer.WithAction(WebConstants.Pages.MainQueueTaskContinue.LocalPath, HttpVerbs.Post, MainController.ContinueMainQueueTask);
        // 取消指定主队列任务
        webServer.WithAction(WebConstants.Pages.MainQueueTaskStop.LocalPath, HttpVerbs.Post, MainController.StopMainQueueTask);

        // 登录涅槃账号
        webServer.WithAction(WebConstants.Pages.Nirvana.LocalPath, HttpVerbs.Post, NirvanaController.Login);
        // 获取涅槃账号登录信息
        webServer.WithAction(WebConstants.Pages.Nirvana.LocalPath, HttpVerbs.Get, NirvanaController.LoginInfo);

        // 设置为优先游戏账号
        webServer.WithAction(WebConstants.Pages.GameAccountSetPrimary.LocalPath, HttpVerbs.Get, GameAccountController.SetPrimaryGameAccount);
        // 随机登录游戏账号（Nac4399 账号池）
        webServer.WithAction(WebConstants.Pages.GameAccountRandomLogin.LocalPath, HttpVerbs.Post, GameAccountController.RandomLoginGameAccount);
        // 发送短信验证码（网易手机号登录）
        webServer.WithAction(WebConstants.Pages.GameAccountSmsCode.LocalPath, HttpVerbs.Post, GameAccountController.SendSmsCode);
        // 设置游戏账号字段隐藏状态
        webServer.WithAction(WebConstants.Pages.GameAccountHide.LocalPath, HttpVerbs.Post, GameAccountController.SetGameAccountHide);
        // 登录游戏账号
        webServer.WithAction(WebConstants.Pages.GameAccountLogin.LocalPath, HttpVerbs.Post, GameAccountController.LoginGameAccount);
        // 获取当前待处理的安全验证
        webServer.WithAction(WebConstants.Pages.SecurityVerifyCurrent.LocalPath, HttpVerbs.Get, SecurityVerifyController.GetCurrent);
        // 确认安全验证完成
        webServer.WithAction(WebConstants.Pages.SecurityVerifyConfirm.LocalPath, HttpVerbs.Post, SecurityVerifyController.Confirm);
        // 取消安全验证
        webServer.WithAction(WebConstants.Pages.SecurityVerifyCancel.LocalPath, HttpVerbs.Post, SecurityVerifyController.Cancel);
        // 获取已登录账号列表
        webServer.WithAction(WebConstants.Pages.GameAccountLogin.LocalPath, HttpVerbs.Get, GameAccountController.GetLoginGameAccountList);
        // 获取游戏账号列表
        webServer.WithAction(WebConstants.Pages.GameAccountList.LocalPath, HttpVerbs.Get, GameAccountController.GetGameAccountList);
        // 保存游戏账号
        webServer.WithAction(WebConstants.Pages.GameAccountList.LocalPath, HttpVerbs.Post, GameAccountController.SaveGameAccount);
        // 更新游戏账号
        webServer.WithAction(WebConstants.Pages.GameAccountList.LocalPath, HttpVerbs.Put, GameAccountController.UpdateGameAccount);
        // 删除游戏账号
        webServer.WithAction(WebConstants.Pages.GameAccountId.LocalPath, HttpVerbs.Delete, GameAccountController.DeleteGameAccount);
        // 获取验证码ID
        webServer.WithAction(WebConstants.Pages.Captcha4399Id.LocalPath, HttpVerbs.Get, CaptchaController.GetCaptcha4399Id);
        // 获取验证码
        webServer.WithAction(WebConstants.Pages.Captcha4399.LocalPath, HttpVerbs.Get, CaptchaController.GetCaptcha4399);
        // 刷新验证码
        webServer.WithAction(WebConstants.Pages.Captcha4399Refresh.LocalPath, HttpVerbs.Post, CaptchaController.RefreshCaptcha4399);
        // 获取验证码识别结果
        webServer.WithAction(WebConstants.Pages.Captcha4399Content.LocalPath, HttpVerbs.Get, CaptchaController.GetCaptcha4399Content);

        // 搜索网络服务器
        webServer.WithAction(WebConstants.Pages.NetServerSearch.LocalPath, HttpVerbs.Post, NetServerController.SearchNetServer);
        // 获取网络服务器详情
        webServer.WithAction(WebConstants.Pages.NetServerDetail.LocalPath, HttpVerbs.Get, NetServerController.GetNetServerDetail);
        // 创建网络服务器角色
        webServer.WithAction(WebConstants.Pages.NetServerRoleList.LocalPath, HttpVerbs.Post, NetServerController.CreateNetServerCharacter);
        // 获取网络服务器角色列表
        webServer.WithAction(WebConstants.Pages.NetServerRoleList.LocalPath, HttpVerbs.Get, NetServerController.GetNetServerRoleList);
        // 启动网络服务器代理
        webServer.WithAction(WebConstants.Pages.NetServerStartProxy.LocalPath, HttpVerbs.Post, NetServerController.StartNetServerProxy);
        // 获取网络服务器多开角色列表
        webServer.WithAction(WebConstants.Pages.NetServerMultiRoles.LocalPath, HttpVerbs.Get, NetServerController.GetNetServerMultiRoles);
        // 批量启动网络服务器代理
        webServer.WithAction(WebConstants.Pages.NetServerMultiStartProxy.LocalPath, HttpVerbs.Post, NetServerController.StartNetServerMultiProxy);
        // 获取网络服务器代理列表
        webServer.WithAction(WebConstants.Pages.NetServerProxyList.LocalPath, HttpVerbs.Get, NetServerController.GetNetServerProxyList);
        // 关闭网络服务器服务
        webServer.WithAction(WebConstants.Pages.NetServerEnd.LocalPath, HttpVerbs.Get, NetServerController.EndNetServerGame);
        // 搜索租赁服务器
        webServer.WithAction(WebConstants.Pages.RentalServerSearch.LocalPath, HttpVerbs.Post, RentalServerController.SearchRentalServer);
        // 获取租赁服务器详情
        webServer.WithAction(WebConstants.Pages.RentalServerDetail.LocalPath, HttpVerbs.Get, RentalServerController.GetRentalServerDetail);
        // 预取租赁服务器地址与线路
        webServer.WithAction(WebConstants.Pages.RentalServerAddress.LocalPath, HttpVerbs.Post, RentalServerController.GetRentalServerAddress);
        // 获取租赁服务器角色列表
        webServer.WithAction(WebConstants.Pages.RentalServerRoleList.LocalPath, HttpVerbs.Get, RentalServerController.GetRentalServerPlayers);
        // 创建租赁服务器角色
        webServer.WithAction(WebConstants.Pages.RentalServerRoleList.LocalPath, HttpVerbs.Post, RentalServerController.CreateRentalServerPlayer);
        // 启动租赁服务器代理
        webServer.WithAction(WebConstants.Pages.RentalServerStartProxy.LocalPath, HttpVerbs.Post, RentalServerController.StartRentalServerProxy);
        // 获取租赁服务器多开角色列表
        webServer.WithAction(WebConstants.Pages.RentalServerMultiRoles.LocalPath, HttpVerbs.Get, RentalServerController.GetRentalServerMultiRoles);
        // 批量启动租赁服务器代理
        webServer.WithAction(WebConstants.Pages.RentalServerMultiStartProxy.LocalPath, HttpVerbs.Post, RentalServerController.StartRentalServerMultiProxy);
        // 获取租赁服务器列表
        webServer.WithAction(WebConstants.Pages.RentalServerList.LocalPath, HttpVerbs.Get, RentalServerController.GetRentalServerList);

        // 获取网络服务器列表
        webServer.WithAction(WebConstants.Pages.NetServerList.LocalPath, HttpVerbs.Get, NetServerController.GetNetServerList);

        // 获取游玩收藏列表
        webServer.WithAction(WebConstants.Pages.Favorites.LocalPath, HttpVerbs.Get, FavoriteController.GetFavorites);
        // 添加或更新游玩收藏
        webServer.WithAction(WebConstants.Pages.Favorites.LocalPath, HttpVerbs.Post, FavoriteController.AddFavorite);
        // 取消游玩收藏
        webServer.WithAction(WebConstants.Pages.FavoriteRemove.LocalPath, HttpVerbs.Delete, FavoriteController.RemoveFavorite);

        // 获取系统配置列表
        webServer.WithAction(WebConstants.Pages.SysConfig.LocalPath, HttpVerbs.Get, SysConfigController.GetConfig);
        // 设置系统配置列表
        webServer.WithAction(WebConstants.Pages.SysConfig.LocalPath, HttpVerbs.Post, SysConfigController.SetConfig);
        // 获取日志内容
        webServer.WithAction(WebConstants.Pages.SysLogs.LocalPath, HttpVerbs.Get, SysConfigController.SysLogs);
        // 清空日志内容
        webServer.WithAction(WebConstants.Pages.SysLogs.LocalPath, HttpVerbs.Delete, SysConfigController.SysLogsClear);
        // 获取主题名称
        webServer.WithAction(WebConstants.Pages.SysTheme.LocalPath, HttpVerbs.Get, SysConfigController.GetThemeName);

        // 安装指定插件
        webServer.WithAction(WebConstants.Pages.SysPluginInstall.LocalPath, HttpVerbs.Get, SysPluginController.InstallPlugin);
        // 卸载指定插件
        webServer.WithAction(WebConstants.Pages.SysPluginUninstall.LocalPath, HttpVerbs.Get, SysPluginController.UninstallPlugin);
        // 禁用指定插件
        webServer.WithAction(WebConstants.Pages.SysPluginDisable.LocalPath, HttpVerbs.Get, SysPluginController.DisablePlugin);
        // 启用指定插件
        webServer.WithAction(WebConstants.Pages.SysPluginEnable.LocalPath, HttpVerbs.Get, SysPluginController.EnablePlugin);
        // 获取可安装插件列表
        webServer.WithAction(WebConstants.Pages.SysAvailablePluginsList.LocalPath, HttpVerbs.Get, SysPluginController.GetAvailablePluginList);
        // 获取指定插件信息
        webServer.WithAction(WebConstants.Pages.SysPluginInfo.LocalPath, HttpVerbs.Get, SysPluginController.GetPluginInfo);
        // 获取已安装插件列表
        webServer.WithAction(WebConstants.Pages.SysPlugins.LocalPath, HttpVerbs.Get, SysPluginController.GetPluginList);

    }, PathUtil.WebSitePath);
    }

    /**
     * 端口在探测到绑定之间被其他实例抢占时，更换端口重建主服务器
     */
    public static void RebuildMainWeb()
    {
        try
        {
            MainWeb.WebServer.Dispose();
        }
        catch
        {
            // 忽略释放异常
        }
        MainWeb = CreateMainWeb();
    }

    /**
     * 构造函数
     * @param webApiModuleFactory 路由注册委托，用于向 WebServer 注册路由
     * @param staticDir 静态文件目录
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public WebManager(Action<WebServer> webApiModuleFactory, string? staticDir) : this(Tools.GetUnusedPort(13521, [IPAddress.Loopback, IPAddress.IPv6Loopback]), webApiModuleFactory, staticDir)
    {

    }

    /**
     * 构造函数
     * @param port 服务器端口
     * @param webApiModuleFactory 路由注册委托，用于向 WebServer 注册路由
     * @param staticDir 静态文件目录
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public WebManager(int port, Action<WebServer> webApiModuleFactory, string? staticDir) : this(new Uri($"http://localhost:{port}"), webApiModuleFactory, staticDir)
    {

    }

    /**
     * 构造函数
     * @param uri 创建的服务器地址
     * @param webApiModuleFactory 路由注册委托，用于向 WebServer 注册路由
     * @param staticDir 静态文件目录
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public WebManager(Uri uri, Action<WebServer> webApiModuleFactory, string? staticDir)
    {
        Uri = uri;
        _staticDir = staticDir;
        _webApiModuleFactory = webApiModuleFactory;
        WebServer = new WebServer(options =>
        {
            options.WithUrlPrefix(uri.AbsoluteUri);
            options.WithMode(HttpListenerMode.EmbedIO);
        });
        WebServer.OnUnhandledException = HandleUnhandledException;
        GlobalConfig.MainWebUri = uri;
    }

    /**
     * 处理未捕获异常：将业务异常（CodeException）以及请求超时、连接失败等网络异常转为业务响应（HTTP 200 + {code,message,data}）返回，
     * 其余异常保持 EmbedIO 默认的 500 HTML 响应
     */
    private static async Task HandleUnhandledException(IHttpContext ctx, Exception exception)
    {
        Log.Error(exception, "[WebServer] 请求处理异常");
        for (var ex = exception; ex is not null; ex = ex.InnerException)
        {
            var codeException = ex switch
            {
                // 业务异常（CodeException）
                CodeException exception1 => exception1,
                // 请求超时（转为业务错误返回前端）| 连接失败（拒绝连接、DNS 失败等）
                TaskCanceledException or HttpRequestException => ErrorCodes.NetworkTimeout.ThrowException(),
                _ => null
            };
            // 非业务异常，继续处理下一个异常
            if (codeException is null)
            {
                continue;
            }
            // EmbedIO 调用处理器前已将响应置为 500，需改回 200 才能让前端 axios 正常接收业务响应
            ctx.Response.StatusCode = 200;
            ctx.Response.StatusDescription = "OK";
            var response = JsonSerializer.Serialize(codeException.Response);
            await ctx.SendStringAsync(response, MimeType.Json, Encoding.UTF8);
            return;
        }
        await ExceptionHandler.HtmlResponse(ctx, exception);
    }

    /**
     * 注册路由与静态文件目录并启动服务器
     * 端口绑定失败时同步抛出异常，便于调用方更换端口重试
     */
    public void Start()
    {
        _webApiModuleFactory(WebServer);
        if (!string.IsNullOrWhiteSpace(_staticDir))
        {
            Directory.CreateDirectory(_staticDir);
            WebServer.WithStaticFolder("/", _staticDir, true);
        }
        // Start() 内部会把 RunAsync 的异常吞掉只记日志，端口绑定失败时无法感知；
        // 改用 RunAsync 并同步检查立即进入的 Faulted 状态，把绑定异常抛给调用方换端口重试
        var task = WebServer.RunAsync();
        if (task.IsFaulted || task.IsCanceled)
        {
            task.GetAwaiter().GetResult();
        }
        _ = task.ContinueWith(t =>
        {
            Log.Error(t.Exception?.GetBaseException(), "[WebServer] 服务异常退出");
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    /**
     * 基于主服务器地址创建 URI
     * @param path 路径
     * @return 完整 URI
     */
    public static Uri CreateUri(string path)
    {
        var uri = new Uri(MainWeb.Uri, path);
        return uri;
    }

}

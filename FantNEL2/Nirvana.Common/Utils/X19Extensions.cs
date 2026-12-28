using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Configuration;
using Nirvana.Common.Models;

namespace Nirvana.Common.Utils;

/**
 * X19 及第三方服务的 HTTP 请求客户端
 * 提供同步/异步的 Get、Post 请求方法与请求信息（请求头、内容）扩展
 */
public class X19Extensions
{
    /**
     * 更新服务，同时用于拉取服务器列表发布配置
     */
    public static readonly X19Extensions Update = new("https://x19.update.netease.com", x =>
    {
        x._headers.Add("User-Agent", "WPFLauncher/" + X19.GetLatestVersion(x));
    });

    /**
     * X19 API 网关
     * 地址取自发布配置 ApiGatewayUrl，通常为 https://x19apigatewayobt.nie.netease.com
     */
    public static readonly X19Extensions Gateway = CreateByRelease("ApiGatewayUrl");

    /**
     * X19 核心服务
     * 地址取自发布配置 CoreServerUrl，通常为 https://x19obtcore.nie.netease.com:8443
     */
    public static readonly X19Extensions Core = CreateByRelease("CoreServerUrl");

    /**
     * 网易 SDK 服务
     * 地址取自发布配置 MgbSdkUrl，通常为 https://mgbsdk.matrix.netease.com
     */
    public static readonly X19Extensions MgbSdk = CreateByRelease("MgbSdkUrl");

    /**
     * 内部查询服务，用于获取设备出口 IP
     */
    public static readonly X19Extensions InternalQuery = new("https://nstool.netease.com");

    /**
     * BMCLAPI 镜像，提供 Minecraft 版本与资源下载
     */
    public static readonly X19Extensions Bmcl = new("https://bmclapi2.bangbang93.com");

    /**
     * Mojang 官方版本清单服务
     */
    public static readonly X19Extensions Mojang = new("https://piston-meta.mojang.com");

    /**
     * 华为云镜像
     */
    public static readonly X19Extensions HuaweiCloud = new("https://mirrors.huaweicloud.com");

    /**
     * 清华大学 TUNA 镜像
     */
    public static readonly X19Extensions TsIngHua = new("https://mirrors.tuna.tsinghua.edu.cn");

    /**
     * 南京大学镜像
     */
    public static readonly X19Extensions Nju = new("https://mirror.nju.edu.cn");

    /**
     * Azul Zulu JDK 下载接口
     */
    public static readonly X19Extensions Azul = new("https://api.azul.com");

    /**
     * CurseForge API，请求附带启动器版本标识
     */
    public static readonly X19Extensions CurseForge = new("https://api.curseforge.com/", x =>
    {
        x._headers.Add("User-Agent", "FantNEL2/" + GlobalConfig.Version);
    });

    /**
     * CurseForge 镜像站，请求附带启动器版本标识
     */
    public static readonly X19Extensions CurseForgeMirror = new("https://mod.mcimirror.top/curseforge/", x =>
    {
        x._headers.Add("User-Agent", "FantNEL2/" + GlobalConfig.Version);
    });

    /**
     * Modrinth API，请求附带启动器版本标识
     */
    public static readonly X19Extensions Modrinth = new("https://api.modrinth.com/", x =>
    {
        x._headers.Add("User-Agent", "FantNEL2/" + GlobalConfig.Version);
    });

    /**
     * Modrinth 镜像站，请求附带启动器版本标识
     */
    public static readonly X19Extensions ModrinthMirror = new("https://mod.mcimirror.top/modrinth/", x =>
    {
        x._headers.Add("User-Agent", "FantNEL2/" + GlobalConfig.Version);
    });

    /**
     * 涅槃账号服务，请求头附带启动器版本、系统描述与进程架构
     */
    public static readonly X19Extensions Nirvana = new("http://110.42.70.32:13423/api", x =>
    {
        x._headers.Add("User-Agent", "FantNEL2/" + GlobalConfig.Version + "/" + RuntimeInformation.OSDescription + "/" + RuntimeInformation.ProcessArchitecture);
    }, handler: new SocketsHttpHandler
    {
        // 在线检测心跳间隔为 60 秒，连接池空闲时间必须小于该值，否则会复用已被服务端关闭的连接
        PooledConnectionIdleTimeout = TimeSpan.FromSeconds(20)
    });

    /**
     * 4399 登录服务
     */
    public static readonly X19Extensions Pt4399 = new("https://ptlogin.4399.com", x =>
    {
        x._headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/60.0.3729.169 Safari/537.36");
    });

    /**
     * 网易 163 账号服务
     */
    public static readonly X19Extensions Service163 = new("https://service.mkey.163.com");

    /**
     * 服务器列表发布地址
     * /serverlist/release.json
     */
    private static JsonObject? _serverlistRelease;

    /**
     * 根据名称从服务器列表发布配置中获取基础地址
     * 发布配置地址为 https://x19.update.netease.com/serverlist/release.json
     * @param name 发布配置中的键名，如 ApiGatewayUrl
     * @return 对应服务的基础地址
     */
    private static Uri GetBaseUriByRelease(string name)
    {
        _serverlistRelease ??= Update.Get<JsonObject>("serverlist/release.json");
        var value = _serverlistRelease[name];
        ArgumentNullException.ThrowIfNull(value);
        return new Uri(value.ToString());
    }

    /**
     * 从服务器列表发布配置读取地址并创建实例，请求头使用盒子版本号
     * @param name 发布配置中的键名
     * @return 请求实例
     */
    private static X19Extensions CreateByRelease(string name)
    {
        var baseUri = GetBaseUriByRelease(name);
        return new X19Extensions(baseUri, x =>
        {
            x._headers.Add("User-Agent", "WPFLauncher/" + X19.GetLatestVersion());
        });
    }

    /**
     * 基础 URL
     */
    private readonly Uri _baseUri;

    /**
     * 默认请求头
     */
    private readonly Dictionary<string, string> _headers = new();

    /**
     * 全局请求信息操作回调，每次创建请求时都会调用
     */
    private Action<EntityX19Action>? _onAction;

    /**
     * 请求失败重试处理器，返回 true 时重新发送本次请求，单次请求最多重试一次
     */
    private Func<EntityX19Action, Task<bool>>? _retryHandler;

    /**
     * 创建请求客户端
     * @param baseUri 基础 URL
     * @param onAction 初始化操作，用于为本实例添加默认请求头
     * @param onHeaderAction 全局请求信息操作回调，每次创建请求时都会调用
     * @param handler 自定义 HTTP 消息处理器，为空时使用默认处理器
     */
    private X19Extensions(Uri baseUri, Action<X19Extensions>? onAction = null, Action<EntityX19Action>? onHeaderAction = null, HttpMessageHandler? handler = null)
    {
        _baseUri = baseUri;
        _onAction = onHeaderAction;
        _httpClient = handler is null ? new HttpClient() : new HttpClient(handler);
        onAction?.Invoke(this);
    }

    /**
     * 创建请求客户端
     * @param baseUri 基础 URL 字符串
     * @param onAction 初始化操作，用于为本实例添加默认请求头
     * @param onHeaderAction 全局请求信息操作回调，每次创建请求时都会调用
     * @param handler 自定义 HTTP 消息处理器，为空时使用默认处理器
     */
    private X19Extensions(string baseUri, Action<X19Extensions>? onAction = null, Action<EntityX19Action>? onHeaderAction = null, HttpMessageHandler? handler = null) : this(new Uri(baseUri), onAction, onHeaderAction, handler)
    {

    }

    /**
     * 请求客户端
     */
    private readonly HttpClient _httpClient;

    /**
     * Get 请求，异步解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @param timeout 超时时间，默认 24 秒
     * @return 响应结果
     * @throws InvalidOperationException 解析失败
     */
    public async Task<T> GetSync<T>([StringSyntax("Uri")] string url, TimeSpan? timeout = null)
    {
        var result = await SendSync<T>(url, HttpMethod.Get, null, null, timeout);
        return result;
    }

    /**
     * Get 请求，异步解析字符串
     * @param url 请求 URL
     * @param timeout 超时时间，默认 24 秒
     * @return 响应结果
     */
    public async Task<string> GetSync([StringSyntax("Uri")] string url, TimeSpan? timeout = null)
    {
        var result = await SendSync(url, HttpMethod.Get, null, null, timeout);
        return result;
    }

    /**
     * Post 请求，异步解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @param content 请求内容
     * @param contentType 请求内容类型
     * @return 响应结果
     * @throws InvalidOperationException 解析失败
     */
    public async Task<T> SendPostSync<T>([StringSyntax("Uri")] string url, string content, string contentType = MediaTypeNames.Application.Json)
    {
        return await SendSync<T>(url, HttpMethod.Post, httpRequestMessage =>
        {
            httpRequestMessage.Content = new StringContent(content, Encoding.UTF8, contentType);
        }, onAction =>
        {
            onAction.Content = content;
        });
    }

    /**
     * Post 请求，发送字节数组并异步解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @param content 请求内容
     * @return 响应结果
     * @throws InvalidOperationException 解析失败
     */
    public async Task<T> PostSync<T>([StringSyntax("Uri")] string url, byte[] content)
    {
        return await SendSync<T>(url, HttpMethod.Post, httpRequestMessage =>
        {
            httpRequestMessage.Content = new ByteArrayContent(content);
        }, _ =>
        {

        });
    }

    /**
      * Post 请求，异步解析字符串
      * @param url 请求 URL
      * @param content 请求内容
      * @param contentType 请求内容类型
      * @return 响应结果
      */
    private async Task<string> SendPostSync([StringSyntax("Uri")] string url, string content, string contentType = MediaTypeNames.Application.Json)
    {
        var result = await SendSync(url, HttpMethod.Post, httpRequestMessage =>
        {
            httpRequestMessage.Content = new StringContent(content, Encoding.UTF8, contentType);
        }, onAction =>
        {
            onAction.Content = content;
        });
        return result;
    }

    /**
     * Post 请求，发送字节数组并返回响应字节数组
     * @param url 请求 URL
     * @param content 请求内容
     * @return 响应结果
     */
    private async Task<byte[]> SendBytesPostSyncBytes([StringSyntax("Uri")] string url, byte[] content)
    {
        var (result, _) = await BytesPostBytesSyncWithAction(url, content);
        return result;
    }

    /**
     * Post 请求，返回响应内容和本次请求信息
     * 用于需要自行解析响应的场景（如加密响应），后续可读取请求头中的账号ID等信息
     * @param url 请求 URL
     * @param content 请求内容
     * @param signContent 参与 Token 签名的明文内容（加密请求体传入加密前的明文）
     * @param onAction 本次请求的附加操作（如附加请求头），避免修改全局请求操作影响其他请求
     * @return 响应结果 和 请求信息
     */
    public async Task<(byte[] Content, EntityX19Action Action)> BytesPostBytesSyncWithAction([StringSyntax("Uri")] string url, byte[] content, string signContent = "", Action<EntityX19Action>? onAction = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var (httpContent, action) = await SendSyncBase(url, HttpMethod.Post, httpRequestMessage =>
        {
            httpRequestMessage.Content = new ByteArrayContent(content);
            // 显式声明二进制内容类型，避免服务端按表单解析密文而报“参数为空”
            httpRequestMessage.Content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Octet);
        }, action =>
        {
            // user-token 按加密前的明文签名，二进制密文无法直接参与签名
            action.Content = signContent;
            onAction?.Invoke(action);
        });
        var result = await httpContent.ReadAsByteArrayAsync();
        return (result, action);
    }

    /**
    * Get 请求，异步解析 字节数组
    * @param url 请求 URL
    * @return 响应结果
    */
    private async Task<byte[]> GetBytesAsync(string url)
    {
        var result = await SendSyncB(url, HttpMethod.Get, _ =>
        {

        }, _ =>
        {

        });
        return result;
    }

    /**
    * Get 请求，同步解析 字节数组
    * @param url 请求 URL
    * @return 响应结果
    */
    public byte[] GetBytes(string url)
    {
        return GetBytesAsync(url).GetAwaiter().GetResult();
    }

    /**
     * Post 请求，异步解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @param content 请求内容
     * @return 响应结果
     */
    public async Task<T> PostSync<T>([StringSyntax("Uri")] string url, object? content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return await SendPostSync<T>(url, JsonSerializer.Serialize(content, content.GetType()));
    }

    /**
     * Post 请求，异步解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @param content 请求内容
     * @return 响应结果
     */
    public async Task<T> PostSync<T>([StringSyntax("Uri")] string url, string? content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return await SendPostSync<T>(url, content);
    }

    /**
     * Post 请求，不进行解析
     * @param url 请求 URL
     * @param content 请求内容
     */
    public async Task<string> PostSync([StringSyntax("Uri")] string url, object? content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return await PostSync(url, JsonSerializer.Serialize(content, content.GetType()));
    }

    /**
     * Post 请求，不进行解析
     * @param url 请求 URL
     * @param content 请求内容
     */
    public async Task<string> PostSync([StringSyntax("Uri")] string url, string? content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return await SendPostSync(url, content);
    }

    /**
     * Post 请求，不进行解析
     * @param url 请求 URL
     * @param content 请求内容
     */
    public async Task<byte[]> BytesPostBytesSync([StringSyntax("Uri")] string url, byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return await SendBytesPostSyncBytes(url, content);
    }

    /**
     * 发送请求并返回响应内容与请求信息
     * @param url 请求 URL
     * @param method 请求方法
     * @param requestAction 请求操作
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @param timeout 超时时间，为空时默认 24 秒
     * @return 响应内容 和 请求信息
     */
    private async Task<(HttpContent httpContent, EntityX19Action entityX19Action)> SendSyncBase([StringSyntax("Uri")] string url, HttpMethod method, Action<HttpRequestMessage>? requestAction = null, Action<EntityX19Action>? onAction = null, TimeSpan? timeout = null)
    {
        var (httpRequestMessage, entityX19Action) = CreateRequest(method, new Uri(_baseUri, url), onAction);
        // 默认超时时间不能使用静态字段，静态构造函数中也会发起请求，此时静态字段尚未初始化
        using var cts = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(24));
        requestAction?.Invoke(httpRequestMessage);
        var response = await _httpClient.SendAsync(httpRequestMessage, cts.Token).ConfigureAwait(false);
        return (response.Content, entityX19Action);
    }

    /**
     * 发送请求并读取响应字符串
     * @param url 请求 URL
     * @param method 请求方法
     * @param requestAction 请求操作
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @param timeout 超时时间，为空时默认 24 秒
     * @return 响应内容
     */
    private async Task<string> SendSync(string url,
        HttpMethod method, Action<HttpRequestMessage>? requestAction = null, Action<EntityX19Action>? onAction = null, TimeSpan? timeout = null)
    {
        var (httpContent, _) = await SendSyncA(url, method, requestAction, onAction, timeout);
        return httpContent;
    }

    /**
     * 发送请求并返回响应字符串与请求信息
     * @param url 请求 URL
     * @param method 请求方法
     * @param requestAction 请求操作
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @param timeout 超时时间，为空时默认 24 秒
     * @return 响应内容 和 请求信息
     */
    private async Task<(string Content, EntityX19Action entityX19Action)> SendSyncA(string url,
        HttpMethod method, Action<HttpRequestMessage>? requestAction = null, Action<EntityX19Action>? onAction = null, TimeSpan? timeout = null)
    {
        var (httpContent, action) = await SendSyncBase(url, method, requestAction, onAction, timeout);
        var result = await httpContent.ReadAsStringAsync();
        return (result, action);
    }

    /**
     * 发送请求并读取响应字节数组
     * @param url 请求 URL
     * @param method 请求方法
     * @param requestAction 请求操作
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @return 响应内容
     */
    private async Task<byte[]> SendSyncB(string url,
        HttpMethod method, Action<HttpRequestMessage>? requestAction = null, Action<EntityX19Action>? onAction = null)
    {
        var (httpContent, _) = await SendSyncBase(url, method, requestAction, onAction);
        var result = await httpContent.ReadAsByteArrayAsync();
        return result;
    }

    /**
     * 发送请求并异步解析 JSON
     * 响应为 EntityX19Action 时会同步请求信息，并交由重试处理器决定是否重发一次请求
     * @param T 响应类型
     * @param url 请求 URL
     * @param method 请求方法
     * @param requestAction 请求操作
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @param timeout 超时时间，为空时默认 24 秒
     * @return 响应结果
     * @throws InvalidOperationException 解析失败
     */
    private async Task<T> SendSync<T>([StringSyntax("Uri")] string url, HttpMethod method, Action<HttpRequestMessage>? requestAction = null, Action<EntityX19Action>? onAction = null, TimeSpan? timeout = null)
    {
        for (var attempt = 0; ; attempt++)
        {
            var (result, action) = await SendSyncA(url, method, requestAction, onAction, timeout);
            var response = JsonSerializer.Deserialize<T>(result);
            if (response is null)
            {
                throw new InvalidOperationException($"Could not deserialize response from {url}");
            }
            if (response is not EntityX19Action entityX19Action)
            {
                return response;
            }
            entityX19Action.SyncAction(action);
            // 凭证失效等可恢复错误处理成功后（如账号续期），重新发送一次原请求
            if (attempt is 0 && _retryHandler is not null && await _retryHandler(entityX19Action))
            {
                continue;
            }
            return response;
        }
    }

    /**
     * Get 请求，解析 JSON
     * @param T 响应类型
     * @param url 请求 URL
     * @return 响应结果
     */
    public T Get<T>(string url)
    {
        return GetSync<T>(url).GetAwaiter().GetResult();
    }

    /**
     * Get 请求，解析字符串
     * @param url 请求 URL
     * @return 响应结果
     */
    public string Get(string url)
    {
        return GetSync(url).GetAwaiter().GetResult();
    }

    /**
     * 创建请求消息与请求信息
     * @param method 请求方法
     * @param requestUri 请求 URI
     * @param onAction 本次请求的附加操作（如附加请求头）
     * @return 请求消息 和 请求信息
     */
    private (HttpRequestMessage httpRequestMessage, EntityX19Action entityX19Action) CreateRequest(HttpMethod method, Uri requestUri, Action<EntityX19Action>? onAction = null)
    {
        var dictionary = _headers.ToDictionary(x => x.Key, x => x.Value);
        var httpRequestMessage = new HttpRequestMessage(method, requestUri);
        var entityX19Action = new EntityX19Action
        {
            Url = requestUri,
            Headers = dictionary
        };
        onAction?.Invoke(entityX19Action);
        _onAction?.Invoke(entityX19Action);
        foreach (var item in entityX19Action.Headers)
        {
            httpRequestMessage.Headers.TryAddWithoutValidation(item.Key, item.Value);
        }
        return (httpRequestMessage, entityX19Action);
    }

    /**
     * 设置全局请求信息操作回调，每次创建请求时都会调用
     */
    public void SetOnAction(Action<EntityX19Action>? onAction)
    {
        _onAction = onAction;
    }

    /**
     * 设置请求失败重试处理器，单次请求最多重试一次
     * @param retryHandler 重试处理器，参数为已同步请求信息的响应，返回是否重新发送请求
     */
    public void SetRetryHandler(Func<EntityX19Action, Task<bool>>? retryHandler)
    {
        _retryHandler = retryHandler;
    }

    /**
     * 获取BaseURL
     */
    public Uri GetBaseUrl()
    {
        return _baseUri;
    }

}

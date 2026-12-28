using System;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Bootstrapping;
using DotNetty.Transport.Channels;
using DotNetty.Transport.Channels.Sockets;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Analysis;
using Nirvana.Main.Interceptor.Handler;
using Nirvana.Main.Models.Yggdrasil;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Services;

/**
 * 游戏代理服务
 * 在本地监听端口并通过 DotNetty 转发到目标游戏服务器，同时进行局域网 UDP 广播
 */
public class InterceptorService(EntityGameInterceptor gameInterceptor)
{
    /**
     * 代理服务监听端口，启动时自动分配
     */
    [JsonPropertyName("server_port")]
    // ReSharper disable once MemberCanBePrivate.Global
    public int ServerPort { get; set; }

    /**
     * 本地监听 IP，默认仅监听回环地址
     */
    [JsonPropertyName("server_ip")]
    // ReSharper disable once MemberCanBePrivate.Global
    public string ServerIp { get; init; } = "127.0.0.1";

    /**
     * 端口分配锁
     * 端口检测与实际绑定必须在同一临界区内完成，避免并发启动时选中同一端口
     */
    private static readonly SemaphoreSlim PortLock = new(1, 1);

    /**
     * 游戏代理配置
     */
    private readonly EntityGameInterceptor _gameInterceptor = gameInterceptor;

    /**
     * 局域网 UDP 广播器
     */
    private UdpBroadcaster? _udpBroadcaster;

    /**
     * 已绑定的监听通道，绑定失败时为空
     */
    private volatile IChannel? _serverChannel;

    /**
     * 是否已关闭，避免重复关闭事件循环
     */
    private int _shutdown;

    /**
     * Netty 接受连接事件循环组
     */
    private readonly MultithreadEventLoopGroup _acceptorGroup = new();
    /**
     * Netty IO 读写事件循环组
     */
    private readonly MultithreadEventLoopGroup _workerGroup = new();

    /**
     * 创建并启动游戏代理服务：分配本地空闲端口、绑定 TCP 监听并启动局域网 UDP 广播
     */
    public async Task CreateInterceptorAsync()
    {
        // 端口检测到绑定的整个流程串行执行，避免并发启动看到同一个空闲端口
        await PortLock.WaitAsync();
        try
        {
            ServerPort = Tools.GetUnusedPort();
            if (ServerPort < 0)
            {
                throw ErrorCodes.GameStartFailed.ThrowException("没有可用的本地端口");
            }
            var serverBootstrap = new ServerBootstrap();
            serverBootstrap.Group(_acceptorGroup, _workerGroup);
            serverBootstrap.Channel<TcpServerSocketChannel>();
            serverBootstrap.Option(ChannelOption.SoReuseaddr, true); // 允许地址重用
            serverBootstrap.Option(ChannelOption.SoReuseport, true); // 允许端口重用
            serverBootstrap.Option(ChannelOption.TcpNodelay, true); // 禁用Nagle算法
            serverBootstrap.Option(ChannelOption.SoKeepalive, true); // 保持连接
            serverBootstrap.Option(ChannelOption.Allocator, PooledByteBufferAllocator.Default); // 使用池化缓冲区分配器
            serverBootstrap.Option(ChannelOption.SoSndbuf, 1048576); // 发送缓冲区大小
            serverBootstrap.Option(ChannelOption.SoRcvbuf, 1048576); // 接收缓冲区大小
            serverBootstrap.Option(ChannelOption.WriteBufferHighWaterMark, 1048576); // 写缓冲区高水位阈值
            serverBootstrap.Option(ChannelOption.ConnectTimeout, TimeSpan.FromSeconds(10.0)); // 连接超时时间
            serverBootstrap.ChildHandler(new ActionChannelInitializer<IChannel>(channel =>
            {
                channel.Pipeline.AddLast("splitter", new MessageDeserializer21Bit());
                channel.Pipeline.AddLast("handler", new ServerHandler(_gameInterceptor, this));
                channel.Pipeline.AddLast("pre-encoder", new MessageSerializer21Bit());
                channel.Pipeline.AddLast("encoder", new MessageSerializer());
            })).LocalAddress(ServerPort);
            // 等待绑定完成，绑定失败时抛出异常，避免代理未监听却显示为运行中
            try
            {
                _serverChannel = await serverBootstrap.BindAsync();
            }
            catch
            {
                await ShutdownAsync();
                throw;
            }
            Log.Information("Address: {LocalAddress}:{LocalPort} To: {ServerIp}:{ServerPort}", ServerIp, ServerPort, _gameInterceptor.ServerIp, _gameInterceptor.ServerPort);
            Log.Information("Server: {LogTag}", _gameInterceptor.GetLogTag());
            // 代理运行期间启用后台保活，多个代理按持有者计数
            PlatformKeepAlive.Acquire(this);
            _udpBroadcaster = new UdpBroadcaster(new EntityUdpBroadcaster(_gameInterceptor, ServerPort));
            _ = _udpBroadcaster.StartBroadcastingAsync();
        }
        finally
        {
            PortLock.Release();
        }
    }

    /**
     * 关闭游戏代理服务
     */
    public async Task ShutdownAsync()
    {
        // 关闭可能由连接事件与结束流程同时触发，只执行一次
        if (Interlocked.Exchange(ref _shutdown, 1) is not 0)
        {
            return;
        }
        try
        {
            _udpBroadcaster?.Stop();
            if (_serverChannel is not null)
            {
                await _serverChannel.CloseAsync();
            }
            await _acceptorGroup.ShutdownGracefullyAsync();
            await _workerGroup.ShutdownGracefullyAsync();
        }
        catch (Exception e)
        {
            Log.Error(e, "触发连接关闭事件时发生了错误");
        }
        finally
        {
            // 代理已关闭，释放后台保活；仅最后一个代理释放时才真正关闭
            PlatformKeepAlive.Release(this);
        }
    }

    /**
     * 游戏代理服务是否正在运行
     */
    public bool IsRunning()
    {
        // 以 TCP 监听通道的实际绑定状态为准，UDP 广播不能代表代理可用
        return _serverChannel is { Active: true };
    }
}

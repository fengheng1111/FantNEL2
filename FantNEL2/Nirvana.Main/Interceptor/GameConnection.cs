using System;
using System.Threading;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Bootstrapping;
using DotNetty.Transport.Channels;
using DotNetty.Transport.Channels.Sockets;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Development;
using Nirvana.Development.Enums;
using Nirvana.Development.Events.ConnectionActive;
using Nirvana.Development.Events.ConnectionClosed;
using Nirvana.Development.Extensions;
using Nirvana.Main.Analysis;
using Nirvana.Main.Interceptor.Handler;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Yggdrasil;
using Nirvana.Main.Services;
using Serilog;

namespace Nirvana.Main.Interceptor;

/**
 * 游戏连接
 * 管理玩家客户端与游戏服务器之间的代理连接、数据包转发及加解密与压缩处理
 * @param gameInterceptor 游戏代理配置
 * @param interceptorService 所属游戏代理服务
 */
public class GameConnection(EntityGameInterceptor gameInterceptor, InterceptorService interceptorService) : BGameConnection
{

    /**
     * 游戏包异常管理器
     */
    private readonly GamePacketExceptionManager _packetExceptionManager = new();

    /**
     * 游戏代理配置
     */
    public readonly EntityGameInterceptor GameInterceptor = gameInterceptor;

    /**
     * 服务器ID
     */
    public override string ServerId => GameInterceptor.ServerId;

    /**
     * 日志标签
     */
    public override string LogTag => GameInterceptor.GetLogTag();

    /**
     * 游戏连接工作线程组
     */
    private MultithreadEventLoopGroup? _workerGroup;

    /**
     * 游戏连接准备锁
     */
    private readonly SemaphoreSlim _prepareLock = new(1, 1);

    /**
     * 准备游戏连接：关闭旧连接，创建到游戏服务器的 Netty 连接与处理器管道，绑定玩家客户端通道并触发连接激活事件
     * 连接或事件处理失败时以 StartError 关闭连接
     * @param clientChannel 玩家客户端通道
     * @return 异步任务
     */
    public async Task PrepareAsync(IChannel clientChannel)
    {
        await _prepareLock.WaitAsync().ConfigureAwait(false);
        try
        {
            try
            {
                // 关闭旧连接，避免重复连接
                if (_workerGroup is not null)
                {
                    Shutdown(EConnectionClosed.Old);
                }
            }
            catch (Exception e)
            {
                Log.Warning(e, "关闭 {GameInterceptorLogTag} 旧连接时发生了错误", GameInterceptor.GetLogTag());
            }

            // 创建新连接
            _workerGroup = new MultithreadEventLoopGroup(); // 创建 IO 线程组
            var bootstrap = new Bootstrap(); // 创建引导器
            bootstrap.Group(_workerGroup); // 设置工作线程组
            bootstrap.Channel<TcpSocketChannel>(); // 设置通道类型
            bootstrap.Option(ChannelOption.TcpNodelay, true); // 禁用Nagle算法
            bootstrap.Option(ChannelOption.SoKeepalive, true); // 保持连接
            bootstrap.Option(ChannelOption.Allocator, PooledByteBufferAllocator.Default); // 设置缓冲区分配器
            bootstrap.Option(ChannelOption.SoSndbuf, 1048576); // 发送缓冲区大小
            bootstrap.Option(ChannelOption.SoRcvbuf, 1048576); // 接收缓冲区大小
            bootstrap.Option(ChannelOption.WriteBufferHighWaterMark, 1048576); // 写缓冲区高水位阈值
            bootstrap.Option(ChannelOption.ConnectTimeout, TimeSpan.FromSeconds(30.0)); // 连接超时时间
            bootstrap.Handler(new ActionChannelInitializer<IChannel>(channel =>
            {
                channel.Pipeline.AddLast("splitter", new MessageDeserializer21Bit());
                channel.Pipeline.AddLast("handler", new ClientHandler(this));
                channel.Pipeline.AddLast("pre-encoder", new MessageSerializer21Bit());
                channel.Pipeline.AddLast("encoder", new MessageSerializer());
            }));

            ServerChannel = await bootstrap.ConnectAsync(GameInterceptor.ServerIp, GameInterceptor.ServerPort).ConfigureAwait(false);
            ClientChannel = clientChannel;
            Log.Information("Connect Success {LogTag} Remote: {@RemoteAddress}", GameInterceptor.GetLogTag(), ServerChannel.RemoteAddress);

            // 触发连接激活事件，返回 true 表示连接被事件或插件拦截，需要以 Plugin 模式关闭
            if (EventsManager.TriggerEvent<ConnectionActiveAttribute>(GameInterceptor.ServerId, this))
            {
                Shutdown(EConnectionClosed.Plugin);
            }
            // 连接准备完成，恢复读取玩家客户端数据
            clientChannel.Configuration.AutoRead = true;

        }
        catch (Exception e)
        {
            Log.Error(e, "创建 {GameInterceptorLogTag} 连接时发生了错误", GameInterceptor.GetLogTag());
            Shutdown(EConnectionClosed.StartError);
        }
        finally
        {
            _prepareLock.Release();
        }
    }

    /**
     * 游戏连接接收服务器数据（ClientBound），处理并转发给玩家客户端
     * @param buffer 服务器数据缓冲区
     */
    public void OnServerReceived(IByteBuffer buffer)
    {
        HandlePacketReceived(buffer, EnumPacketDirection.ClientBound, data =>
        {
            ClientChannel?.WriteAndFlushAsync(data);
        });
    }

    /**
     * 游戏连接接收玩家客户端数据（ServerBound），处理并转发给游戏服务器
     * @param buffer 客户端数据缓冲区
     */
    public void OnClientReceived(IByteBuffer buffer)
    {
        HandlePacketReceived(buffer, EnumPacketDirection.ServerBound, data =>
        {
            ServerChannel?.WriteAndFlushAsync(data);
        });
    }

    /**
     * 游戏连接处理数据包接收：记录异常包快照、触发数据包事件，并在未被拦截时转发
     * @param buffer 数据包缓冲区，读指针指向包 ID 起始位置
     * @param direction 数据包方向，ServerBound 为客户端发往服务器，ClientBound 为服务器发往客户端
     * @param onRedirect 未被拦截时转发数据包缓冲区的回调
     */
    private void HandlePacketReceived(IByteBuffer buffer, EnumPacketDirection direction, Action<object> onRedirect)
    {
        buffer.MarkReaderIndex();
        var id = buffer.ReadVarIntFromBuffer();

        // Status 与 Handshake 状态的数据包不记录到异常包管理器
        if (State is not (EnumConnectionState.Status or EnumConnectionState.Handshake))
        {
            // 将当前数据包快照记录到异常包管理器
            _packetExceptionManager.SetBuffer(id, State, direction, buffer);
        }

        // 触发事件，会先执行内置事件，再执行插件中定义的事件
        var packet = EventsManager.TriggerEvent(State, direction, id, GameInterceptor.ServerId, ProtocolVersion, () =>
        {
            buffer.ResetReaderIndex();
            id = buffer.ReadVarIntFromBuffer();
            return buffer;
        }, this);

        // 事件拦截了数据包，不转发
        if (packet)
        {
            return;
        }

        // 触发原始数据包事件，允许插件按包内容检查未指定包 ID 的数据包
        var rawHandled = EventsManager.TriggerRawEvent(State, direction, GameInterceptor.ServerId, ProtocolVersion, id, () =>
        {
            buffer.ResetReaderIndex();
            id = buffer.ReadVarIntFromBuffer();
            return buffer;
        }, this);

        // 原始数据包事件拦截了数据包，不转发
        if (rawHandled)
        {
            return;
        }

        buffer.ResetReaderIndex();
        onRedirect(buffer);
    }

    /**
     * 关闭游戏连接：按配置导出异常包信息、触发连接关闭事件并关闭客户端/服务器通道与工作线程组
     * @param shutdownMode 连接关闭模式
     * @param interceptorShutdown 是否同时关闭所属游戏代理服务
     */
    public void Shutdown(ConnectionClosed shutdownMode, bool interceptorShutdown = false)
    {
        try
        {
            Log.Information("Shutting Connection {LogTag}, ShutdownMode: {ShutdownMode}", GameInterceptor.GetLogTag(), shutdownMode.Message);
            if (AppConfig.Config.EqualsTo("packet_exception_enable", true))
            {
                _packetExceptionManager.ExportPacketInfoSafe(GameInterceptor.ServerId);
            }
            EventsManager.TriggerEvent<ConnectionClosedAttribute>(GameInterceptor.ServerId, this, shutdownMode);
            _ = ClientChannel?.CloseAsync();
            _ = ServerChannel?.CloseAsync();
            _ = _workerGroup?.ShutdownGracefullyAsync();
            if (interceptorShutdown)
            {
                _ = interceptorService.ShutdownAsync();
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "触发连接关闭事件时发生了错误");
        }
    }

    /**
     * 在通道管道中启用 AES/CFB8 加解密：解密处理器插入 splitter 之前，加密处理器插入 pre-encoder 之前
     * @param channel 目标通道
     * @param secretKey 加密密钥（同时作为 CFB 初始向量）
     */
    public override void EnableEncryption(IChannel channel, byte[] secretKey)
    {
        channel.Pipeline.AddBefore("splitter", "decrypt", new NettyEncryptionDecoder(secretKey));
        channel.Pipeline.AddBefore("pre-encoder", "encrypt", new NettyEncryptionEncoder(secretKey));
    }

    /**
     * 启用或关闭通道压缩：阈值为负时移除解压与压缩处理器，否则更新阈值或把处理器插入对应位置
     * @param channel 目标通道
     * @param threshold 压缩阈值，小于 0 表示关闭压缩
     */
    public static void EnableCompression(IChannel channel, int threshold)
    {
        if (threshold < 0)
        {
            if (channel.Pipeline.Get("decompress") is NettyCompressionDecoder)
            {
                channel.Pipeline.Remove("decompress");
            }
            if (channel.Pipeline.Get("compress") is NettyCompressionEncoder)
            {
                channel.Pipeline.Remove("compress");
            }
        }
        else
        {
            if (channel.Pipeline.Get("decompress") is NettyCompressionDecoder nettyCompressionDecoder)
            {
                nettyCompressionDecoder.Threshold = threshold;
            }
            else
            {
                channel.Pipeline.AddAfter("splitter", "decompress", new NettyCompressionDecoder(threshold));
            }
            if (channel.Pipeline.Get("compress") is NettyCompressionEncoder nettyCompressionEncoder)
            {
                nettyCompressionEncoder.Threshold = threshold;
            }
            else
            {
                channel.Pipeline.AddBefore("encoder", "compress", new NettyCompressionEncoder(threshold));
            }
        }
    }

}


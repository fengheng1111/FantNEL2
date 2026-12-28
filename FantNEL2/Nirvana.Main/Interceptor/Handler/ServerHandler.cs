using System;
using DotNetty.Buffers;
using DotNetty.Transport.Channels;
using Nirvana.Development.Events.ConnectionClosed;
using Nirvana.Main.Models.Yggdrasil;
using Nirvana.Main.Services;
using Serilog;

namespace Nirvana.Main.Interceptor.Handler;

/**
 * 玩家客户端接入通道处理器
 * 处理本地玩家客户端到代理服务的连接，并维护对应的游戏连接
 * @param gameInterceptor 游戏代理配置
 * @param interceptorService 所属游戏代理服务
 */
public class ServerHandler(EntityGameInterceptor gameInterceptor, InterceptorService interceptorService) : ChannelHandlerAdapter
{

    /**
     * 当前玩家客户端对应的游戏连接
     */
    private readonly GameConnection _gameConnection = new(gameInterceptor, interceptorService);

    /**
     * 玩家客户端接入时暂停读取，并准备到游戏服务器的代理连接
     */
    public override async void ChannelActive(IChannelHandlerContext context)
    {
        try
        {
            // 准备完成前暂停读取，避免连接尚未建立就处理客户端数据
            context.Channel.Configuration.AutoRead = false;
            // 准备游戏连接
            await _gameConnection.PrepareAsync(context.Channel);
        }
        catch (Exception e)
        {
            Log.Error(e, "创建 {GameInterceptorLogTag} 连接时发生了错误", _gameConnection.GameInterceptor.GetLogTag());
        }
    }

    /**
     * 读取玩家客户端数据（ServerBound），交给游戏连接处理并转发给游戏服务器
     */
    public override void ChannelRead(IChannelHandlerContext context, object message)
    {
        if (message is IByteBuffer buffer)
        {
            _gameConnection.OnClientReceived(buffer);
        }
    }

    /**
     * 玩家客户端通道断开时，以 EConnectionClosed.Server 模式关闭游戏连接
     */
    public override void ChannelInactive(IChannelHandlerContext context)
    {
        _gameConnection.Shutdown(EConnectionClosed.Server);
    }
}

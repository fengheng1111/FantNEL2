using DotNetty.Buffers;
using DotNetty.Transport.Channels;
using Nirvana.Development.Events.ConnectionClosed;

namespace Nirvana.Main.Interceptor.Handler;

/**
 * 游戏服务器通道处理器
 * 处理启动器与游戏服务器之间的连接，读取服务器下发的数据并交给游戏连接转发给玩家客户端
 * @param gameConnection 所属游戏连接
 */
public class ClientHandler(GameConnection gameConnection) : ChannelHandlerAdapter
{
    /**
     * 读取游戏服务器下发的数据（ClientBound），交给游戏连接处理并转发
     */
    public override void ChannelRead(IChannelHandlerContext context, object message)
    {
        if (message is IByteBuffer buffer)
        {
            gameConnection.OnServerReceived(buffer);
        }
    }

    /**
     * 游戏服务器通道断开时，以 EConnectionClosed.Client 模式关闭游戏连接
     */
    public override void ChannelInactive(IChannelHandlerContext context)
    {
        gameConnection.Shutdown(EConnectionClosed.Client);
    }
}

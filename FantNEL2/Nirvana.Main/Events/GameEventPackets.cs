using System;
using DotNetty.Buffers;
using Nirvana.Development.Enums;
using Nirvana.Development.Events.ConnectionActive;
using Nirvana.Development.Extensions;
using Nirvana.Development.Packet;
using Nirvana.Main.Interceptor;
using Serilog;

namespace Nirvana.Main.Events;

/**
 * 游戏事件包处理器
 * 仅对游戏ID为 4661334467366178884 的连接生效
 */
[PacketGameId("4661334467366178884")]
public class GameEventPackets
{

    /**
     * 连接激活事件，记录连接日志
     * @param gameConnection 游戏连接
     */
    [ConnectionActive]
    public static void EventConnectionActive(GameConnection gameConnection)
    {
        Log.Information("[Heypixel] Connection Active, {LogTag}", gameConnection.GameInterceptor.GetLogTag());
    }

    /**
     * 设置玩家团队包事件（V1_20_6）
     * 仅记录并拦截团队名以 collideRule_ 开头的包，其余包放行
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     * @return 是否拦截该数据包，true 表示不再转发
     */
    [Packet(EnumConnectionState.Play, EnumPacketDirection.ClientBound, 96, EnumProtocolVersion.V1_20_6)]
    public static bool ClientBoundSetPlayerTeamPacket(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();
        var teamName = buffer.ReadStringFromBuffer();
        // ReSharper disable once InvertIf
        if (teamName.StartsWith("collideRule_"))
        {
            Log.Information("[Heypixel] Play: {LogTag} Team: {TeamName}", gameConnection.GameInterceptor.GetLogTag(), teamName);
            return true;
        }
        return false;
    }

}

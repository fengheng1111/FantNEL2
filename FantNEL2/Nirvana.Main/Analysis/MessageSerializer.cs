using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Nirvana.Development.Events;
using Nirvana.Development.Extensions;

namespace Nirvana.Main.Analysis;

/**
 * 数据包序列化器
 * 将数据包编码为 VarInt 包 ID 加包体内容
 */
public class MessageSerializer : MessageToByteEncoder<IPacket>
{
    /**
     * 编码数据包：先写入 VarInt 包 ID，再写入包体
     * @param context 通道上下文
     * @param message 待编码的数据包
     * @param output 输出缓冲区
     */
    protected override void Encode(IChannelHandlerContext context, IPacket message, IByteBuffer output)
    {
        output.WriteVarInt(message.PacketId);
        message.WriteToBuffer(output);
    }
}

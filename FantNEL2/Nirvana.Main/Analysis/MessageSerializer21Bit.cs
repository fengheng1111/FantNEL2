using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Nirvana.Development.Extensions;

namespace Nirvana.Main.Analysis;

/**
 * 21 位长度前缀消息打包器
 * 在数据前写入 VarInt 长度前缀，长度前缀超过 3 个字节的数据包会被丢弃
 */
public class MessageSerializer21Bit : MessageToByteEncoder<IByteBuffer>
{
    /**
     * 为消息写入 VarInt 长度前缀与数据内容，长度前缀超过 3 个字节时不输出
     * @param context 通道上下文
     * @param message 待编码的缓冲区（不移动其读指针）
     * @param output 输出缓冲区
     */
    protected override void Encode(IChannelHandlerContext context, IByteBuffer message, IByteBuffer output)
    {
        var readableBytes = message.ReadableBytes;
        var varIntSize = readableBytes.GetVarIntSize();
        // ReSharper disable once InvertIf
        if (varIntSize <= 3)
        {
            output.EnsureWritable(varIntSize + readableBytes);
            output.WriteVarInt(readableBytes);
            output.WriteBytes(message, message.ReaderIndex, readableBytes);
        }
    }
}

using System.IO;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Nirvana.Development.Extensions;
using SharpCompress.Compressors;
using SharpCompress.Compressors.Deflate;

namespace Nirvana.Main.Analysis;

/**
 * 压缩消息打包器
 * 可读字节小于阈值时写入 0 长度前缀并原样输出，否则写入原始长度前缀与 Zlib 压缩数据
 * @param threshold 压缩阈值
 */
public class NettyCompressionEncoder(int threshold) : MessageToByteEncoder<IByteBuffer>
{
    /**
     * 压缩阈值，可读字节小于该值时不压缩
     */
    public int Threshold { get; set; } = threshold;

    /**
     * 编码数据包：小于阈值时写入 0 长度前缀并原样输出，否则 Zlib 压缩后写入长度前缀与压缩数据
     * @param context 通道上下文
     * @param message 待编码的缓冲区
     * @param output 输出缓冲区
     */
    protected override void Encode(IChannelHandlerContext context, IByteBuffer message, IByteBuffer output)
    {
        var readableBytes = message.ReadableBytes;
        if (readableBytes < Threshold)
        {
            output.WriteVarInt(0);
            output.WriteBytes(message);
            return;
        }

        var array = new byte[readableBytes];
        message.ReadBytes(array);

        using var compressedStream = new MemoryStream();
        using (var zlibStream = new ZlibStream(compressedStream, CompressionMode.Compress, CompressionLevel.Default))
        {
            zlibStream.Write(array, 0, array.Length);
        }

        output.WriteVarInt(readableBytes);
        output.WriteBytes(compressedStream.ToArray());
    }
}

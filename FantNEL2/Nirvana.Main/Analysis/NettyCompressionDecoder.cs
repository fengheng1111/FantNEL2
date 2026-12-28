using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Nirvana.Development.Extensions;
using SharpCompress.Compressors;
using SharpCompress.Compressors.Deflate;

namespace Nirvana.Main.Analysis;

/**
 * 压缩消息解包器
 * 读取 VarInt 声明的解压后长度，长度为 0 表示未压缩数据，否则按 Zlib 解压并校验长度
 * @param threshold 压缩阈值，解压后长度小于该值的数据包视为非法
 */
public class NettyCompressionDecoder(int threshold) : ByteToMessageDecoder
{
    /**
     * 解压临时缓冲区租用池
     */
    private readonly ArrayPool<byte> _arrayPool = ArrayPool<byte>.Shared;

    /**
     * 压缩阈值，解压后长度小于该值的数据包视为非法
     */
    public int Threshold { get; set; } = threshold;

    /**
     * 解码数据包：长度为 0 时原样输出剩余数据，否则 Zlib 解压并输出指定长度的堆缓冲区，解压长度不符时抛出异常
     * @param context 通道上下文
     * @param input 输入缓冲区
     * @param output 解码得到的数据输出列表
     */
    protected override void Decode(IChannelHandlerContext context, IByteBuffer input, List<object> output)
    {
        if (input.ReadableBytes is 0)
        {
            return;
        }

        var num = input.ReadVarIntFromBuffer();
        if (num is 0)
        {
            output.Add(input.ReadBytes(input.ReadableBytes));
            return;
        }

        if (num < Threshold)
        {
            throw new DecoderException($"Decompressed length {num} is below threshold {Threshold}");
        }

        var array = new byte[input.ReadableBytes];
        input.ReadBytes(array);
        var array2 = _arrayPool.Rent(Math.Max(4096, num));
        try
        {
            using var compressedStream = new MemoryStream(array);
            using var zlibStream = new ZlibStream(compressedStream, CompressionMode.Decompress);

            var byteBuffer = context.Allocator.HeapBuffer(num);
            try
            {
                var num2 = 0;
                while (num2 < num)
                {
                    var num3 = zlibStream.Read(array2, 0, Math.Min(array2.Length, num - num2));
                    if (num3 is 0)
                    {
                        break;
                    }

                    byteBuffer.WriteBytes(array2, 0, num3);
                    num2 += num3;
                }

                if (num2 != num)
                {
                    throw new DecoderException($"Decompressed length mismatch: expected {num}, got {num2}");
                }

                output.Add(byteBuffer);
            }
            catch
            {
                byteBuffer.Release();
                throw;
            }
        }
        finally
        {
            _arrayPool.Return(array2);
        }
    }
}

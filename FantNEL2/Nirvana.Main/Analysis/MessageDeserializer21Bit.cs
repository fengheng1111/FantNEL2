using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Nirvana.Development.Extensions;
using Serilog;

namespace Nirvana.Main.Analysis;

/**
 * 21 位长度前缀消息解包器
 * 按 VarInt 长度前缀切分数据包，长度前缀最多 3 个字节（21 位）
 */
public class MessageDeserializer21Bit : ByteToMessageDecoder
{
    /**
     * 解码数据包：最多读取 3 个字节解析 VarInt 长度前缀，前缀完整且可读字节足够时切出数据包
     * 数据不足时回退读指针等待后续数据，长度前缀超过 3 个字节时结束本次解析，解析异常时记录日志
     * @param context 通道上下文
     * @param message 输入缓冲区
     * @param output 解码得到的数据包输出列表
     */
    protected override void Decode(IChannelHandlerContext context, IByteBuffer message, List<object> output)
    {
        message.MarkReaderIndex();
        var array = new byte[3];
        for (var i = 0; i < 3; i++)
        {
            if (!message.IsReadable())
            {
                message.ResetReaderIndex();
                break;
            }

            array[i] = message.ReadByte();
            if (array[i] >= 128)
            {
                continue;
            }

            try
            {
                var num = array.ReadVarInt();
                if (message.ReadableBytes >= num)
                {
                    output.Add(message.ReadBytes(num));
                }
                else
                {
                    message.ResetReaderIndex();
                }

                break;
            }
            catch (Exception e)
            {
                Log.Error(e, "Failed to decode message");
                break;
            }
        }
    }
}

using System.Collections.Generic;
using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace Nirvana.Main.Analysis;

/**
 * 加密消息解码器
 * 使用 AES/CFB8 对输入数据逐字节流式解密，密钥同时作为初始向量
 */
public class NettyEncryptionDecoder : ByteToMessageDecoder
{
    /**
     * AES/CFB8 解密器
     */
    private readonly CfbBlockCipher _decipher;

    /**
     * 创建解密器
     * @param key 加密密钥（同时作为 CFB 初始向量）
     */
    public NettyEncryptionDecoder(byte[] key)
    {
        _decipher = new CfbBlockCipher(new AesEngine(), 8);
        _decipher.Init(false, new ParametersWithIV(new KeyParameter(key), key));
    }

    /**
     * 解密输入缓冲区中的全部可读字节，写入新建的堆缓冲区并消费输入数据
     * @param context 通道上下文
     * @param input 输入缓冲区
     * @param output 解密后的数据输出列表
     */
    protected override void Decode(IChannelHandlerContext context, IByteBuffer input, List<object> output)
    {
        var readableBytes = input.ReadableBytes;
        var byteBuffer = context.Allocator.HeapBuffer(readableBytes);
        var num = input.ReaderIndex + input.ArrayOffset + readableBytes;
        var num2 = byteBuffer.ArrayOffset;
        for (var i = input.ReaderIndex + input.ArrayOffset; i < num; i++)
        {
            _decipher.ProcessBlock(input.Array, i, byteBuffer.Array, num2);
            num2++;
        }

        byteBuffer.SetWriterIndex(readableBytes);
        input.SkipBytes(readableBytes);
        output.Add(byteBuffer);
    }
}

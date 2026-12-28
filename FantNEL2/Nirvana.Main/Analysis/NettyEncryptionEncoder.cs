using DotNetty.Buffers;
using DotNetty.Codecs;
using DotNetty.Transport.Channels;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace Nirvana.Main.Analysis;

/**
 * 加密消息编码器
 * 使用 AES/CFB8 对数据逐字节流式加密，密钥同时作为初始向量
 */
public class NettyEncryptionEncoder : MessageToByteEncoder<IByteBuffer>
{
    /**
     * AES/CFB8 加密器
     */
    private readonly CfbBlockCipher _encryptor;

    /**
     * 创建加密器
     * @param key 加密密钥（同时作为 CFB 初始向量）
     */
    public NettyEncryptionEncoder(byte[] key)
    {
        _encryptor = new CfbBlockCipher(new AesEngine(), 8);
        _encryptor.Init(true, new ParametersWithIV(new KeyParameter(key), key));
    }

    /**
     * 加密消息的全部可读字节并写入输出缓冲区，处理完成后消费消息
     * @param context 通道上下文
     * @param message 待加密的缓冲区
     * @param output 输出缓冲区
     */
    protected override void Encode(IChannelHandlerContext context, IByteBuffer message, IByteBuffer output)
    {
        var readableBytes = message.ReadableBytes;
        output.EnsureWritable(readableBytes);
        var num = readableBytes + message.ArrayOffset + message.ReaderIndex;
        var num2 = output.ArrayOffset;
        output.SetWriterIndex(readableBytes);
        for (var i = message.ArrayOffset + message.ReaderIndex; i < num; i++)
        {
            _encryptor.ProcessBlock(message.Array, i, output.Array, num2);
            num2++;
        }

        message.SkipBytes(readableBytes);
    }
}

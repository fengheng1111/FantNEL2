using System;
using DotNetty.Buffers;
using Nirvana.Development.Enums;
using Nirvana.Development.Events;
using Nirvana.Development.Extensions;
using Serilog;

namespace Nirvana.Development.Packet.Play.Client;

/**
 * 登录阶段加密响应包（客户端发往服务器），写入完成后启用连接加密
 * @param secretKeyEncrypted 使用服务器公钥加密后的共享密钥
 * @param verifyTokenEncrypted 使用服务器公钥加密后的验证令牌
 * @param protocolVersion 当前协议版本，1.7.x 使用 short 长度前缀，其余版本使用 VarInt
 */
public class CPacketEncryptionResponse(byte[] secretKeyEncrypted, byte[] verifyTokenEncrypted, EnumProtocolVersion protocolVersion) : IPacket
{

    /**
     * 包 ID
     */
    public int PacketId { get; set; } = 1;

    /**
     * 将加密后的共享密钥与验证令牌写入缓冲区
     * @param buffer 目标缓冲区
     */
    public void WriteToBuffer(IByteBuffer buffer)
    {
        if (protocolVersion is EnumProtocolVersion.V1_07_X)
        {
            buffer.WriteShort(secretKeyEncrypted.Length);
            buffer.WriteBytes(secretKeyEncrypted);
            buffer.WriteShort(verifyTokenEncrypted.Length);
            buffer.WriteBytes(verifyTokenEncrypted);
        }
        else
        {
            buffer.WriteByteArrayToBuffer(secretKeyEncrypted);
            buffer.WriteByteArrayToBuffer(verifyTokenEncrypted);
        }
    }

    /**
     * 向服务器发送加密响应包，写入成功后启用连接加密并恢复自动读取
     * @param connection 游戏连接
     * @param secretKey 用于启用加密的共享密钥
     */
    public void SendPacket(BGameConnection connection, byte[] secretKey)
    {
        ArgumentNullException.ThrowIfNull(connection.ServerChannel);
        connection.ServerChannel.Configuration.AutoRead = false; // 禁用自动读取，等待写入完成
        // 发送加密响应包
        connection.ServerChannel.WriteAndFlushAsync(this).ContinueWith(channel =>
        {
            // 检查写入是否成功
            if (!channel.IsCompleted)
            {
                Log.Error(channel.Exception, "Failed Encryption Response");
                return;
            }
            try
            {
                Log.Information("Successfully Encryption Response");
                // 启用加密
                connection.EnableEncryption(connection.ServerChannel, secretKey);
                // 启用自动读取
                connection.ServerChannel.Configuration.AutoRead = true;
            }
            catch (Exception exception)
            {
                Log.Error(exception, "Failed Encryption Response");
            }
        });
    }

}

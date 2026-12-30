using System;
using System.IO;
using System.Text;
using DotNetty.Buffers;
using Nirvana.Development.Enums;
using Nirvana.Development.Events.ConnectionActive;
using Nirvana.Development.Events.ConnectionClosed;
using Nirvana.Development.Extensions;
using Nirvana.Development.Packet;
using Nirvana.Development.Packet.Play.Client;
using Nirvana.Main.Connection;
using Nirvana.Main.Interceptor;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Encodings;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Security;
using Serilog;

namespace Nirvana.Main.Events;

/**
 * 系统内置事件包处理器
 * 处理握手、登录、加密、压缩与连接状态切换等协议事件
 */
public static class SystemEventPackets
{

    /**
     * 连接激活事件，记录日志并将连接状态重置为 Handshake
     * @param gameConnection 游戏连接
     */
    [ConnectionActive]
    public static void EventConnectionActive(GameConnection gameConnection)
    {
        Log.Information("Connection Active, {LogTag}", gameConnection.GameInterceptor.GetLogTag());
        gameConnection.State = EnumConnectionState.Handshake;
    }

    /**
     * 登录握手事件：读取客户端握手信息，并按协议版本在服务器地址后追加 Forge/FML 标记后重写握手包
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Handshake, EnumPacketDirection.ServerBound, 0)]
    public static void EventC00Handshake(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();
        var packetVersion = buffer.ReadVarIntFromBuffer();
        var serverAddress = buffer.ReadStringFromBuffer();
        buffer.ReadUnsignedShort(); // serverPort
        var nextState = buffer.ReadVarIntFromBuffer();

        gameConnection.ProtocolVersion = (EnumProtocolVersion)packetVersion;
        gameConnection.State = (EnumConnectionState)nextState;
        var newServerAddress = gameConnection.ProtocolVersion switch
        {
            > EnumProtocolVersion.V1_18 and <= EnumProtocolVersion.V1_20_6 => gameConnection.GameInterceptor.ServerIp + "\0FML3\0",
            > EnumProtocolVersion.V1_18 => gameConnection.GameInterceptor.ServerIp + "\0FORGE",
            <= EnumProtocolVersion.V1_12_2 => gameConnection.GameInterceptor.ServerIp + "\0FML\0",
            _ => gameConnection.GameInterceptor.ServerIp + "\0FML2\0"
        };
        Log.Information("Protocol {Version}, Next state: {State}, Address: {Address} > {NewAddress}", gameConnection.ProtocolVersion, gameConnection.State, serverAddress.Replace("\0", "|"), newServerAddress.Replace("\0", "|"));

        buffer.Clear();
        buffer.WriteVarInt(0);
        buffer.WriteVarInt(packetVersion);
        buffer.WriteStringToBuffer(newServerAddress);
        buffer.WriteShort((ushort)gameConnection.GameInterceptor.ServerPort);
        buffer.WriteVarInt(nextState);
    }

    /**
     * 加密请求事件：拦截服务端下发的加密请求，使用代理账号完成验证后生成加密响应并启用通道加密
     * 等待验证期间暂停服务端通道读取；验证成功时发送加密响应并启用服务端通道加密，失败时以 AuthFailed 关闭连接并同时关闭代理服务
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     * @return 是否拦截该数据包，始终返回 true（不转发给客户端）
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ClientBound, 1)]
    public static bool EventSPacketEncryptionRequest(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();

        string hashedServerId; // 服务器验证ID
        byte[] publicKey; // 服务器公钥
        byte[] verifyToken; // 验证令牌

        if (gameConnection.ProtocolVersion is EnumProtocolVersion.V1_07_X)
        {
            hashedServerId = buffer.ReadStringFromBuffer(20);
            publicKey = buffer.ReadByteArrayFromBuffer(buffer.ReadShort());
            verifyToken = buffer.ReadByteArrayFromBuffer(buffer.ReadShort());
        }
        else
        {
            hashedServerId = buffer.ReadStringFromBuffer(20);
            publicKey = buffer.ReadByteArrayFromBuffer();
            verifyToken = buffer.ReadByteArrayFromBuffer();
        }

        var cipherKeyGenerator = new CipherKeyGenerator(); // 创建密钥生成器
        cipherKeyGenerator.Init(new KeyGenerationParameters(new SecureRandom(), 128)); // 初始化密钥生成器
        var instance = SubjectPublicKeyInfo.GetInstance(publicKey); // 获取公钥实例
        var secretKey = cipherKeyGenerator.GenerateKey(); // 生成 128 位密钥
        using var memoryStream = new MemoryStream(20); // 用于拼接 serverId、密钥与公钥以计算服务器哈希
        memoryStream.Write(Encoding.GetEncoding("ISO-8859-1").GetBytes(hashedServerId)); // 写入服务器验证ID
        memoryStream.Write(secretKey); // 写入密钥
        memoryStream.Write(publicKey); // 写入公钥
        memoryStream.Position = 0L; // 重置流位置
        var serverId = memoryStream.ToSha1(); // 计算服务器哈希（serverId + 密钥 + 公钥 的 SHA1）

        // 验证游戏验证请求
        _ = NetEaseConnection.AuthenticateSafeAsync(serverId, gameConnection.GameInterceptor.ToEntityGameAuth(), success =>
        {
            if (success)
            {
                var pkcs1Encoding = new Pkcs1Encoding(new RsaEngine());
                pkcs1Encoding.Init(true, PublicKeyFactory.CreateKey(instance));

                var secretKeyEncrypted = pkcs1Encoding.ProcessBlock(secretKey, 0, secretKey.Length);
                var verifyTokenEncrypted = pkcs1Encoding.ProcessBlock(verifyToken, 0, verifyToken.Length);
                var message = new CPacketEncryptionResponse(secretKeyEncrypted, verifyTokenEncrypted, gameConnection.ProtocolVersion);
                message.SendPacket(gameConnection, secretKey);
                return;
            }
            gameConnection.Shutdown(EConnectionClosed.AuthFailed, true);
        });

        // 禁用读取，等待验证完成
        gameConnection.ServerChannel?.Configuration.AutoRead = false;

        return true;
    }

    /**
     * 配置完成确认事件：V1_20_6 及以上将连接状态切换到 Play
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Configuration, EnumPacketDirection.ServerBound, 3)]
    public static void CAcknowledgeFinishConfiguration(GameConnection gameConnection)
    {
        // ReSharper disable once InvertIf
        if (gameConnection.ProtocolVersion >= EnumProtocolVersion.V1_20_6)
        {
            gameConnection.State = EnumConnectionState.Play;
            Log.Information("Finished Configuration");
        }
    }

    /**
     * 开始配置阶段事件：1.20.6 及以上将连接状态切换到 Configuration
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Play, EnumPacketDirection.ClientBound, 105)]
    public static void StartConfiguration(GameConnection gameConnection)
    {
        // 1.21.9 及以上的 Start Configuration 包 ID 变更为 0x74，由单独事件处理
        // ReSharper disable once ConvertIfStatementToSwitchStatement
        if (gameConnection.ProtocolVersion >= EnumProtocolVersion.V1_21_9)
        {
            return;
        }
        // ReSharper disable once InvertIf
        if (gameConnection.ProtocolVersion >= EnumProtocolVersion.V1_20_6)
        {
            gameConnection.State = EnumConnectionState.Configuration;
            Log.Information("Starting Configuration");
        }
    }

    /**
     * 开始配置阶段事件 1.21.9 及以上：客户端收到 Start Configuration (0x74) 后切换到 Configuration 状态
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Play, EnumPacketDirection.ClientBound, 116)]
    public static void StartConfiguration1(GameConnection gameConnection)
    {
        // ReSharper disable once InvertIf
        if (gameConnection.ProtocolVersion >= EnumProtocolVersion.V1_21_9)
        {
            gameConnection.State = EnumConnectionState.Configuration;
            Log.Information("Starting Configuration");
        }
    }

    /**
     * 登录开始事件：读取玩家名，并将登录包改写为代理配置的昵称后转发
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ServerBound, 0)]
    public static void EventCPacketLoginStart(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();

        var currentName = buffer.ReadStringFromBuffer(16); // 当前玩家名
        var rawBytes = buffer.ReadBytes(); // 玩家名之后的额外数据（原样写回）

        Log.Information("Trying Login: {CurrentName} > {NickName}", currentName, gameConnection.GameInterceptor.NickName);

        buffer.Clear();
        buffer.WriteVarInt(0);
        buffer.WriteStringToBuffer(gameConnection.GameInterceptor.NickName);
        buffer.WriteBytes(rawBytes);
    }

    /**
     * 登录成功事件：记录日志并将连接状态切换到 Play
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ClientBound, 2)]
    public static void EventSPacketLoginSuccess(GameConnection gameConnection)
    {
        Log.Information("Login Success: {LogTag}", gameConnection.GameInterceptor.GetLogTag());
        // V1_20_6 及以上登录成功后先由 Login Acknowledged 进入 Configuration，配置完成后再切到 Play
        if (gameConnection.ProtocolVersion < EnumProtocolVersion.V1_20_6)
        {
            gameConnection.State = EnumConnectionState.Play;
        }
    }

    /**
     * 登录阶段断开连接事件：记录服务端返回的断开原因
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ClientBound, 0)]
    public static void EventSPacketDisconnect(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();
        var reason = buffer.ReadStringFromBuffer();
        Log.Information("Login Disconnect: {Reason}", reason);
    }

    /**
     * 启用压缩事件：读取压缩阈值并仅在服务端通道启用压缩，该包不会转发给客户端
     * @param bufferFunc 数据包缓冲区提供函数，调用后返回已跳过包 ID 的缓冲区
     * @param gameConnection 游戏连接
     * @return 是否拦截该数据包，始终返回 true
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ClientBound, 3)]
    public static bool EventSPacketEnableCompression(Func<IByteBuffer> bufferFunc, GameConnection gameConnection)
    {
        var buffer = bufferFunc();
        var threshold = buffer.ReadVarIntFromBuffer();
        if (gameConnection.ServerChannel is not null)
        {
            GameConnection.EnableCompression(gameConnection.ServerChannel, threshold);
        }
        return true;
    }

    /**
     * 登录确认事件：V1_20_6 及以上将连接状态切换到 Configuration
     * @param gameConnection 游戏连接
     */
    [Packet(EnumConnectionState.Login, EnumPacketDirection.ServerBound, 3)]
    public static void EventServerBoundLoginAcknowledgedPacket(GameConnection gameConnection)
    {
        // ReSharper disable once InvertIf
        if (gameConnection.ProtocolVersion >= EnumProtocolVersion.V1_20_6)
        {
            gameConnection.State = EnumConnectionState.Configuration;
            Log.Information("Login Acknowledged");
        }
    }

}

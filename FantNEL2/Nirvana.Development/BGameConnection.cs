using DotNetty.Transport.Channels;
using Nirvana.Development.Enums;

namespace Nirvana.Development;

/**
 * 游戏连接抽象基类，保存服务器/客户端通道、连接状态与协议版本
 */
public abstract class BGameConnection
{
    /**
     * 服务器通道
     */
    public IChannel? ServerChannel;

    /**
     * 客户端玩家通道
     */
    protected IChannel? ClientChannel;

    /**
     * 连接状态
     */
    public EnumConnectionState State = EnumConnectionState.Handshake;

    /**
     * 协议版本
     */
    public EnumProtocolVersion ProtocolVersion = EnumProtocolVersion.None;

    /**
     * 启用连接加密
     * @param channel 需要启用加密的数据通道
     * @param secretKey 共享密钥
     */
    public abstract void EnableEncryption(IChannel channel, byte[] secretKey);
}

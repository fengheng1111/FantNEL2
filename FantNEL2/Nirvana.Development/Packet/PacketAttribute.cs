using System;
using JetBrains.Annotations;
using Nirvana.Development.Enums;

namespace Nirvana.Development.Packet;

/**
 * 任何第三方插件中的处理Packet都必须通过此属性进行注册
 * @param connectionState 连接状态
 * @param direction 包方向
 * @param packetId 包ID
 * @param protocolVersions 协议版本，默认所有版本
 * */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method)]
public class PacketAttribute(EnumConnectionState connectionState, EnumPacketDirection direction, int packetId, params EnumProtocolVersion[] protocolVersions) : Attribute
{
    /**
     * 数据包所属的连接状态
     */
    public EnumConnectionState ConnectionState { get; set; } = connectionState;

    /**
     * 数据包方向
     */
    public EnumPacketDirection Direction { get; set; } = direction;

    /**
     * 包ID
     */
    public int PacketId { get; set; } = packetId;

    /**
     * 协议版本，默认所有版本
     */
    public EnumProtocolVersion[] ProtocolVersions { get; set; } = protocolVersions;
}

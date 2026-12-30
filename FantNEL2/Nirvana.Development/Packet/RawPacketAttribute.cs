using System;
using JetBrains.Annotations;
using Nirvana.Development.Enums;

namespace Nirvana.Development.Packet;

/**
 * 原始数据包事件特性
 * 不限定包 ID，按连接状态、方向与协议版本匹配所有数据包，供插件按包内容识别特定协议
 * @param connectionState 连接状态
 * @param direction 包方向
 * @param protocolVersions 协议版本，默认所有版本
 * */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method)]
// ReSharper disable once ClassNeverInstantiated.Global
public class RawPacketAttribute(EnumConnectionState connectionState, EnumPacketDirection direction, params EnumProtocolVersion[] protocolVersions) : Attribute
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
     * 协议版本，默认所有版本
     */
    public EnumProtocolVersion[] ProtocolVersions { get; set; } = protocolVersions;
}

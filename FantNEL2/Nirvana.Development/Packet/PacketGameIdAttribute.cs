using System;
using JetBrains.Annotations;

namespace Nirvana.Development.Packet;

/**
 * 游戏ID特性，用于将事件方法或事件类限定到指定游戏（服务器ID）
 */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class PacketGameIdAttribute(string gameId) : Attribute
{
    /**
     * 游戏ID
     */
    public string GameId { get; set; } = gameId;
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Nirvana.Development.Enums;
using Nirvana.Development.Packet;
using Nirvana.Main.Events;

namespace Nirvana.Main.Managers;

/**
 * 事件派发管理器
 * 按注册顺序先派发给内置事件，再派发给已启用插件的事件方法
 */
public static class EventsManager
{
    /**
     * 内置事件列表
     */
    private static readonly List<Type> SystemEvents = [
        typeof(SystemEventPackets),
        typeof(GameEventPackets)
    ];

    /**
     * 包锁
     */
    private static readonly Lock PacketLock = new();

    /**
     * 触发普通事件，先执行内置事件，再执行插件事件
     * @param gameId 游戏ID
     * @param parameters 事件参数
     * @return 是否已由某个事件方法处理（返回 true 时停止派发）
     */
    public static bool TriggerEvent<T>(string gameId, params object?[] parameters) where T : Attribute
    {
        return TriggerEvent<T>(gameId, null, parameters);
    }

    /**
     * 触发数据包事件，按连接状态、方向、包ID与协议版本匹配数据包特性
     * @param connectionState 连接状态
     * @param direction 数据包方向
     * @param packetId 数据包ID
     * @param gameId 游戏ID
     * @param protocolVersion 协议版本
     * @param parameters 事件参数
     * @return 是否已由某个事件方法处理（返回 true 时停止派发）
     */
    public static bool TriggerEvent(EnumConnectionState connectionState, EnumPacketDirection direction, int packetId, string gameId, EnumProtocolVersion protocolVersion, params object?[] parameters)
    {
        lock (PacketLock)
        {
            // 先触发内置事件
            foreach (var systemEvent in SystemEvents)
            {
                if (EventManager.ProcessPacketEvent(systemEvent, connectionState, direction, packetId, gameId, protocolVersion, parameters))
                {
                    return true;
                }
            }
            // 再触发插件事件
            foreach (var pluginState in PluginsManager.GetPluginStates())
            {
                if (EventManager.ProcessPacketEvent(pluginState, connectionState, direction, packetId, gameId, protocolVersion, parameters))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /**
     * 触发原始数据包事件，按连接状态、方向与协议版本匹配数据包特性，不限定包 ID
     * @param connectionState 连接状态
     * @param direction 数据包方向
     * @param gameId 游戏ID
     * @param protocolVersion 协议版本
     * @param parameters 事件参数
     * @return 是否已由某个事件方法处理（返回 true 时停止后续处理）
     */
    public static bool TriggerRawEvent(EnumConnectionState connectionState, EnumPacketDirection direction, string gameId, EnumProtocolVersion protocolVersion, params object?[] parameters)
    {
        lock (PacketLock)
        {
            // 先触发内置事件
            foreach (var systemEvent in SystemEvents)
            {
                if (EventManager.ProcessRawPacketEvent(systemEvent, connectionState, direction, gameId, protocolVersion, parameters))
                {
                    return true;
                }
            }
            // 再触发插件事件
            foreach (var pluginState in PluginsManager.GetPluginStates())
            {
                if (EventManager.ProcessRawPacketEvent(pluginState, connectionState, direction, gameId, protocolVersion, parameters))
                {
                    return true;
                }
            }
            return false;
        }
    }

    /**
     * 判断数据包特性是否匹配本次数据包事件
     * @param attribute 数据包特性
     * @param connectionState 连接状态
     * @param direction 数据包方向
     * @param packetId 数据包ID
     * @param protocolVersion 协议版本
     * @return 是否匹配
     */
    private static bool Matches(PacketAttribute attribute, EnumConnectionState connectionState, EnumPacketDirection direction, int packetId, EnumProtocolVersion protocolVersion)
    {
        return attribute.ConnectionState == connectionState &&
               attribute.Direction == direction &&
               attribute.PacketId == packetId &&
               (attribute.ProtocolVersions.Length is 0 || attribute.ProtocolVersions.Contains(EnumProtocolVersion.All) || attribute.ProtocolVersions.Contains(protocolVersion));
    }

    /**
     * 按特性过滤条件触发内置事件和插件事件
     * @param gameId 游戏ID
     * @param attributeFilter 特性过滤条件，为 null 时不过滤
     * @param parameters 事件参数
     * @return 是否已由某个事件方法处理（返回 true 时停止派发）
     */
    private static bool TriggerEvent<T>(string gameId, Func<T, bool>? attributeFilter, object?[] parameters) where T : Attribute
    {
        // 先触发内置事件
        // ReSharper disable once ConvertIfStatementToReturnStatement
        if (SystemEvents.Any(systemEvent => EventManager.ProcessType(null, systemEvent, parameters, attributeFilter, gameId)))
        {
            return true;
        }
        // 再触发插件事件
        return PluginsManager.GetPluginStates().Any(pluginState => EventManager.ProcessPlugin(pluginState, parameters, attributeFilter, gameId));
    }
}

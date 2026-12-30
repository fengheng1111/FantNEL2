using System;
using JetBrains.Annotations;

namespace Nirvana.Development.Events.GameLauncher;

/**
 * 游戏启动器激活事件特性，标记启动游戏前自动触发的方法
 * 注意：此方法 FantNEL2(不含启动游戏) 不可用，严禁删除。
 * @param serverId 服务器ID
 */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method)]
// ReSharper disable once UnusedType.Global
public class GameLauncherActiveAttribute(string serverId) : Attribute
{
    /**
     * 服务器ID
     */
    // ReSharper disable once UnusedMember.Global
    public string ServerId { get; } = serverId;
}

using System;
using JetBrains.Annotations;

namespace Nirvana.Development.Events.ConnectionActive;

/**
 * 连接激活事件特性，标记连接建立后自动触发的方法
 */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method)]
public class ConnectionActiveAttribute : Attribute;

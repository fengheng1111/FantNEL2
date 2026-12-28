using System;

namespace Nirvana.Development.Events.ConnectionClosed;

/**
 * 连接关闭事件特性，标记连接关闭时自动触发的方法
 */
[AttributeUsage(AttributeTargets.Method)]
// ReSharper disable once ClassNeverInstantiated.Global
public class ConnectionClosedAttribute : Attribute;

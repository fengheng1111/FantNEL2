using System;
using JetBrains.Annotations;

namespace Nirvana.Development;

/**
 * 插件ID属性，此属性极其重要，未使用此属性会被忽略
 * @param id 插件ID
 * @param version 插件版本
 */
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Method)]
// ReSharper disable once ClassNeverInstantiated.Global
public class PluginIdAttribute(int id, string version) : Attribute
{
    /**
     * 插件ID
     */
    public int Id { get; set; } = id;
    /**
     * 插件版本
     */
    public string Version { get; set; } = version;
}

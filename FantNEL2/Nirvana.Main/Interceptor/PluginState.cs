using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;

namespace Nirvana.Main.Interceptor;

/**
 * 插件状态
 * 保存已加载插件的程序集、文件路径、SHA256 与启用状态
 * @param filePath 插件程序集文件路径
 * @param sha256 插件文件 SHA256 哈希值
 */
public class PluginState(string filePath, string sha256)
{
    /**
     * 从插件文件加载的程序集
     */
    public readonly Assembly Assembly = Assembly.LoadFile(filePath);

    /**
     * 插件文件路径
     */
    public readonly string FilePath = filePath;

    /**
     * 插件SHA256哈希值
     */
    public readonly string Sha256 = sha256;

    /**
     * 插件类型实例缓存，所有插件实例共享，键为类型
     */
    private static readonly Dictionary<Type, object> Types = [];

    /**
     * 插件当前是否启用
     */
    public bool IsEnabled = true;

    /**
     * 插件状态锁（静态，与静态Types字典保持一致，确保多实例并发访问同一字典时的线程安全）
     */
    private static readonly Lock Lock = new();

    /**
     * 获取指定类型的实例，首次访问时通过无参构造函数创建并全局缓存，多次调用返回同一实例
     * @param type 要获取的类型
     * @return 类型实例或 null
     */
    public static object? GetInstance(Type type)
    {
        lock (Lock)
        {
            // 先尝试从缓存中获取实例
            var instance = Types.GetValueOrDefault(type);
            if (instance is not null)
            {
                return instance;
            }
            // 缓存中没有实例，尝试创建实例
            instance = Activator.CreateInstance(type);
            // 缓存实例
            if (instance is not null)
            {
                Types[type] = instance;
            }
            return instance;
        }
    }
}

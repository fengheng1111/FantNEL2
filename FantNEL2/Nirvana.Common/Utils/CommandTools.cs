using System;

namespace Nirvana.Common.Utils;

/**
 * 命令行参数解析工具
 */
public static class CommandTools
{

    /**
     * 检查命令行参数是否包含指定命令
     * @param name 命令名称，不含 -- 前缀
     * @return 是否包含指定命令
     */
    public static bool ContainsCommand(string name)
    {
        return ContainsCommand(name, Environment.GetCommandLineArgs());
    }

    /**
     * 检查命令行参数是否包含指定命令
     * @param name 命令名称
     * @param args 命令行参数
     * @return 是否包含指定命令
     */
    private static bool ContainsCommand(string name, string[] args)
    {
        return args.Contains("--" + name);
    }

    /**
     * 获取命令行参数值
     * @param name 命令名称
     * @param args 命令行参数
     * @param defaultValue 默认值
     * @return 命令行参数值
     * @throws InvalidOperationException 参数不存在且未提供默认值
     */
    private static T GetCommandValue<T>(string name, string[] args, Func<T>? defaultValue = null)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (("--" + name).Equals(args[i]))
            {
                return (T)Convert.ChangeType(args[i + 1], typeof(T));
            }
        }
        return defaultValue is null ? throw new InvalidOperationException() : defaultValue();
    }

    /**
     * 获取命令行参数值
     * @param name 命令名称
     * @param defaultValue 默认值
     * @return 命令行参数值
     * @throws InvalidOperationException 参数不存在且未提供默认值
     */
    public static T GetCommandValue<T>(string name, Func<T>? defaultValue = null)
    {
        return GetCommandValue(name, Environment.GetCommandLineArgs(), defaultValue);
    }

}

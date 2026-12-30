using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using Nirvana.Development.Packet;
using Nirvana.Main.Interceptor;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 事件方法调用器
 * 通过反射在插件中查找并调用标注了事件特性的方法，负责参数匹配与异常容错
 */
public static class EventManager
{
    /**
     * 事件方法标志位
     */
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    /**
     * 事件方法缓存，key 为方法及其事件特性类型，value 表示该方法是否标注了该事件特性
     */
    private static readonly ConcurrentDictionary<(MethodInfo Method, Type AttributeType), bool> EventMethodCache = new();

    /**
     * 触发事件：遍历所有启用插件，调用标注了事件特性的方法
     * @param parameters 事件参数
     * @param T 事件特性的类型
     * @return 是否已由某个事件方法处理（返回 true 时停止后续处理）
     */
    public static bool TriggerEvent<T>(params object?[] parameters) where T : Attribute
    {
        return PluginsManager.GetPluginStates().Any(pluginState => ProcessPlugin<T>(pluginState, parameters));
    }

    /**
     * 处理单个插件：遍历其所有类型，调用标注了事件特性的方法
     * @param pluginState 插件状态
     * @param parameters 事件参数
     * @param attributeFilter 特性过滤条件，为 null 时不过滤
     * @param gameId 游戏ID，非空时只调用游戏ID特性匹配的方法
     * @param T 事件特性的类型
     * @return 是否已由某个事件方法处理（返回 true 时停止后续处理）
     */
    public static bool ProcessPlugin<T>(PluginState? pluginState, object?[] parameters, Func<T, bool>? attributeFilter = null, string? gameId = null) where T : Attribute
    {
        return GetTypesSafe(pluginState).Any(type => ProcessType(pluginState, type, parameters, attributeFilter, gameId));
    }

    /**
     * 安全获取类型列表，捕获反射加载异常并记录日志
     * @param pluginState 插件状态
     * @return 插件中所有类型的数组，加载失败时返回空数组
     */
    private static Type[] GetTypesSafe(PluginState? pluginState)
    {
        try
        {
            var types = GetTypes(pluginState);
            return types ?? [];
        }
        catch (ReflectionTypeLoadException ex)
        {
            Log.Error(ex, "加载插件类型失败: {Assembly}", pluginState?.FilePath);
            return [];
        }
    }

    /**
     * 获取插件程序集中的所有类型，不处理反射加载异常
     * @param pluginState 插件状态
     * @return 插件中所有类型的数组，插件状态为空时返回 null
     */
    public static Type[]? GetTypes(PluginState? pluginState)
    {
        return pluginState?.Assembly.GetTypes();
    }

    /**
     * 处理单个类型：遍历其方法并调用匹配的事件方法
     * @param pluginState 插件状态
     * @param type 要处理的类型
     * @param parameters 事件参数
     * @param attributeFilter 特性过滤条件，为 null 时不过滤
     * @param gameId 游戏ID，非空时按游戏ID特性过滤
     * @param T 事件特性的类型
     * @return 是否已由某个事件方法处理（返回 true 时停止后续处理）
     */
    public static bool ProcessType<T>(PluginState? pluginState, Type type, object?[] parameters, Func<T, bool>? attributeFilter = null, string? gameId = null) where T : Attribute
    {
        // 跳过泛型类型
        if (type.ContainsGenericParameters)
        {
            return false;
        }
        // 注意：不跳过 sealed; static class 是 abstract+sealed，但静态方法仍可调用
        foreach (var method in type.GetMethods(Flags))
        {
            // 跳过泛型方法
            if (method.ContainsGenericParameters)
            {
                continue;
            }
            // 跳过游戏ID不匹配的方法，方法级特性优先于类级特性
            if (!MatchesGameId(type, method, gameId))
            {
                continue;
            }
            // 跳过非事件方法或不符合特性过滤条件的方法
            if (!HasEventAttribute<T>(method) ||
                attributeFilter is not null && !method.GetCustomAttributes<T>(inherit: true).Any(attributeFilter))
            {
                continue;
            }
            // 调用事件方法
            var result = InvokeMethod(type, method, parameters);
            if (result is true)
            {
                return true;
            }
        }
        return false;
    }

    /**
     * 带缓存地判断方法是否标注了事件特性
     * @param method 要检查的方法
     * @param T 事件特性的类型
     * @return 是否标注了事件特性
     */
    private static bool HasEventAttribute<T>(MethodInfo method) where T : Attribute
    {
        return EventMethodCache.GetOrAdd((method, typeof(T)), key => GetAttribute<T>(key.Method) is not null);
    }

    /**
     * 获取方法上标注的事件特性实例
     * @param method 要获取特性的方法
     * @param T 事件特性的类型
     * @return 特性实例或 null
     */
    private static T? GetAttribute<T>(MethodInfo method) where T : Attribute
    {
        return method.GetCustomAttribute<T>(true);
    }

    /**
     * 获取类型或方法上标注的事件特性实例，方法级特性优先于类级特性
     * @param type 要获取特性的类型
     * @param method 要获取特性的方法，可为 null（仅从类型上获取）
     * @param T 事件特性的类型
     * @return 特性实例或 null
     */
    private static T? GetAttribute<T>(Type type, MethodInfo? method = null) where T : Attribute
    {
        if (method is not null)
        {
            var methodAttribute = GetAttribute<T>(method);
            if (methodAttribute is not null)
            {
                return methodAttribute;
            }
        }
        return type.GetCustomAttribute<T>(true);
    }

    /**
     * 从插件中获取标注了事件特性的实例，方法级特性优先于类级特性
     * @param pluginState 插件状态
     * @param T 事件特性的类型
     * @return 特性实例或 null
     */
    public static T? GetAttribute<T>(PluginState? pluginState) where T : Attribute
    {
        foreach (var type in GetTypesSafe(pluginState))
        {
            // 先遍历方法，方法级特性优先
            foreach (var method in type.GetMethods(Flags))
            {
                var attribute = GetAttribute<T>(method);
                if (attribute is not null)
                {
                    return attribute;
                }
            }
            // 再从类型上获取
            var typeAttribute = GetAttribute<T>(type);
            if (typeAttribute is not null)
            {
                return typeAttribute;
            }
        }
        return null;
    }

    /**
     * 判断事件方法是否匹配游戏ID，方法级特性优先于类级特性
     */
    private static bool MatchesGameId(Type type, MethodInfo method, string? gameId)
    {
        if (gameId is null)
        {
            return true;
        }
        var attribute = GetAttribute<PacketGameIdAttribute>(type, method);
        return attribute is null || attribute.GameId == gameId;
    }

    /**
     * 调用单个事件方法
     * @param type 要调用的方法所属的类型
     * @param method 要调用的方法
     * @param parameters 事件参数
     * @return 方法返回值，参数不匹配或调用失败时返回 null
     */
    private static object? InvokeMethod(Type type, MethodInfo method, object?[] parameters)
    {
        // 尝试构建参数
        if (!TryBuildArguments(method, parameters, out var args))
        {
            return null;
        }
        try
        {
            // 静态方法直接调用
            if (method.IsStatic)
            {
                return method.Invoke(null, args);
            }
            // 实例方法需要先获取目标对象
            var target = ResolveTarget(type, method);
            return target is null ? null : method.Invoke(target, args);
        }
        catch (TargetInvocationException ex)
        {
            Log.Error(ex.InnerException ?? ex, "调用事件方法 {Type}.{Method} 失败", type.FullName, method.Name);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "调用事件方法 {Type}.{Method} 失败", type.FullName, method.Name);
        }
        return null;
    }

    /**
     * 获取实例方法的目标对象
     * @param type 要调用的方法所属的类型
     * @param method 要调用的方法
     * @return 目标对象或 null
     */
    private static object? ResolveTarget(Type type, MethodInfo method)
    {
        // 抽象类和接口不能实例化
        if (type.IsAbstract || type.IsInterface)
        {
            return null;
        }
        // 尝试获取实例
        var target = PluginState.GetInstance(type);
        if (target is null)
        {
            Log.Warning("无法获取事件方法实例: {Type}.{Method}", type.FullName, method.Name);
        }
        return target;
    }

    /**
     * 根据方法签名匹配参数
     * @param method 要调用的方法
     * @param supplied 传入的参数
     * @param args 输出参数数组
     * @return 是否成功匹配参数
     */
    private static bool TryBuildArguments(MethodInfo method, object?[] supplied, out object?[] args)
    {
        // 获取方法参数
        var parameters = method.GetParameters();
        // 初始化参数数组
        args = new object?[parameters.Length];
        // 标记已使用的参数
        var used = new bool[supplied.Length];
        // 遍历方法参数
        for (var i = 0; i < parameters.Length; i++)
        {
            // 尝试解析参数
            // ReSharper disable once InvertIf
            if (!TryResolveParameter(parameters[i], supplied, used, out args[i]))
            {
                // 参数解析失败，返回 false
                args = [];
                return false;
            }
        }
        return true;
    }

    /**
     * 解析单个参数
     * @param parameter 要解析的参数
     * @param supplied 传入的参数
     * @param used 标记已使用的参数
     * @param value 输出解析后的参数值
     * @return 是否成功解析参数
     */
    private static bool TryResolveParameter(ParameterInfo parameter, object?[] supplied, bool[] used, out object? value)
    {
        value = null;

        // ref/out 参数不能直接赋值，跳过
        if (parameter.ParameterType.IsByRef)
        {
            return false;
        }

        // 查找可赋值且未被使用的项
        var index = FindArgument(parameter.ParameterType, supplied, used);
        if (index >= 0)
        {
            // 找到可赋值且未被使用的项
            value = supplied[index];
            // 标记参数已使用
            used[index] = true;
            return true;
        }

        // 没有可赋值且未被使用的项，尝试使用默认值
        if (parameter.HasDefaultValue)
        {
            // 使用默认值
            value = parameter.DefaultValue;
            return true;
        }

        // 没有默认值时为非空值类型创建默认实例
        // ReSharper disable once InvertIf
        if (parameter.ParameterType.IsValueType && Nullable.GetUnderlyingType(parameter.ParameterType) is null)
        {
            value = Activator.CreateInstance(parameter.ParameterType);
            return true;
        }

        return false;
    }

    /**
     * 在传入参数中查找可赋值且未被使用的项
     * @param parameterType 要查找的参数类型
     * @param supplied 传入的参数
     * @param used 标记已使用的参数
     * @return 找到的参数索引或 -1
     */
    private static int FindArgument(Type parameterType, object?[] supplied, bool[] used)
    {
        for (var j = 0; j < supplied.Length; j++)
        {
            if (used[j])
            {
                continue;
            }

            var value = supplied[j];

            if (value is null)
            {
                if (!parameterType.IsValueType || Nullable.GetUnderlyingType(parameterType) is not null)
                {
                    return j;
                }
            }
            else if (parameterType.IsInstanceOfType(value))
            {
                return j;
            }
        }

        return -1;
    }

}

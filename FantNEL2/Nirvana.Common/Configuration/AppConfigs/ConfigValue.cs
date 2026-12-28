using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Nirvana.Common.Configuration.AppConfigs;

/**
 * 泛型配置项
 * 保存单个配置项的名称、默认值与当前值，支持从 JSON 反序列化为目标类型
 */
public class ConfigValue<T>(string name) : IConfigValue
{
    /**
     * 当前值
     */
    private T? _value;

    /**
     * 默认值
     */
    public required T? Default;

    /**
     * 名称是否相同_忽略大小写
     */
    public bool EqualsName(string name1)
    {
        return name.Equals(name1, StringComparison.OrdinalIgnoreCase);
    }

    /**
     * 设置值，会自动转换为指定类型，值为 null 时使用默认值
     * @param value 值
     */
    public void SetFrom(object? value)
    {
        switch (value)
        {
            case null:
                _value = Default;
                return;
            case T value1:
                _value = value1;
                return;
            case JsonNode json:
                _value = json.Deserialize<T>();
                return;
        }
    }

    /**
     * 获取配置值，为 null 时使用默认值。
     */
    private object? GetValueTo()
    {
        return _value ?? Default;
    }

    /**
     * 获取配置值，为 null 时使用默认值。
    */
    public T? GetValue()
    {
        return _value ?? Default;
    }

    /**
     * 当前值是否为默认值
     */
    public bool IsDefault()
    {
        if (Default is null)
        {
            return _value is null;
        }
        return Default.Equals(_value);
    }

    /**
     * 将当前值，追加到指定 Json 对象
     * @param jsonObj 被添加的对象
     */
    public void ToAdd(JsonObject jsonObj)
    {
        var jsonNode = GetValueTo() switch
        {
            string value => value,
            double doubleValue => doubleValue,
            float floatValue => floatValue,
            bool boolValue => boolValue,
            int intValue => intValue,
            JsonNode json => json.DeepClone(),
            null => null,
            _ => JsonSerializer.SerializeToNode(GetValueTo())
        };
        jsonObj.Add(name, jsonNode);
    }

}

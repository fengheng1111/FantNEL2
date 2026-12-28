using System;
using System.Collections.Generic;

namespace Nirvana.Main.Utils;

/**
 * URL 查询参数构建器
 * 支持从 URL 提取参数，并以 URL 编码后的键值对形式重新构建查询字符串
 */
public class QueryBuilder
{

    /**
     * 查询参数字典
     */
    private readonly Dictionary<string, string> _parameters = new();

    /**
     * 从 URL 中提取查询参数
     * @param url 包含查询参数的 URL
     * @return 包含提取参数的 QueryBuilder 实例
     */
    public static QueryBuilder FromParameters(string url)
    {
        var queryBuilder = new QueryBuilder();
        var queryStart = url.IndexOf('?');
        if (queryStart is -1)
        {
            return queryBuilder;
        }

        var queryString = url[(queryStart + 1)..];
        var parameters = queryString.Split('&');

        foreach (var param in parameters)
        {
            var parts = param.Split('=');
            if (parts.Length is 2)
            {
                queryBuilder.Add(parts[0], Uri.UnescapeDataString(parts[1]));
            }
        }

        return queryBuilder;
    }

    /**
     * 添加查询参数，已存在同名键时覆盖原值
     * @param key 查询参数键
     * @param value 查询参数值
     */
    public void Add(string key, string value)
    {
        _parameters[key] = value;
    }

    /**
     * 获取查询参数值
     * @param key 查询参数键
     * @return 查询参数值，不存在时抛出异常
     */
    public string Get(string key)
    {
        return _parameters.GetValueOrDefault(key) ?? throw new Exception("Parameter not found");
    }

    /**
     * 构建查询字符串
     * 跳过值为空的参数，并对键和值做 URL 编码
     * @return 以 & 连接的查询字符串
     */
    public string BuildQuery()
    {
        var parts = new List<string>();
        // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
        foreach (var p in _parameters)
        {
            if (string.IsNullOrEmpty(p.Value))
            {
                continue;
            }
            parts.Add($"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}");
        }
        return string.Join("&", parts);
    }

    /**
     * 转换为字符串
     * @return 查询字符串
     */
    public override string ToString()
    {
        return BuildQuery();
    }

}

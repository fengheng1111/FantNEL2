using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Nirvana.Main.Models;

/**
 * 已处理文件 MD5 集合，支持 JSON 序列化与文件读写
 */
public class EntityMd5S
{
    /**
     * 文件MD5值
     */
    [JsonPropertyName("md5s")]
    public List<string> Md5S { get; init; } = [];

    /**
     * 从 JSON 文件加载 MD5 集合，文件不存在或内容无效时返回空集合
     * @param path JSON 文件路径
     * @return MD5 集合
     */
    public static async Task<EntityMd5S> CreateByPath(string path)
    {
        // 文件不存在时视为未安装，避免首次安装时抛出异常
        if (!File.Exists(path))
        {
            return new EntityMd5S();
        }
        var json = await File.ReadAllTextAsync(path);
        // 文件为空，返回空对象
        if (string.IsNullOrWhiteSpace(json))
        {
            return new EntityMd5S();
        }
        // 解析JSON字符串，返回解析结果
        var entityMd5 = JsonSerializer.Deserialize<EntityMd5S>(json);
        // 解析失败，返回空对象
        return entityMd5 ?? new EntityMd5S();
    }

    /**
     * 添加文件MD5值
     * @param md5 文件MD5值
     */
    public void Add(string md5)
    {
        Md5S.Add(md5);
    }

    /**
     * 检查文件MD5值是否存在
     * @param md5 文件MD5值
     * @return 是否存在
     */
    public bool Contains(string? md5)
    {
        return !string.IsNullOrWhiteSpace(md5) && Md5S.Contains(md5);
    }

    /**
     * 转换为JSON字符串
     * @return JSON字符串
     */
    public string ToJsonString()
    {
        return JsonSerializer.Serialize(this);
    }

    /**
     * 保存为文件
     */
    public async Task WriteAllTextAsync(string path)
    {
        var json = ToJsonString();
        await File.WriteAllTextAsync(path, json);
    }
}

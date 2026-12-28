using System.Text.Json.Nodes;

namespace Nirvana.Common.Configuration.AppConfigs;

/**
 * 配置项统一接口
 */
public interface IConfigValue
{
    /**
     * 当前值是否为默认值
     */
    bool IsDefault();

    /**
     * 名称是否相同_忽略大小写
     */
    bool EqualsName(string name);

    /**
     * 将当前值，追加到指定 Json 对象
     * @param jsonObj 被添加的对象
     */
    void ToAdd(JsonObject jsonObj);

    /**
     * 设置值，会自动转换为指定类型，值为 null 时使用默认值
     */
    void SetFrom(object? value);

}

using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main.Entities;

/**
 * 实体列表响应基类
 */
public class EntitiesFLauncherBase<T> : EntityFLauncherResponse
{
    /**
     * 实体数据列表，对应 JSON 字段 entities
     */
    [JsonPropertyName("entities")]
    public T[]? Data { get; init; } = null;

    /**
     * 安全获取实体数据
     * @return 实体数据
     * @throws EntityX19Exception 实体数据为空
     */
    public T[] GetData()
    {
        SafeEntity();
        var errorCode = new ErrorCode(Code, GetMessage());
        return errorCode.IsNull(Data);
    }
}

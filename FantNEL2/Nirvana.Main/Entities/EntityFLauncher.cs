using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main.Entities;

/**
 * 单个实体响应
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityFLauncher<T> : EntityFLauncherResponse
{
    /**
     * 实体数据，对应 JSON 字段 entity
     */
    [JsonPropertyName("entity")]
    public T? Data { get; init; }

    /**
     * 安全获取实体数据
     * @return 实体数据
     * @throws EntityX19Exception 实体数据为空
     */
    public T GetData()
    {
        SafeEntity();
        var errorCode = new ErrorCode(Code, GetMessage());
        return errorCode.IsNull(Data);
    }

}

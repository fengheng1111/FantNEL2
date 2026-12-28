using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Common.Models;

/**
 * 基础响应实体
 */
public class BaseResponseA
{
    /**
     * 业务码
     */
    [JsonPropertyName("code")]
    public required int Code { get; init; }

    /**
     * 消息
     */
    [JsonPropertyName("message")]
    public required string Message { get; init; }
}

/**
 * 基础响应实体，可修改业务码与消息
 */
public class BaseResponse(int code, string message)
{

    /**
     * 业务码
     */
    [JsonPropertyName("code")]
    public int Code { get; set; } = code;

    /**
     * 消息
     */
    [JsonPropertyName("message")]
    public string Message { get; set; } = message;
}

/**
 * 携带数据的基础响应实体，用于异常或通用接口返回
 */
public class BaseResponseO(int code, string message, object? data = null) : BaseResponse(code, message)
{
    /**
     * 响应数据
     */
    [JsonPropertyName("data")]
    public object? Data { get; set; } = data;
}

/**
 * 泛型 API 响应实体
 */
public class ApiResponse<T> : BaseResponseA
{
    /**
     * 响应数据
     */
    [JsonPropertyName("data")]
    public T? Data { get; init; }

    /**
     * 安全获取实体数据，数据为空时抛出业务异常
     * @return 实体数据
     * @throws CodeException 实体数据为空
     */
    public T GetData()
    {
        var errorCode = new ErrorCode(Code, Message);
        return errorCode.IsNull(Data);
    }

}

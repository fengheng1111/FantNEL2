using System;
using Nirvana.Common.Models;

namespace Nirvana.Common.Utils.Errors;

/**
 * 业务异常，携带统一的响应对象
 */
public class CodeException(BaseResponseO baseResponse) : Exception(baseResponse.Message)
{
    /**
     * 异常对应的响应对象，包含业务码、消息与数据
     */
    public BaseResponseO Response { get; set; } = baseResponse;
}

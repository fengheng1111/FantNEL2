using System;
using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Common.Models.Main;

/**
 * 基础账号实体
 */
public class EntityAccountBase
{
    /**
     * 账户ID
     */
    [JsonPropertyName("id")]
    public required Guid Id { get; init; }

    /**
     * 用户ID
     */
    [JsonPropertyName("userId")]
    public string? UserId { get; set; }

    /**
     * 登录凭证
     */
    [JsonPropertyName("token")]
    public string? Token { get; set; }

    /**
     * 是否已登录账户
     * @return 是否已登录成功
     */
    public bool IsLogin()
    {
        return Token is not null && Token.Length > 3 && UserId is not null && UserId.Length > 3;
    }

    /**
     * 是否未登录账户
     * @return 是否未登录
     */
    public bool IsNotLogin()
    {
        return Token is null || UserId is null || Token.Length <= 3 || UserId.Length <= 3;
    }

    /**
     * 获取用户ID，未登录时抛出业务异常
     * @return 用户ID
     * @throws CodeException 用户ID为空
     */
    public string GetUserId()
    {
        return ErrorCodes.LogInNot.IsNullOrWhiteSpace(UserId);
    }

    /**
     * 获取登录凭证，未登录时抛出业务异常
     * @return 登录凭证
     * @throws CodeException 登录凭证为空
     */
    public string GetToken()
    {
        return ErrorCodes.LogInNot.IsNullOrWhiteSpace(Token);
    }

}

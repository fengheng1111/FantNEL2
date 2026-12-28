using System.Text.Json.Serialization;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main.Models.Main;

/**
 * 有账号密码的账户
 */
public class EntityAccountA : EntityAccountS
{

    /**
     * 账户账号
     */
    [JsonPropertyName("account")]
    public string? Account { get; init; }

    /**
     * 账户密码
     */
    [JsonPropertyName("password")]
    public string? Password { get; init; }

    /**
     * 安全获取账户账号
     * @return 账户账号
     * @throws ErrorCodes.AccountError 账户账号为空
     */
    public string GetAccount()
    {
        return ErrorCodes.AccountError.IsNullOrWhiteSpace(Account);
    }

    /**
     * 安全获取账户密码
     * @return 账户密码
     * @throws ErrorCodes.PasswordError 账户密码为空
     */
    public string GetPassword()
    {
        return ErrorCodes.PasswordError.IsNullOrWhiteSpace(Password);
    }

}

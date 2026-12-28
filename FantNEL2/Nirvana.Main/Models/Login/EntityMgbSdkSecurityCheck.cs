namespace Nirvana.Main.Models.Login;

/**
 * 网易 SDK 账号安全验证信息
 * 当 uni_sauth 返回业务码 403 时，网易要求用户完成手机短信验证，
 * 完成后需复用同一份 sAuth 重新检查
 */
public class EntityMgbSdkSecurityCheck
{
    /**
     * 业务码
     */
    public int Code { get; init; }

    /**
     * 状态文本
     */
    public string Status { get; init; } = string.Empty;

    /**
     * 服务器返回的原始指引文本
     */
    public string Message { get; init; } = string.Empty;
}

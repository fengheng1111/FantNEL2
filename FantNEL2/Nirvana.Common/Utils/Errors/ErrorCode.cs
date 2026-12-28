using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Nirvana.Common.Models;

namespace Nirvana.Common.Utils.Errors;

/**
 * 业务错误码定义
 */
public static class ErrorCodes
{
    /**
     * 通用失败
     */
    public static readonly ErrorCode Failure = new(0, "失败");
    /**
     * 成功
     */
    public static readonly ErrorCode Success = new(1, "成功");
    /**
     * 文件格式错误
     */
    public static readonly ErrorCode FileFormat = new(2, "文件格式错误");
    /**
     * 账号错误
     */
    public static readonly ErrorCode AccountError = new(3, "账号错误");
    /**
     * 密码错误
     */
    public static readonly ErrorCode PasswordError = new(4, "密码错误");
    /**
     * 登录错误
     */
    public static readonly ErrorCode LoginError = new(5, "登录错误");
    /**
     * 未找到资源
     */
    public static readonly ErrorCode NotFound = new(6, "未找到");
    /**
     * 未登录
     */
    public static readonly ErrorCode LogInNot = new(7, "未登录");
    /**
     * 未找到名称
     */
    public static readonly ErrorCode NotFoundName = new(8, "未找到名称");
    /**
     * 格式错误
     */
    public static readonly ErrorCode FormatError = new(9, "格式错误");
    /**
     * 验证码未输入
     */
    public static readonly ErrorCode CaptchaNot = new(10, "验证码未输入");
    /**
     * CRC 盐未设置
     */
    public static readonly ErrorCode CrcSaltNotSet = new(11, "CRC盐未设置");
    /**
     * 参数错误
     */
    public static readonly ErrorCode ParamError = new(12, "参数错误");
    /**
     * 未知启动器版本
     */
    public static readonly ErrorCode NotVersionByLauncher = new(13, "未知启动器版本");
    /**
     * 下载失败
     */
    public static readonly ErrorCode DownloadFailed = new(14, "下载失败");
    /**
     * 账号未找到
     */
    public static readonly ErrorCode AccountNotFound = new(15, "账号未找到");
    /**
     * 无效账号模式
     */
    public static readonly ErrorCode InvalidAccountMode = new(16, "无效账号模式");
    /**
     * 角色名称长度过短
     */
    public static readonly ErrorCode CharacterNameLength = new(17, "角色名称长度过短，请至少3个字符");
    /**
     * 服务器模组未找到
     */
    public static readonly ErrorCode ServerModsNotFound = new(18, "服务器模组未找到");
    /**
     * 版本错误
     */
    public static readonly ErrorCode VersionError = new(19, "版本错误");
    /**
     * 不支持的操作系统架构
     */
    public static readonly ErrorCode OsError = new(20, "不支持的操作系统架构");
    /**
     * Java 下载错误
     */
    public static readonly ErrorCode JavaDownloadError = new(21, "Java下载错误");
    /**
     * 不支持的处理器架构
     */
    public static readonly ErrorCode ProcessorError = new(23, "不支持的处理器架构");
    /**
     * 未找到库
     */
    public static readonly ErrorCode LibraryNotFound = new(24, "未找到库");
    /**
     * 系统错误
     */
    public static readonly ErrorCode SystemError = new(25, "系统错误");
    /**
     * 游戏启动失败
     */
    public static readonly ErrorCode GameStartFailed = new(26, "游戏启动失败");
    /**
     * 未找到 modLauncher.jar 信息
     */
    public static readonly ErrorCode ModLauncherNotFound = new(28, "未找到 modLauncher.jar 信息");
    /**
     * 没有合适的 Java 可用于安装
     */
    public static readonly ErrorCode JavaNotFound = new(29, "没有合适的Java可用于安装");
    /**
     * 解密错误
     */
    public static readonly ErrorCode DecryptError = new(30, "解密错误");
    /**
     * 网络请求超时
     */
    public static readonly ErrorCode NetworkTimeout = new(31, "网络请求超时，请稍后重试");
    /**
     * 已有相关服务启动
     */
    public static readonly ErrorCode GameStartRunning = new(32, "已有相关服务启动");
    /**
     * 涅槃账号剩余天数不足，无法添加模组
     */
    public static readonly ErrorCode NirvanaDaysInsufficient = new(34, "涅槃账号剩余天数不足，无法添加模组");
    /**
     * 涅槃账号剩余天数不足，无法进行多开任务
     */
    public static readonly ErrorCode NirvanaDaysInsufficientMulti = new(35, "涅槃账号剩余天数不足，无法进行多开任务");
    /**
     * 登录响应解析失败
     */
    public static readonly ErrorCode LoginResponseParseFailed = new(36, "登录响应解析失败");
}

/**
 * 业务错误码，可作为响应对象抛出业务异常或序列化响应
 */
public class ErrorCode(int code, string message) : BaseResponseO(code, message)
{

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @param data 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public string IsNullOrWhiteSpace([NotNull] string? argument, string? data = null)
    {
        return string.IsNullOrWhiteSpace(argument) ? throw ThrowException(data) : argument;
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @param data 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public string IsNullOrWhiteSpace<T>([NotNull] string? argument, T? data)
    {
        return string.IsNullOrWhiteSpace(argument) ? throw ThrowException(data) : argument;
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @param data 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public T IsNull<T>([NotNull] T? argument, string? data = null)
    {
        return IsNull<T, string>(argument, data);
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @param data 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public T IsNull<T, TE>([NotNull] T? argument, TE? data)
    {
        return argument ?? throw ThrowException(data);
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public List<T> IsList<T>([NotNull] List<T>? argument, string? data = null)
    {
        var list = argument ?? throw ThrowException(data);
        return list.Count is 0 ? throw ThrowException(data) : list;
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public T[] IsList<T>([NotNull] T[]? argument, string? data = null)
    {
        var list = argument ?? throw ThrowException(data);
        return list.Length is 0 ? throw ThrowException(data) : list;
    }

    /**
     * 检查数据是否为空
     * @param argument 数据
     * @return 数据
     * @throws CodeException 数据为空
     */
    public List<T> IsList<T, TE>([NotNull] List<T>? argument, TE? data)
    {
        var list = argument ?? throw ThrowException(data);
        return list.Count is 0 ? throw ThrowException(data) : list;
    }

    /**
     * 创建携带消息数据的业务异常
     * @param data 附加数据，默认 null
     * @return 业务异常
     */
    public CodeException ThrowException(string? data = null)
    {
        return ThrowException<string>(data);
    }

    /**
     * 创建携带消息数据的业务异常
     * @param data 附加数据
     * @return 业务异常
     */
    public CodeException ThrowException<T>(T? data)
    {
        var baseResponse = new BaseResponseO(Code, Message, data);
        return new CodeException(baseResponse);
    }

    /**
     * 序列化为包含业务码、消息与数据的 API 响应 JSON 字符串
     * @param data 响应数据
     * @return JSON 字符串
     */
    public string ToJsonString<T>(T? data)
    {
        var apiResponse = new ApiResponse<T>
        {
            Code = Code,
            Message = Message,
            Data = data
        };
        return JsonSerializer.Serialize(apiResponse);
    }

    /**
     * 序列化为不包含数据的 API 响应 JSON 字符串
     * @return JSON 字符串
     */
    public string ToJsonString()
    {
        return ToJsonString<string?>(null);
    }

}

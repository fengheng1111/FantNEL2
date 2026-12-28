using System;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main;

/**
 * 平台相关操作钩子，由控制台宿主在启动时注册
 */
public static class PlatformActions
{
    /**
     * 打开网页钩子，参数为绝对Url；未注册时调用 OpenUrl 会抛出异常
     */
    private static Action<string>? _openUrl;

    /**
     * 注册打开网页钩子
     * @param action 打开网页的实现，参数为绝对Url
     */
    public static void SetOpenUrl(Action<string> action)
    {
        _openUrl = action;
    }

    /**
     * 打开指定网页
     * @param url 网页Url
     * @throws Exception 未注册打开网页钩子时抛出（ErrorCodes.Failure）
     */
    public static void OpenUrl(string url)
    {
        var result = ErrorCodes.Failure.IsNull(_openUrl, url);
        result.Invoke(url);
    }

}

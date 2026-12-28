using System;
using System.IO;
using Serilog.Sinks.SystemConsole.Themes;

namespace Nirvana.Services.Utils.ViewLogger;

/**
 * 自定义 Serilog 控制台主题
 * 仅将次要文本与三级文本着色为指定颜色，其余样式恢复控制台默认颜色
 * @param color 次要文本使用的控制台颜色
 */
public class CustomConsoleTheme(ConsoleColor color) : ConsoleTheme
{
    /**
     * 重置样式时不需要输出额外字符（直接调用 Console.ResetColor）
     */
    protected override int ResetCharCount => 0;

    /**
     * 不支持样式缓冲，直接修改控制台前景色
     */
    public override bool CanBuffer => false;

    /**
     * 根据日志样式设置控制台前景色
     * @param output 日志输出流（未使用）
     * @param style 日志样式
     * @return 输出的控制字符数（固定为 0）
     */
    public override int Set(TextWriter output, ConsoleThemeStyle style)
    {
        switch (style)
        {
            case ConsoleThemeStyle.TertiaryText or ConsoleThemeStyle.SecondaryText:
                Console.ForegroundColor = color;
                break;
            default:
                Console.ResetColor();
                break;
        }

        return 0;
    }

    /**
     * 恢复控制台默认颜色
     * @param output 日志输出流（未使用）
     */
    public override void Reset(TextWriter output)
    {
        Console.ResetColor();
    }
}

using System;
using System.Text;
using Nirvana.Common.Utils;
using Serilog;
using Serilog.Events;

namespace Nirvana.Services.Utils.ViewLogger;

/**
 * 日志配置
 * 在 Serilog 默认配置基础上按日志级别着色输出到控制台，并写入内存日志接收器
 */
public class Logger : LoggerConfiguration
{

    /**
     * 为指定日志级别添加带颜色的控制台输出
     * @param level 日志级别
     * @param color 该级别使用的控制台前景色
     */
    private void SetColor(LogEventLevel level, ConsoleColor color)
    {
        WriteTo.Logger(lc => lc.Filter.ByIncludingOnly(evt => evt.Level == level).WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss}] {Message:lj}{NewLine}{Exception}", theme: new CustomConsoleTheme(color)));
    }

    /**
     * 初始化全局 Serilog 日志记录器
     * 桌面端将控制台输出设为 UTF-8，并注册各级别彩色输出与内存日志接收器
     */
    public static void LogoInit()
    {
        // 桌面端将控制台输出编码统一为 UTF-8，避免中文乱码（Windows 下重定向输出可能按 GBK 编码而被终端误读）
        if (Tools.IsDesktop())
        {
            Console.OutputEncoding = Encoding.UTF8;
        }

        // 配置 Serilog 日志记录
        var logger = new Logger();
        logger.MinimumLevel.Information();
        logger.SetColor(LogEventLevel.Information, ConsoleColor.Yellow);
        logger.SetColor(LogEventLevel.Warning, ConsoleColor.DarkYellow);
        logger.SetColor(LogEventLevel.Error, ConsoleColor.Red);
        logger.SetColor(LogEventLevel.Fatal, ConsoleColor.DarkRed);
        logger.SetColor(LogEventLevel.Debug, ConsoleColor.Cyan);
        logger.WriteTo.Sink(InMemorySink.Instance);
        Log.Logger = logger.CreateLogger();
    }
}

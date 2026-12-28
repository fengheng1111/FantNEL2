using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Nirvana.Common.Utils;

/**
 * 进程与命令工具
 */
public static class ProcessUtil
{
    /**
     * 在 PATH 中查找命令，避免额外启动进程
     * @param command 命令名称
     * @return 命令的完整路径，未找到时返回 null
     */
    public static string? FindCommandPath(string command)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }
        // ReSharper disable once LoopCanBeConvertedToQuery
        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var filePath = Path.Combine(directory, command);
            if (File.Exists(filePath))
            {
                return filePath;
            }
        }
        return null;
    }

    /**
     * 以提权方式执行命令
     * GUI 进程没有终端可供 sudo 读取密码，先尝试免密 sudo，失败时由调用方改用 pkexec
     * @param fileName 提权程序（sudo、pkexec）
     * @param arguments 命令与参数
     * @return 是否执行成功与错误输出
     */
    public static async Task<(bool Success, string Error)> RunPrivilegedAsync(string fileName, params string[] arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo(fileName)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            foreach (var argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return (false, "无法启动进程");
            }
            // 安装类命令输出较多，标准输出与错误输出需并发读取，避免缓冲区写满导致死锁
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await Task.WhenAll(outputTask, errorTask);
            await process.WaitForExitAsync();
            if (process.ExitCode is 0)
            {
                return (true, string.Empty);
            }
            var error = errorTask.Result;
            return (false, string.IsNullOrWhiteSpace(error) ? $"退出码 {process.ExitCode}" : error.Trim());
        }
        catch (Exception e)
        {
            return (false, e.Message);
        }
    }
}

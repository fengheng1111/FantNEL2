using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Nirvana.Common.Utils;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace Nirvana.Services.Utils.ViewLogger;

/**
 * 内存日志接收器
 * 将日志格式化后保存在内存队列中供前端查看，并同步追加写入按天划分的日志文件
 */
public class InMemorySink : ILogEventSink
{
    /**
     * 全局单例，供 Serilog 与日志查询接口共用
     */
    public static readonly InMemorySink Instance = new();

    private const int MaxLogs = 260; // 内存中最多保留的日志条数
    /**
     * 内存中展示的日志格式模板
     */
    private const string OutputTemplate = "[{Level}] [{Timestamp:HH:mm:ss}] {Message:lj}{NewLine}{Exception}";
    /**
     * 日志文件的格式模板
     */
    private const string FileOutputTemplate = "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{Level}] {Message:lj}{NewLine}{Exception}";
    /**
     * 内存日志格式化器
     */
    private readonly MessageTemplateTextFormatter _formatter = new(OutputTemplate);
    /**
     * 文件日志格式化器
     */
    private readonly MessageTemplateTextFormatter _fileFormatter = new(FileOutputTemplate);
    private readonly ConcurrentQueue<string> _logs = new(); // 线程安全队列，保证日志先进先出
    private readonly object _fileLock = new(); // 文件写入锁，保证多线程下日志文件安全追加
    private int _logsCount; // 当前日志条数，通过 Interlocked 原子操作维护
    private StreamWriter? _writer; // 当前日志文件写入器，按天切换
    private DateOnly _writerDate; // 当前写入器对应的日期

    /**
     * 接收日志事件，写入内存队列并同步追加到日志文件
     * @param logEvent 日志事件
     */
    public void Emit(LogEvent logEvent)
    {
        // 格式化日志
        using var writer = new StringWriter();
        _formatter.Format(logEvent, writer);
        // 添加到队列
        _logs.Enqueue(writer.ToString().TrimEnd());
        // 超出上限时淘汰最旧的一条，避免整批清空导致日志瞬间丢失
        if (Interlocked.Increment(ref _logsCount) > MaxLogs && _logs.TryDequeue(out _))
        {
            Interlocked.Decrement(ref _logsCount);
        }
        // 同步写入日志文件
        WriteToFile(logEvent);
    }

    /**
     * 将日志追加写入日志文件，按天生成文件
     * @param logEvent 日志事件
     */
    private void WriteToFile(LogEvent logEvent)
    {
        try
        {
            var date = DateOnly.FromDateTime(logEvent.Timestamp.LocalDateTime);
            using var buffer = new StringWriter();
            _fileFormatter.Format(logEvent, buffer);
            var line = buffer.ToString();
            lock (_fileLock)
            {
                // 首次写入或跨天时切换到新的日志文件
                if (_writer is null || _writerDate != date)
                {
                    _writer?.Dispose();
                    Directory.CreateDirectory(PathUtil.LogsPath);
                    var filePath = Path.Combine(PathUtil.LogsPath, $"fantnel2-{date:yyyy-MM-dd}.log");
                    _writer = new StreamWriter(filePath, append: true, Encoding.UTF8) { AutoFlush = true };
                    _writerDate = date;
                }
                _writer.Write(line);
            }
        }
        catch
        {
            // 日志文件写入失败不影响业务流程，直接忽略
        }
    }

    /**
     * 获取所有日志
     * @return 所有日志的枚举集合，按最新到旧的顺序
     */
    public static IEnumerable<string> GetLogs()
    {
        return Instance._logs.Reverse(); // 倒序输出
    }

    /**
     * 清空所有日志
     */
    public static void Clear()
    {
        Instance._logs.Clear();
        // 清空队列的同时重置计数，保持两者一致
        Interlocked.Exchange(ref Instance._logsCount, 0);
    }
}

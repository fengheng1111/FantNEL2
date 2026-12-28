using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;
using SharpSevenZip;
using Serilog;

namespace Nirvana.Main.Utils;

/**
 * 压缩包解压工具
 * Windows 使用 SharpSevenZip 原生 7z 库，其他平台使用 SharpCompress 纯托管实现
 */
public static class CompressionUtil
{
    /**
     * 解压缓冲区大小
     */
    private const int BufferSize = 81920;

    /**
     * 解压压缩包
     * @param compressedPath 压缩包路径
     * @param extractPath 解压路径
     * @param onExtracting 解压进度回调
     */
    public static async Task ExtractCompressedFileAsync(string compressedPath, string extractPath, Action<int>? onExtracting = null)
    {
        // SharpSevenZip 依赖原生 7z 库，仅 Windows 可用
        if (OperatingSystem.IsWindows())
        {
            await ExtractBySharpSevenZipAsync(compressedPath, extractPath, onExtracting);
            return;
        }
        // Android、iOS 等平台没有 7z 原生库，使用纯托管实现
        await Task.Run(() => ExtractBySharpCompress(compressedPath, extractPath, onExtracting));
    }

    /**
     * 使用 SharpSevenZip（原生 7z 库）解压
     */
    private static async Task ExtractBySharpSevenZipAsync(string compressedPath, string extractPath, Action<int>? onExtracting)
    {
        using var extractor = new SharpSevenZipExtractor(compressedPath);
        // 订阅进度事件
        extractor.Extracting += (_, args) =>
        {
            // 将进度值回调给调用方
            onExtracting?.Invoke(args.PercentDone);
        };
        await extractor.ExtractArchiveAsync(extractPath);
    }

    /**
     * 使用 SharpCompress（纯托管）解压
     */
    private static void ExtractBySharpCompress(string compressedPath, string extractPath, Action<int>? onExtracting)
    {
        Directory.CreateDirectory(extractPath);
        // 7z 不支持流式读取，必须使用 Archive API
        if (ArchiveFactory.IsArchive(compressedPath, ReaderOptions.ForFilePath, out var archiveType))
        {
            if (archiveType is ArchiveType.SevenZip)
            {
                ExtractSevenZip(compressedPath, extractPath, onExtracting);
                return;
            }
            // 部分 jar（如 Maven 打包的目录条目带 deflate 数据）会让 SharpCompress 流式 Reader
            // 在目录条目处错位，导致后续条目全部丢失，zip/jar 改用系统 ZipArchive 读取
            if (archiveType is ArchiveType.Zip)
            {
                ExtractZip(compressedPath, extractPath, onExtracting);
                return;
            }
        }
        // tar.gz 等格式使用流式 Reader API
        ExtractByReader(compressedPath, extractPath, onExtracting);
    }

    /**
     * 解压 zip、jar 压缩包
     */
    private static void ExtractZip(string compressedPath, string extractPath, Action<int>? onExtracting)
    {
        using var compressedStream = File.OpenRead(compressedPath);
        using var archive = new ZipArchive(compressedStream, ZipArchiveMode.Read);
        var totalSize = 0L;
        foreach (var entry in archive.Entries)
        {
            totalSize += entry.Length;
        }
        var extractedSize = 0L;
        var lastPercent = -1;
        var buffer = new byte[BufferSize];
        foreach (var entry in archive.Entries)
        {
            // 跳过目录
            if (string.IsNullOrEmpty(entry.Name) || IsDirectoryKey(entry.FullName))
            {
                continue;
            }
            using var input = entry.Open();
            var entryBase = extractedSize;
            extractedSize += WriteEntryFile(input, buffer, extractPath, entry.FullName, written =>
            {
                if (totalSize <= 0)
                {
                    return;
                }
                // 保留 100 用于解压完成
                var percent = (int)Math.Min(99, (entryBase + written) * 100 / totalSize);
                if (percent == lastPercent)
                {
                    return;
                }
                lastPercent = percent;
                onExtracting?.Invoke(percent);
            });
        }
        onExtracting?.Invoke(100);
    }

    /**
     * 解压 7z 压缩包
     */
    private static void ExtractSevenZip(string compressedPath, string extractPath, Action<int>? onExtracting)
    {
        using var archive = ArchiveFactory.OpenArchive(compressedPath, ReaderOptions.ForFilePath);
        // 解压前总大小，用于计算进度
        var totalSize = archive.TotalUncompressedSize;
        using var reader = archive.ExtractAllEntries();
        ExtractReaderEntries(reader, extractPath, totalSize, onExtracting, extractedSize => extractedSize);
    }

    /**
     * 使用流式 Reader 解压 tar.gz 等非 zip、7z 格式的压缩包
     */
    private static void ExtractByReader(string compressedPath, string extractPath, Action<int>? onExtracting)
    {
        using var compressedStream = File.OpenRead(compressedPath);
        // 进度回调是同步调用，且一定早于 compressedStream 释放；
        // 用普通局部变量持有引用，避免闭包直接捕获 using 变量
        var readingStream = compressedStream;
        // 按压缩包读取进度计算进度
        var totalSize = readingStream.Length;
        using var reader = ReaderFactory.OpenReader(readingStream, ReaderOptions.ForExternalStream);
        ExtractReaderEntries(reader, extractPath, totalSize, onExtracting, _ => readingStream.Position);
    }

    /**
     * 遍历并解压 Reader 中的文件条目，跳过目录与符号链接
     * @param reader 压缩包 Reader
     * @param extractPath 解压路径
     * @param totalSize 总大小，用于计算进度，不大于 0 时不上报进度
     * @param onExtracting 解压进度回调
     * @param getProgressValue 根据已处理字节数计算当前进度值
     */
    private static void ExtractReaderEntries(IReader reader, string extractPath, long totalSize,
        Action<int>? onExtracting, Func<long, long> getProgressValue)
    {
        var extractedSize = 0L;
        var lastPercent = -1;
        var buffer = new byte[BufferSize];
        while (reader.MoveToNextEntry())
        {
            var entry = reader.Entry;
            // 跳过目录和符号链接
            if (entry.IsDirectory || entry.LinkTarget is not null || IsDirectoryKey(entry.Key))
            {
                continue;
            }
            using var input = reader.OpenEntryStream();
            var entryBase = extractedSize;
            extractedSize += WriteEntryFile(input, buffer, extractPath, entry.Key, written =>
            {
                if (totalSize <= 0)
                {
                    return;
                }
                // 保留 100 用于解压完成
                var percent = (int)Math.Min(99, getProgressValue(entryBase + written) * 100 / totalSize);
                if (percent == lastPercent)
                {
                    return;
                }
                lastPercent = percent;
                onExtracting?.Invoke(percent);
            });
        }
        onExtracting?.Invoke(100);
    }

    /**
     * 写入一个压缩包条目
     * 先写同目录下的唯一临时文件，再原子重命名替换目标：Android 外部存储（FUSE）在目标
     * 已存在时 File.Create 可能返回 EEXIST(IO_FileExists_Name)，而 rename 不会触发该问题，
     * 同时也能覆盖同名文件、替换符号链接本身
     * @param input 条目流
     * @param buffer 读取缓冲区
     * @param extractPath 解压路径
     * @param entryKey 压缩包条目路径
     * @param onProgress 已写入字节数回调
     * @return 写入的字节数
     */
    private static long WriteEntryFile(Stream input, byte[] buffer, string extractPath, string? entryKey,
        Action<long>? onProgress)
    {
        var targetPath = GetEntryPath(extractPath, entryKey);
        EnsureDirectory(Path.TrimEndingDirectorySeparator(Path.GetFullPath(extractPath)),
            Path.GetDirectoryName(targetPath)!);
        var parentPath = Path.GetDirectoryName(targetPath)!;
        var tempPath = Path.Combine(parentPath, $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");
        var written = 0L;
        try
        {
            using (var output = File.Create(tempPath))
            {
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    written += read;
                    onProgress?.Invoke(written);
                }
            }
            ReplaceEntryFile(tempPath, targetPath);
            return written;
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /**
     * 获取条目的目标路径
     * @param extractPath 解压路径
     * @param entryKey 压缩包条目路径
     * @return 条目完整路径
     */
    private static string GetEntryPath(string extractPath, string? entryKey)
    {
        if (string.IsNullOrEmpty(entryKey))
        {
            throw new InvalidDataException("压缩包条目缺少文件名");
        }
        var rootPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(extractPath));
        // 兼容以反斜杠分隔的条目，避免在 Unix 下生成带 \ 的文件名
        var normalizedKey = entryKey.Replace('\\', Path.DirectorySeparatorChar);
        var targetPath = Path.GetFullPath(Path.Combine(rootPath, normalizedKey));
        // 防止条目路径穿越到解压目录之外
        return targetPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? targetPath : throw new InvalidDataException($"压缩包条目路径非法: {entryKey}");
    }

    /**
     * 判断条目是否为目录
     * 部分 7z 条目不设置目录属性，仅以结尾的路径分隔符表示目录
     * @param entryKey 压缩包条目路径
     * @return 是否为目录
     */
    private static bool IsDirectoryKey(string? entryKey)
    {
        return entryKey is not null && (entryKey.EndsWith('/') || entryKey.EndsWith('\\'));
    }

    /**
     * 用临时文件替换目标条目
     * @param tempPath 临时文件路径
     * @param targetPath 目标路径
     */
    private static void ReplaceEntryFile(string tempPath, string targetPath)
    {
        try
        {
            // 同目录 rename，覆盖已存在的文件并替换符号链接本身
            File.Move(tempPath, targetPath, true);
        }
        catch (IOException)
        {
            // 目标是目录时 rename 失败，清理冲突后重试
            RemoveConflict(targetPath);
            File.Move(tempPath, targetPath, true);
        }
    }

    /**
     * 逐级创建目录，父级路径上存在同名文件时删除该文件
     * @param rootPath 解压根目录
     * @param directoryPath 目标目录
     */
    private static void EnsureDirectory(string rootPath, string directoryPath)
    {
        if (!directoryPath.StartsWith(rootPath + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            Directory.CreateDirectory(directoryPath);
            return;
        }
        var current = rootPath;
        var relativePath = directoryPath[rootPath.Length..];
        foreach (var part in relativePath.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, part);
            if (File.Exists(current))
            {
                File.Delete(current);
            }
        }
        Directory.CreateDirectory(directoryPath);
    }

    /**
     * 删除占用目标路径的文件或目录
     * @param path 目标路径
     */
    private static void RemoveConflict(string path)
    {
        if (Directory.Exists(path))
        {
            Log.Warning("解压时目标路径被目录占用，已删除后重建：{Path}", path);
            Directory.Delete(path, true);
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    /**
     * 删除临时文件，失败时只记录日志
     * @param path 临时文件路径
     */
    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "删除解压临时文件失败：{Path}", path);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Serilog;

namespace Nirvana.Common.Utils;

/**
 * 文件与目录操作工具
 */
public static class FileUtil
{
    /**
     * 计算文件的MD5哈希值
     * @param path 文件路径
     * @return 文件的MD5哈希值（大写十六进制）
     */
    public static string ComputeMd5FromFile(string path)
    {
        using var inputStream = File.OpenRead(path);
        using var mD = MD5.Create();
        return Convert.ToHexString(mD.ComputeHash(inputStream)).ToUpperInvariant();
    }

    /**
     * 按文件名匹配两个目录中的文件，用提供替换的目录中的文件覆盖被替换目录中的同名文件
     * @param sourcePath 被替换文件所在目录（如游戏 libraries 目录）
     * @param dirPath 提供替换文件的目录（如登录补丁解包目录）
     * @param searchPattern 匹配文件模式
     * @param replaceAction 替换后的回调，参数依次为提供替换的文件路径与被替换的文件路径
     * @param compareContent 是否比对内容，为 true 时内容一致的文件不替换
     */
    public static void ReplaceFilesByFileName(string sourcePath, string dirPath, string searchPattern = "*", Action<string, string>? replaceAction = null, bool compareContent = false)
    {
        // 获取文件列表
        var fileList = Directory.GetFiles(dirPath, searchPattern, SearchOption.AllDirectories);
        // 获取源目录文件列表
        var librariesList = Directory.GetFiles(sourcePath, searchPattern, SearchOption.AllDirectories);
        // 遍历所有文件
        foreach (var filePath in fileList)
        {
            // 获取文件名
            var fileName = Path.GetFileName(filePath);
            foreach (var libraryPath in librariesList)
            {
                // 获取源目录文件名
                var libraryFileName = Path.GetFileName(libraryPath);
                // 检查文件名是否匹配
                // ReSharper disable once InvertIf
                if (libraryFileName.Equals(fileName))
                {
                    // 内容一致时跳过，避免重复写入
                    // ReSharper disable once InvertIf
                    if (compareContent && ComputeMd5FromFile(filePath).Equals(ComputeMd5FromFile(libraryPath), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    // 替换文件
                    File.Copy(filePath, libraryPath, true);
                    // 调用替换操作
                    replaceAction?.Invoke(filePath, libraryPath);
                }
            }
        }
    }

    /**
     * 将源目录中匹配的文件复制到目标目录，不保留子目录结构
     * @param srcDir 源目录路径
     * @param destDir 目标目录路径
     * @param searchPattern 匹配文件模式
     * @param searchOption 搜索范围，默认递归所有子目录
     */
    public static void CopyDirectory(string srcDir, string destDir, string searchPattern = "*", SearchOption searchOption = SearchOption.AllDirectories)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(srcDir, searchPattern, searchOption))
        {
            var target = Path.Combine(destDir, Path.GetFileName(file));
            File.Copy(file, target, true);
        }
    }

    /**
     * 按原目录结构覆盖复制目录内容到目标目录，同名文件会被覆盖
     * @param srcDir 源目录路径
     * @param destDir 目标目录路径
     * @param excludeDirNames 需要跳过的一级子目录名称，如 mods
     */
    public static void OverlayDirectory(string srcDir, string destDir, params string[] excludeDirNames)
    {
        if (!Directory.Exists(srcDir))
        {
            return;
        }
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(srcDir))
        {
            File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
        }
        foreach (var dir in Directory.GetDirectories(srcDir))
        {
            var dirName = Path.GetFileName(dir);
            if (Array.Exists(excludeDirNames, name => name.Equals(dirName, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            OverlayDirectory(dir, Path.Combine(destDir, dirName), excludeDirNames);
        }
    }

    /**
     * 设置 JDK 目录下可执行文件的权限
     * 压缩包解压不会保留执行位，lib/jspawnhelper 不可执行时 Java 无法启动子进程
     * @param javaPath java 可执行文件路径
     */
    public static void SetUnixJdkPermissions(string javaPath)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }
        var binPath = Path.GetDirectoryName(javaPath);
        var jdkHome = binPath is null ? null : Path.GetDirectoryName(binPath);
        var paths = new List<string>();
        // bin 下的所有工具都需要执行权限
        if (binPath is not null && Directory.Exists(binPath))
        {
            paths.AddRange(Directory.GetFiles(binPath));
        }
        // jspawnhelper、jexec 是 Java 启动子进程所需的辅助程序
        if (jdkHome is not null)
        {
            // ReSharper disable once LoopCanBeConvertedToQuery
            foreach (var name in new[] { "jspawnhelper", "jexec" })
            {
                var path = Path.Combine(jdkHome, "lib", name);
                if (File.Exists(path))
                {
                    paths.Add(path);
                }
            }
        }
        Chmod755([.. paths]);
    }

    /**
     * 为多个文件添加执行权限
     * @param paths 文件路径
     */
    private static void Chmod755(params string[] paths)
    {
        if (paths.Length is 0)
        {
            return;
        }
        try
        {
            var processStartInfo = new ProcessStartInfo("chmod");
            processStartInfo.ArgumentList.Add("755");
            foreach (var path in paths)
            {
                processStartInfo.ArgumentList.Add(path);
            }
            Process.Start(processStartInfo)?.WaitForExit();
        }
        catch (Exception e)
        {
            Log.Warning(e, "警告：使用 chmod 设置权限时出错");
        }
    }

}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Main.Connection.Yggdrasil;

/**
 * 游戏验证资源 MD5 映射
 * 从认证核心目录中提取 bootstrap 与 dat 文件的 MD5，用于构建游戏验证档案
 */
public static class Md5Mapping
{
    /**
     * 已知的 bootstrap 文件前缀
     */
    private static readonly string[] KnownBootstraps = [
        "launchwrapper-",
        "modlauncher-",
        "loader-"
    ];

    /**
     * 从认证核心目录扫描 dat 文件与 bootstrap 文件，计算游戏版本的 Md5Pair
     * @param authCorePath 认证核心目录路径
     * @return bootstrap 与 dat 文件的 MD5 组合
     */
    public static Md5Pair GetMd5FromGameVersion(string authCorePath)
    {
        // 取首个找到的 dat 文件计算 md5 值
        var datFileMd5 = string.Empty;
        foreach (var datFilePath in Directory.GetFiles(authCorePath, "*.dat", SearchOption.AllDirectories))
        {
            datFileMd5 = FileUtil.ComputeMd5FromFile(datFilePath);
            break;
        }

        // 遍历所有 jar 文件，对名称匹配已知前缀的 bootstrap 文件计算 md5 值
        var bootstrapMd5 = string.Empty;
        var bootstrapList = new List<string>();
        foreach (var datFilePath in Directory.GetFiles(authCorePath, "*.jar", SearchOption.AllDirectories))
        {
            var fileName = Path.GetFileName(datFilePath);
            if (KnownBootstraps.Any(fileName.StartsWith))
            {
                bootstrapMd5 = FileUtil.ComputeMd5FromFile(datFilePath);
            }
            bootstrapList.Add(fileName);
        }

        // 未匹配到已知 bootstrap 文件时，从所有 jar 文件名中随机选一个作为 bootstrapMd5（实际保存的是文件名而非 MD5）
        if (string.IsNullOrWhiteSpace(bootstrapMd5) && bootstrapList.Count > 0)
        {
            bootstrapMd5 = bootstrapList.OrderBy(_ => Random.Shared.Next()).FirstOrDefault();
        }

        // 任一 MD5 为空视为检测失败，抛出异常
        if (string.IsNullOrWhiteSpace(datFileMd5) || string.IsNullOrWhiteSpace(bootstrapMd5))
        {
            throw ErrorCodes.ModLauncherNotFound.ThrowException();
        }

        return new Md5Pair(bootstrapMd5, datFileMd5);
    }

    /**
     * bootstrap 与 dat 文件的 MD5 组合
     * @param bootstrapMd5 bootstrap 文件的 MD5
     * @param datFileMd5 dat 文件的 MD5
     */
    public class Md5Pair(string bootstrapMd5, string datFileMd5)
    {
        /**
         * bootstrap 文件的 MD5（未匹配到已知 bootstrap 时为随机选取的 jar 文件名）
         */
        public readonly string BootstrapMd5 = bootstrapMd5;
        /**
         * dat 文件的 MD5
         */
        public readonly string DatFileMd5 = datFileMd5;
    }

}

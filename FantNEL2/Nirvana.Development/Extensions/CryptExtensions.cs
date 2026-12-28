using System;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;

namespace Nirvana.Development.Extensions;

/**
 * 加密相关扩展方法
 */
public static class CryptExtensions
{
    /**
     * 计算 Minecraft 风格的 SHA1 服务器哈希（字节反转后转为小写十六进制并去掉前导 0）
     * @param data 待计算数据的流
     * @return 十六进制哈希字符串，负数结果带负号
     */
    public static string ToSha1(this MemoryStream data)
    {
        using var sha = SHA1.Create();
        var array = sha.ComputeHash(data);
        Array.Reverse(array);
        var bigInteger = new BigInteger(array);
        if (bigInteger < 0L)
        {
            return "-" + (-bigInteger).ToString("x").TrimStart('0');
        }

        return bigInteger.ToString("x").TrimStart('0');
    }
}

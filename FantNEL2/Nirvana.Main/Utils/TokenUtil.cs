using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Nirvana.Main.Utils;

/**
 * HTTP 请求签名 Token 生成工具
 * 将请求路径、请求体与用户令牌拼接后按固定算法生成签名 Token，用于请求头 user-token
 */
public static class TokenUtil
{
    /**
     * 签名盐值
     */
    private const string Salt = "0eGsBkhl";

    /**
     * 参与 Base64 编码的截断长度(字节)
     */
    private const int Base64InputLength = 12;

    /**
     * 计算请求签名 Token
     * @param requestPath 请求路径
     * @param sendBody 请求体字符串
     * @param userToken 用户令牌
     * @return 签名 Token
     */
    public static string Compute(string requestPath, string sendBody, string userToken)
    {
        return ComputeToken(requestPath, Encoding.UTF8.GetBytes(sendBody), userToken);
    }

    /**
     * 计算请求签名 Token
     * @param requestPath 请求路径
     * @param requestBody 请求体字节数组
     * @param userToken 用户令牌
     * @return 签名 Token
     */
    private static string ComputeToken(string requestPath, byte[] requestBody, string userToken)
    {
        var path = NormalizePath(requestPath);

        // 1. 拼接签名源串
        var source = ConcatBytes(
            Encoding.UTF8.GetBytes(userToken.ToMd5Hex()),
            requestBody,
            Encoding.UTF8.GetBytes(Salt),
            Encoding.UTF8.GetBytes(path));

        // 2. 源串 MD5(32 位小写十六进制)
        var md5Hex = source.ToMd5Hex();

        // 3. 字符展开为比特流后循环左移 6 位
        var rotatedBits = RotateLeft(ToBinaryString(md5Hex), 6);

        // 4. 逐字节异或
        var md5Bytes = Encoding.UTF8.GetBytes(md5Hex);
        XorWithBits(md5Bytes, rotatedBits);

        // 5. 对前 12 字节做 Base64 编码并追加 "1",再把 '+'、'/' 替换为 'm'、'o'
        var token = Convert.ToBase64String(md5Bytes, 0, Base64InputLength) + "1";
        return token.Replace('+', 'm').Replace('/', 'o');
    }

    /**
     * 确保路径以 '/' 开头
     */
    private static string NormalizePath(string requestPath) => requestPath.StartsWith('/') ? requestPath : "/" + requestPath;

    /**
     * 将字符串中每个字符的 ASCII 值展开为 8 位二进制(高位在前)
     */
    private static string ToBinaryString(string text)
    {
        var sb = new StringBuilder(text.Length * 8);
        foreach (var ch in text)
        {
            sb.Append(Convert.ToString(ch, 2).PadLeft(8, '0'));
        }
        return sb.ToString();
    }

    /**
     * 二进制串循环左移 offset 位
     */
    private static string RotateLeft(string bits, int offset)
        => bits[offset..] + bits[..offset];

    /**
     * 把比特流按 8 位一组还原成字节,依次异或到 data 的每个字节上
     */
    private static void XorWithBits(byte[] data, string bits)
    {
        for (var i = 0; i < data.Length; i++)
        {
            data[i] ^= ParseByte(bits, i * 8);
        }
    }

    /**
     * 从 bits 的 start 处取 8 个字符,按高位在前解析为一个字节
     */
    private static byte ParseByte(string bits, int start)
    {
        byte value = 0;
        for (var i = 0; i < 8; i++)
        {
            if (bits[start + i] == '1')
            {
                value |= (byte)(1 << (7 - i));
            }
        }
        return value;
    }

    /**
     * 按顺序拼接多个字节数组
     * @param parts 待拼接的字节数组
     * @return 拼接后的字节数组
     */
    private static byte[] ConcatBytes(params byte[][] parts)
    {
        var totalLength = parts.Sum(part => part.Length);

        var result = new byte[totalLength];
        var offset = 0;
        foreach (var part in parts)
        {
            Buffer.BlockCopy(part, 0, result, offset, part.Length);
            offset += part.Length;
        }
        return result;
    }

    extension(byte[] bytes)
    {
        /**
         * 计算 bytes 的 MD5,返回 32 位小写十六进制字符串
         */
        private string ToMd5Hex() => MD5.HashData(bytes).ToHexLower();

        /**
         * 转换 bytes 为小写十六进制字符串
         */
        private string ToHexLower() => Convert.ToHexString(bytes).ToLowerInvariant();
    }

    extension(string text)
    {
        /**
         * 计算 text 的 MD5,返回 32 位小写十六进制字符串
         */
        private string ToMd5Hex() => string.IsNullOrEmpty(text) ? string.Empty : Encoding.UTF8.GetBytes(text).ToMd5Hex();
    }
}

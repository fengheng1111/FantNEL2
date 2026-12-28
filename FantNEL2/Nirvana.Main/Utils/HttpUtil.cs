using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Nirvana.Main.Utils;

/**
 * 盒子 HTTP 接口请求体加解密工具
 * 使用 AES-128-CBC（无填充、零字节补齐），密文结构为 16 字节 IV + 密文 + 1 字节密钥索引
 */
public static class HttpUtil
{
    /**
     * 候选 AES 密钥，逗号分隔的 16 个 16 字节 ASCII 密钥
     */
    private const string SKeys = "MK6mipwmOUedplb6,OtEylfId6dyhrfdn,VNbhn5mvUaQaeOo9,bIEoQGQYjKd02U0J,fuaJrPwaH2cfXXLP,LEkdyiroouKQ4XN1,jM1h27H4UROu427W,DhReQada7gZybTDk,ZGXfpSTYUvcdKqdY,AZwKf7MWZrJpGR5W,amuvbcHw38TcSyPU,SI4QotspbjhyFdT0,VP4dhjKnDGlSJtbB,UXDZx4KhZywQ2tcn,NIK73ZNvNqzva4kd,WeiW7qU766Q1YQZI";

    /**
     * 创建无填充的 AES 实例，由调用方自行指定密钥与 IV
     */
    private static Aes Aes
    {
        get
        {
            var tempAes = Aes.Create();
            tempAes.Padding = PaddingMode.None;

            return tempAes;
        }
    }

    /**
     * 解析 SKeys 得到的密钥数组，下标对应密钥索引
     */
    private static byte[][] HttpKeys
    {
        get
        {
            return
            [
                .. SKeys
                    .Split(',')
                    .Select(keys => Encoding.GetEncoding("us-ascii").GetBytes(keys))
            ];
        }
    }

    /**
     * 加密 HTTP 请求体
     * 在原文后附加固定 IV 并补零到 16 字节对齐，随机选择密钥用 AES-128-CBC 加密，
     * 返回 IV + 密文 + 密钥索引
     * @param bodyIn 原始请求体
     * @return 加密后的字节数组
     */
    public static byte[] HttpEncrypt(byte[] bodyIn)
    {
        var body = new byte[(int)Math.Ceiling((double)(bodyIn.Length + 16) / 16) * 16];
        Array.Copy(bodyIn, body, bodyIn.Length);

        var initVector = Encoding.GetEncoding("us-ascii").GetBytes("szkgpbyimxavqjcn");

        for (var i = 0; i < initVector.Length; i++)
        {
            body[i + bodyIn.Length] = initVector[i];
        }

        var keyIndex = (byte)((Random.Shared.Next(0, HttpKeys.Length - 1) << 4) | 2);

        var encryptedData = Aes
            .CreateEncryptor(HttpKeys[(keyIndex >> 4) & 0xF], initVector)
            .TransformFinalBlock(body, 0, body.Length);

        var result = new byte[16 + encryptedData.Length + 1];

        Array.Copy(initVector, result, 16);
        Array.Copy(encryptedData, 0, result, 16, encryptedData.Length);
        result[^1] = keyIndex;

        return result;
    }

    /**
     * 解密 HTTP 请求或响应体
     * 以首 16 字节为 IV，末字节高 4 位为密钥索引解密，再从尾部跳过加密时附加的 16 字节 IV
     * @param body 加密后的字节数组
     * @return 解密后的原始字节数组，长度不足 0x12 时返回 null
     */
    public static byte[]? HttpDecrypt(byte[] body)
    {
        if (body.Length < 0x12)
        {
            return null;
        }

        var encryptedData = body
            .Skip(16)
            .Take(body.Length - 1 - 16)
            .ToArray();

        var decryptedData = Aes
            .CreateDecryptor(HttpKeys[(body[^1] >> 4) & 0xF], [.. body.Take(16)])
            .TransformFinalBlock(encryptedData, 0, encryptedData.Length);

        var scissor = 0;
        var scissorPos = decryptedData.Length - 1;

        while (scissor < 16)
        {
            if (decryptedData[scissorPos--] is not 0x00)
            {
                scissor++;
            }
        }

        return [.. decryptedData.Take(scissorPos + 1)];
    }
}

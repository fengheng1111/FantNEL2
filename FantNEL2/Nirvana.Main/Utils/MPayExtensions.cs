using System;
using System.Security.Cryptography;
using System.Text;

namespace Nirvana.Main.Utils;

/**
 * 网易 mpay 登录接口相关的编码扩展方法
 * 提供十六进制、Base64、MD5 与 AES/ECB 加解密转换
 */
public static class MPayExtensions
{
    /**
     * byte[] 扩展方法
     */
    extension(byte[] inputBytes)
    {
        /**
         * 计算字节数组的 MD5，返回小写十六进制字符串
         */
        private string EncodeMd5()
        {
            return MD5.HashData(inputBytes).EncodeHex();
        }

        /**
         * 转换为小写十六进制字符串
         */
        public string EncodeHex()
        {
            return Convert.ToHexString(inputBytes).Replace("-", "").ToLower();
        }
    }

    /**
     * string 扩展方法
     */
    extension(string input)
    {
        /**
         * 解析十六进制字符串为字节数组
         */
        public byte[] DecodeHex()
        {
            return Convert.FromHexString(input);
        }

        /**
         * 使用指定密钥对字符串做 AES/ECB/PKCS7 加密
         * @param key AES 密钥字节数组
         * @return 密文字节数组
         */
        public byte[] EncodeAes(byte[] key)
        {
            using var aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.PKCS7;
            using var encryptor = aes.CreateEncryptor();
            var bytes = Encoding.UTF8.GetBytes(input);
            return encryptor.TransformFinalBlock(bytes, 0, bytes.Length);
        }

        /**
         * 将字符串按 UTF-8 编码为 Base64，空字符串返回空字符串
         */
        public string EncodeBase64()
        {
            return string.IsNullOrEmpty(input) ? string.Empty : Convert.ToBase64String(Encoding.UTF8.GetBytes(input));
        }

        /**
         * 计算字符串的 MD5，返回 32 位小写十六进制字符串，空字符串返回空字符串
         */
        public string EncodeMd5()
        {
            return string.IsNullOrEmpty(input) ? string.Empty : Encoding.UTF8.GetBytes(input).EncodeMd5();
        }
    }
}

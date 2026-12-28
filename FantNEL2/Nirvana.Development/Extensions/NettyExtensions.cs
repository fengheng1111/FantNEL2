using System;
using System.Collections.Generic;
using System.Text;
using DotNetty.Buffers;
using DotNetty.Common.Utilities;

namespace Nirvana.Development.Extensions;

/**
 * DotNetty 与 Minecraft 协议数据读写扩展方法
 */
public static class NettyExtensions
{

    extension(byte[] buffer)
    {
        /**
         * 从字节数组开头读取 Minecraft VarInt
         * @return 解码结果
         */
        public int ReadVarInt()
        {
            var num = 0;
            var num2 = 0;
            foreach (var t in buffer)
            {
                var b = (sbyte)t;
                num |= (t & 0x7F) << (num2++ * 7);
                if (num2 > 5)
                {
                    throw new Exception("VarInt too big");
                }

                if ((b & 0x80) is not 128)
                {
                    return num;
                }
            }

            throw new IndexOutOfRangeException();
        }
    }

    /**
     * 按 NUL 字符拆分注册表字符串
     * @param context 以 \0 分隔的字符串
     * @return 拆分后的字符串列表
     */
    public static List<string> ReadToRegistry(this string context)
    {
        return [.. context.Split('\0')];
    }

    /**
     * 获取整数按 VarInt 编码后的字节数
     * @param input 待编码整数
     * @return 字节数（1~5）
     */
    public static int GetVarIntSize(this int input)
    {
        for (var i = 1; i < 5; i++)
        {
            if ((input & (-1 << (i * 7))) is 0)
            {
                return i;
            }
        }

        return 5;
    }

    /**
     * 获取通道属性值，为空时先用给定工厂写入默认值
     * @param attribute DotNetty 通道属性
     * @param value 默认值工厂
     * @return 属性值
     */
    public static T GetOrDefault<T>(this IAttribute<T> attribute, Func<T> value)
    {
        if (attribute.Get() is null)
        {
            attribute.SetIfAbsent(value());
        }
        return attribute.Get();
    }

    extension(IByteBuffer buffer)
    {

        /**
         * 从缓冲区读取 Minecraft VarInt
         * @return 解码结果
         */
        public int ReadVarIntFromBuffer()
        {
            var num = 0;
            var num2 = 0;
            while (true)
            {
                var b = buffer.ReadByte();
                num |= (b & 0x7F) << num2;
                if ((b & 0x80) is 0)
                {
                    break;
                }

                num2 += 7;
                if (num2 >= 32)
                {
                    throw new Exception("VarInt is too big");
                }
            }

            return num;
        }

        /**
         * 从缓冲区读取带 VarInt 长度前缀的 UTF-8 字符串
         * @param maxLength 允许的最大字符数
         * @return 解码后的字符串
         */
        public string ReadStringFromBuffer(int maxLength = 32767)
        {
            var num = buffer.ReadVarIntFromBuffer();
            if (num > maxLength * 4)
            {
                throw new Exception("The received encoded string buffer length is longer than maximum allowed (" + num + " > " + maxLength * 4 + ")");
            }

            if (num < 0)
            {
                throw new Exception("The received encoded string buffer length is less than zero! Weird string!");
            }

            if (num > buffer.ReadableBytes)
            {
                num = buffer.ReadableBytes;
            }

            var array = new byte[num];
            buffer.ReadBytes(array);
            var text = Encoding.UTF8.GetString(array);
            return text.Length > maxLength ? throw new Exception("The received string length is longer than maximum allowed (" + num + " > " + maxLength + ")") : text;
        }

        /**
         * 从缓冲区读取指定长度的字节数组
         * @param length 字节数
         * @return 读取到的字节数组
         */
        public byte[] ReadByteArrayFromBuffer(int length)
        {
            var array = new byte[length];
            buffer.ReadBytes(array);
            return array;
        }

        /**
         * 从缓冲区读取带 VarInt 长度前缀的字节数组
         * @return 读取到的字节数组
         */
        public byte[] ReadByteArrayFromBuffer()
        {
            var num = buffer.ReadVarIntFromBuffer();
            if (num < 0)
            {
                throw new Exception("The received encoded string buffer length is less than zero! Weird string!");
            }

            var array = new byte[num];
            buffer.ReadBytes(array);
            return array;
        }

        /**
         * 读取缓冲区中所有可读字节
         * @return 剩余字节数组
         */
        public byte[] ReadBytes()
        {
            var array = new byte[buffer.ReadableBytes];
            buffer.ReadBytes(array);
            return array;
        }
    }

    extension(IByteBuffer buffer)
    {

        /**
         * 向缓冲区写入带 VarInt 长度前缀的 UTF-8 字符串
         * @param stringToWrite 待写入字符串
         * @param maxLength 允许的最大字符数
         */
        public void WriteStringToBuffer(string stringToWrite, int maxLength = 32767)
        {
            if (stringToWrite.Length > maxLength)
            {
                throw new Exception("String too big (was " + stringToWrite.Length + " bytes encoded, max " + maxLength + ")");
            }
            var bytes = Encoding.UTF8.GetBytes(stringToWrite);
            buffer.WriteByteArrayToBuffer(bytes);
        }

        /**
         * 向缓冲区写入带 VarInt 长度前缀的字节数组
         * @param bytes 待写入字节数组
         */
        public void WriteByteArrayToBuffer(byte[] bytes)
        {
            buffer.WriteVarInt(bytes.Length);
            buffer.WriteBytes(bytes);
        }

        /**
         * 向缓冲区写入 VarInt 编码
         * @param input 待编码整数
         */
        public void WriteVarInt(int input)
        {
            while ((input & -128) is not 0)
            {
                buffer.WriteByte((input & 0x7F) | 0x80);
                input >>>= 7;
            }
            buffer.WriteByte(input);
        }
    }

}

using System;
using System.IO;
using System.Threading;
using DotNetty.Buffers;
using Nirvana.Common.Utils;
using Nirvana.Development.Enums;
using Serilog;

namespace Nirvana.Main.Interceptor;

/**
 * 游戏包异常管理器
 * 用于记录游戏中最后一个通讯的包
 */
public class GamePacketExceptionManager
{
    /**
     * 游戏包异常管理器锁
     */
    private readonly Lock _lock = new();

    /**
     * 最后一个通讯的包 ID
     */
    private int? _id;

    /**
     * 最后一个通讯的包（复用缓冲区，避免每个数据包分配新数组加剧 GC）
     */
    private byte[]? _buffer;

    /**
     * 最后一个通讯的包有效长度
     */
    private int _bufferLength;

    /**
     * 最后一个通讯的包方向
     */
    private EnumPacketDirection? _direction;

    /**
     * 最后一个通讯的包状态
     */
    private EnumConnectionState? _state;

    /**
     * 保存最近一次通讯的数据包快照，按写入位置复制缓冲区内容且不改变读指针
     * @param id 数据包 ID
     * @param state 连接状态
     * @param direction 数据包方向
     * @param byteBuffer 数据包缓冲区
     */
    public void SetBuffer(int id, EnumConnectionState state, EnumPacketDirection direction, IByteBuffer byteBuffer)
    {
        lock (_lock)
        {
            var length = byteBuffer.WriterIndex;
            if (_buffer is null || _buffer.Length < length)
            {
                _buffer = new byte[Math.Max(length, 256)];
            }
            if (length > 0)
            {
                byteBuffer.GetBytes(0, _buffer, 0, length);
            }
            _bufferLength = length;
            _id = id;
            _direction = direction;
            _state = state;
        }
    }

    /**
     * 导出包信息为文件，发生异常时仅记录日志不抛出
     * @param serverId 服务器 ID
     */
    public void ExportPacketInfoSafe(string serverId)
    {
        try
        {
            ExportPacketInfo(serverId);
        }
        catch (Exception e)
        {
            Log.Error(e, "异常包管理器，导出包信息为文件时发生了错误");
        }
    }

    /**
     * 将最近一次数据包快照写入异常包目录，文件名包含包 ID、状态、方向、服务器 ID 与随机标识，写入后清空快照
     * @param serverId 服务器 ID
     */
    private void ExportPacketInfo(string serverId)
    {
        lock (_lock)
        {
            if (_buffer is null || _bufferLength is 0)
            {
                return;
            }
            var fileName = $"id_{_id}_{_state}_{_direction}_{serverId}_{Guid.NewGuid():N}.bin";
            var filePath = Path.Combine(PathUtil.GameExceptionPath, fileName);
            Directory.CreateDirectory(PathUtil.GameExceptionPath);
            File.WriteAllBytes(filePath, _buffer.AsSpan(0, _bufferLength).ToArray());
            _buffer = null;
            _bufferLength = 0;
        }
    }

}

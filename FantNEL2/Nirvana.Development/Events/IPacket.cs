using DotNetty.Buffers;

namespace Nirvana.Development.Events;

/**
 * 用于发送 Nirvana 中不存在的 Packet
 */
public interface IPacket
{
    /**
     * 包 ID
     */
    int PacketId { get; set; }

    /**
     * 写入缓冲区
     * @param buffer 目标缓冲区
     */
    void WriteToBuffer(IByteBuffer buffer);
}

namespace Nirvana.Development.Enums;

/**
 * Minecraft 连接状态
 */
public enum EnumConnectionState
{
    /**
     * 连接状态：握手
     * HANDSHAKING
     */
    Handshake = -1,

    /**
     * 连接状态：游戏
     */
    Play = 0,

    /**
     * 连接状态：状态
     */
    Status = 1,

    /**
     * 连接状态：登录
     */
    Login = 2,

    /**
     * 连接状态：配置
     */
    Configuration = 3

}

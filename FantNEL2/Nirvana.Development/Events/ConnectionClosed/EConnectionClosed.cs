namespace Nirvana.Development.Events.ConnectionClosed;

/**
 * 连接关闭原因定义
 */
public static class EConnectionClosed
{

    /**
     * 服务器关闭连接
     */
    public static readonly ConnectionClosed Server = new("服务器关闭连接");

    /**
     * 客户端关闭连接
     */
    public static readonly ConnectionClosed Client = new("客户端关闭连接");

    /**
     * 关闭旧连接
     */
    public static readonly ConnectionClosed Old = new("关闭旧连接");

    /**
     * 出错关闭
     */
    public static readonly ConnectionClosed StartError = new("创建连接时发生了错误");

    /**
     * 插件关闭连接
     */
    public static readonly ConnectionClosed Plugin = new("连接被第三方插件关闭了");

    /**
     * 验证失败
     */
    public static readonly ConnectionClosed AuthFailed = new("验证失败");
}

/**
 * 连接关闭原因
 * @param message 关闭原因文本
 */
public class ConnectionClosed(string message)
{
    /**
     * 关闭原因文本
     */
    public readonly string Message = message;
}

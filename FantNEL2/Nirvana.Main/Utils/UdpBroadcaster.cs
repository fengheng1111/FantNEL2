using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Nirvana.Development.Enums;
using Nirvana.Main.Models.Yggdrasil;
using Serilog;

namespace Nirvana.Main.Utils;

/**
 * UDP 局域网广播器
 * 按 Minecraft 局域网发现协议周期性发送 MOTD 与 AD 广播，供局域网联机发现服务器
 */
public class UdpBroadcaster
{

    /**
     * 目标地址（组播地址与端口）
     */
    private readonly IPEndPoint _targetEndPoint;

    /**
     * 广播的UDP客户端
     */
    private readonly UdpClient _udpClient;

    /**
     * 是否正在广播
     */
    private bool _running;

    /**
     * 连续发送失败次数，用于退避重试与避免日志刷屏
     */
    private int _failedCount;

    /**
     * 广播配置
     */
    private readonly EntityUdpBroadcaster _config;

    /**
     * 初始化 UDP 广播器
     * @param config 广播配置
     * @param multicastAddress 目标组播地址，默认 224.0.2.60
     * @param port 目标端口，默认 4445
     */
    public UdpBroadcaster(EntityUdpBroadcaster config, string multicastAddress = "224.0.2.60", int port = 4445)
    {
        _udpClient = new UdpClient();
        _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _targetEndPoint = new IPEndPoint(IPAddress.Parse(multicastAddress), port);
        _udpClient.MulticastLoopback = true;
        _config = config;
    }

    /**
     * 持续发送广播消息，直到调用 Stop
     */
    public async Task StartBroadcastingAsync()
    {
        _running = true;
        try
        {
            while (_running)
            {
                await SendMessageAsync();
                // 发送失败时降低重试频率，避免后台受限期间反复触发网络操作
                await Task.Delay(_failedCount > 0 ? 7000 : 2000);
            }
        }
        catch (OperationCanceledException e)
        {
            Log.Error(e, "Broadcasting operation cancelled");
        }
        catch (Exception e)
        {
            Log.Error(e, "UDP Broadcast error");
        }
    }

    /**
     * 发送一条广播消息，失败时累计失败次数并按退避间隔重试
     */
    private async Task SendMessageAsync()
    {
        try
        {
            var message = BuildMessage();
            var bytes = Encoding.UTF8.GetBytes(message);
            await _udpClient.SendAsync(bytes, bytes.Length, _targetEndPoint);
            if (_failedCount > 0)
            {
                _failedCount = 0;
                Log.Information("UDP 广播已恢复");
            }
        }
        catch (SocketException e) when (e.SocketErrorCode is SocketError.HostUnreachable)
        {
            await Task.Delay(5000);
        }
        catch (Exception e)
        {
            _failedCount++;
            // 后台被系统限制时仅记录首次失败，恢复后重新计数
            if (_failedCount is 1)
            {
                Log.Warning(e, "UDP 广播发送失败，将持续退避重试");
            }
        }
    }

    /**
     * 构建包含 MOTD 与 AD 的局域网广播消息
     */
    private string BuildMessage()
    {
        return _config.GameVersionId > EnumGameVersion.V_1_8_9 ? $"[MOTD] §cNirvana §f{_config.ServerName} -> {_config.NickName}[/MOTD][AD]{_config.ServerPort}[/AD]" : $"[MOTD] Nirvana {_config.ServerName} -> {_config.NickName}[/MOTD][AD]{_config.ServerPort}[/AD]";
    }

    /**
     * 停止广播
     */
    public void Stop()
    {
        _running = false;
    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients.Server;
using Nirvana.Main.Entities.RentalServer.Address;
using Nirvana.Main.Models.Launcher;
using Nirvana.Main.Models.RentalServer;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 租赁服管理器
 * 复用网络服的启动管线与多开编排，仅替换数据来源与游戏类型
 */
public static class RentalServersManager
{

    /**
     * 获取租赁服详情，房主与游玩记录失败时降级为空
     * @param serverId 服务器ID
     * @return 租赁服详情
     */
    public static async Task<RentalServerDetailVo> GetDetailAsync(string serverId)
    {
        var detail = await RentalServer.GetDetailAsync(serverId);
        string? ownerName = null;
        string? ownerAvatar = null;
        long playSeconds = 0;
        long lastPlayTime = 0;
        try
        {
            if (!string.IsNullOrWhiteSpace(detail.OwnerId))
            {
                var owner = await RentalServer.GetOwnerAsync(detail.OwnerId);
                ownerName = owner.Name;
                ownerAvatar = owner.AvatarImageUrl;
            }
        }
        catch (Exception e)
        {
            Log.Warning(e, "获取租赁服房主失败: {ServerId}", serverId);
        }
        try
        {
            var record = await RentalServer.GetPlayRecordAsync(serverId);
            playSeconds = record.TotalPlayTime;
            lastPlayTime = record.LastPlayTime;
        }
        catch (Exception e)
        {
            Log.Warning(e, "获取租赁服游玩记录失败: {ServerId}", serverId);
        }
        return new RentalServerDetailVo
        {
            EntityId = detail.EntityId,
            Name = detail.Name,
            ServerName = detail.ServerName,
            BriefSummary = detail.BriefSummary,
            ImageUrl = detail.ImageUrl,
            McVersion = detail.McVersion,
            Capacity = detail.Capacity,
            PlayerCount = detail.PlayerCount,
            LikeNum = detail.LikeNum,
            ServerType = detail.ServerType,
            HasPwd = detail.HasPwd,
            MinLevel = detail.MinLevel,
            Pvp = detail.Pvp,
            BeginTime = detail.BeginTime,
            Status = detail.Status,
            Visibility = detail.Visibility,
            WorldId = detail.WorldId,
            OwnerId = detail.OwnerId,
            OwnerName = ownerName,
            OwnerAvatar = ownerAvatar,
            PlaySeconds = playSeconds,
            LastPlayTime = lastPlayTime
        };
    }

    /**
     * 预取租赁服地址与线路，供启动弹窗与多开页选择线路
     * @param serverId 服务器ID
     * @param pwd 服务器密码
     * @return 地址与线路信息
     */
    public static async Task<RentalServerAddressVo> GetAddressAsync(string serverId, string? pwd = null)
    {
        var address = await RentalServer.GetAddressAsync(serverId, pwd);
        ValidateAddress(address);
        return CreateAddressVo(address);
    }

    /**
     * 启动租赁服代理
     * @param serverId 服务器ID
     * @param characterId 角色ID
     * @param pwd 服务器密码
     * @param line 线路 key
     */
    public static async Task StartRentalProxy(
        string serverId,
        string characterId,
        string? pwd = null,
        string? line = null)
    {
        var launcher = await GetRentalLauncher("代理", serverId, characterId, pwd, line);
        LauncherServiceManager.StartProxy(launcher);
    }

    /**
     * 获取租赁服下所有已登录账号的角色列表
     * 网关请求头按优先账号生成，查询每个账号前需切换优先账号，查询结束后恢复原优先账号
     * @param serverId 服务器ID
     * @return 账号与其角色列表
     */
    public static Task<RentalServerMultiAccountVo[]> GetAllAccountPlayersAsync(string serverId)
    {
        return ServerMultiAccountHelper.QueryByLoginAccountsAsync(async account =>
        {
            var players = await RentalServer.GetPlayersAsync(serverId);
            return new RentalServerMultiAccountVo
            {
                AccountId = account.Id.ToString(),
                AccountName = account.Name,
                Characters = [.. players.Select(RentalServerPlayerVo.Create)]
            };
        }, "查询租赁服角色失败");
    }

    /**
     * 批量启动租赁服代理
     * @param serverId 服务器ID
     * @param characters 账号与角色列表
     * @param pwd 整服密码
     * @param line 整批默认线路
     */
    public static async Task StartRentalProxyBatch(
        string serverId,
        RentalServerMultiCharacterVo[] characters,
        string? pwd = null,
        string? line = null)
    {
        // 多开为会员功能，涅槃账号剩余天数不足时禁止启动
        await ServerMultiAccountHelper.EnsureMultiAccountAvailableAsync();
        await ServerMultiAccountHelper.RunBatchAsync(characters,
            item => item.AccountId,
            item => item.CharacterId,
            "租赁服代理",
            item => StartRentalProxy(serverId, item.CharacterId, pwd, item.Line ?? line));
    }

    /**
     * 获取租赁服启动配置
     * @param name 服务类型名称（游戏 / 代理）
     * @param serverId 服务器ID
     * @param characterId 角色ID
     * @param pwd 服务器密码
     * @param line 线路 key
     * @return EntityLauncher 启动配置
     */
    private static async Task<EntityLauncher> GetRentalLauncher(
        string name,
        string serverId,
        string characterId,
        string? pwd,
        string? line)
    {
        // 获取进入地址并检查服务器状态
        var address = await RentalServer.GetAddressAsync(serverId, pwd);
        ValidateAddress(address);

        // 获取服务器详情
        var detail = await RentalServer.GetDetailAsync(serverId);

        // 获取角色详情
        var player = await RentalServer.GetPlayerAsync(serverId, characterId);
        var startName = $"租赁服{name}（{detail.ServerName}）: {player.Name}";
        Log.Information("正在处理{Name}-{StartName}", name, startName);

        var (host, port) = ResolveLine(address, line);

        return new EntityLauncher
        {
            UserId = GameAccountManager.GetAccount().GetUserId(),
            StartName = startName,
            GameVersion = detail.McVersion,
            ServerId = serverId,
            ServerName = detail.ServerName,
            CharacterId = characterId,
            CharacterName = player.Name,
            GameType = RentalServer.GameType,
            IsRental = true,
            ServerIp = host,
            ServerPort = port
        };
    }

    /**
     * 检查租赁服是否已就绪
     */
    private static void ValidateAddress(EntityRentalServerAddressItem address)
    {
        if (address.State is not 1)
        {
            throw new ErrorCode(500, $"租赁服尚未就绪（{address.AsyncProgress}/{address.TotalProgress}），请稍后重试").ThrowException(address.EntityId);
        }
        if (address.TotalProgress > 0 && address.AsyncProgress < address.TotalProgress)
        {
            throw new ErrorCode(500, $"租赁服正在启动中（{address.AsyncProgress}/{address.TotalProgress}），请稍后重试").ThrowException(address.EntityId);
        }
    }

    /**
     * 转换地址为前端可用的线路列表
     */
    private static RentalServerAddressVo CreateAddressVo(EntityRentalServerAddressItem address)
    {
        var lines = new List<RentalServerLineVo>
        {
            new()
            {
                Key = "default",
                Label = "默认线路",
                Host = address.McServerHost,
                Port = address.McServerPort
            }
        };
        // ReSharper disable once InvertIf
        if (address.IspEnable)
        {
            AddLine(lines, "cmcc", "移动", address.CmccMcServerHost, address.CmccMcServerPort);
            AddLine(lines, "ctcc", "电信", address.CtccMcServerHost, address.CtccMcServerPort);
            AddLine(lines, "cucc", "联通", address.CuccMcServerHost, address.CuccMcServerPort);
        }
        return new RentalServerAddressVo
        {
            IspEnable = address.IspEnable,
            State = address.State,
            AsyncProgress = address.AsyncProgress,
            TotalProgress = address.TotalProgress,
            Lines = [.. lines]
        };
    }

    /**
     * 添加运营商线路，地址缺失时跳过
     */
    private static void AddLine(List<RentalServerLineVo> lines, string key, string label, string? host, int? port)
    {
        if (string.IsNullOrWhiteSpace(host) || port is not { } p)
        {
            return;
        }
        lines.Add(new RentalServerLineVo
        {
            Key = key,
            Label = label,
            Host = host,
            Port = p
        });
    }

    /**
     * 按线路 key 解析地址，未启用或线路缺失时回落到默认线路
     */
    private static (string Host, int Port) ResolveLine(EntityRentalServerAddressItem address, string? line)
    {
        // ReSharper disable once InvertIf
        if (address.IspEnable)
        {
            var host = line switch
            {
                "cmcc" => address.CmccMcServerHost,
                "ctcc" => address.CtccMcServerHost,
                "cucc" => address.CuccMcServerHost,
                _ => null
            };
            var port = line switch
            {
                "cmcc" => address.CmccMcServerPort,
                "ctcc" => address.CtccMcServerPort,
                "cucc" => address.CuccMcServerPort,
                _ => 0
            };
            if (!string.IsNullOrWhiteSpace(host) && port is { } p)
            {
                return (host, p);
            }
        }
        return (address.McServerHost, address.McServerPort);
    }
}

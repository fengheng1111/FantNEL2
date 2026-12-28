using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Clients.Server;
// ReSharper disable once RedundantUsingDirective
using Nirvana.Main.Entities.NetServer;
using Nirvana.Main.Models.Launcher;
using Nirvana.Main.Models.NetServer;
using Serilog;

namespace Nirvana.Main.Managers;

/**
 * 网络服管理器
 * 负责网络服列表转换、标题图获取、代理启动配置构建及多开角色查询
 */
public static class ServersManager
{

    /**
     * 基础列表转含图片列表
     * @param list 基础服务器列表
     * @return 含图片的服务器列表
     */
    public static List<EntityNetServersItemB> ListToImageList(params EntityNetServersItemA[] list)
    {
        return [.. list.Select(ToImage)];
    }

    /**
     * 获取服务器标题图
     * 优先使用服务器列表缓存中的标题图，缺失时按渠道接口补取
     * @param serverId 服务器ID
     * @return 标题图地址，获取失败时为空字符串
     */
    public static string GetTitleImageUrl(string serverId)
    {
        var server = NetServer.GetServerById(serverId);
        if (server is not null && !string.IsNullOrWhiteSpace(server.TitleImageUrl))
        {
            return server.TitleImageUrl;
        }
        try
        {
            var channelItem = NetServer.SearchNetGamesChannel(serverId).FirstOrDefault();
            return channelItem?.TitleImageUrl ?? string.Empty;
        }
        catch (Exception e)
        {
            Log.Warning(e, "获取服务器标题图失败: {ServerId}", serverId);
            return string.Empty;
        }
    }

    /**
     * 基础服务器信息转为含图片的服务器信息
     * 已有服务器缓存时直接复用缓存项，否则查询渠道列表补全标题图，查不到时仅用基础信息创建
     * @param server 基础服务器信息
     * @return 含图片的服务器信息
     */
    private static EntityNetServersItemB ToImage(EntityNetServersItemA server)
    {
        var cachedServer = NetServer.GetServerById(server.EntityId);
        if (cachedServer is not null)
        {
            return cachedServer;
        }
        var response = NetServer.SearchNetGamesChannel(server.EntityId);
        var channelItem = response.FirstOrDefault();
        return channelItem is null ? EntityNetServersItemB.Create(server) : EntityNetServersItemB.Create(server, channelItem.TitleImageUrl);
    }

    /**
     * 启动网络服代理
     * @param serverId 服务器ID
     * @param characterId 角色ID
     */
    public static async Task StartNetProxy(string serverId, string characterId)
    {
        // 创建启动配置
        var launcher = await GetNetGameLauncher("代理", serverId, characterId);
        // 启动代理
        LauncherServiceManager.StartProxy(launcher);
    }

    /**
     * 获取服务器下所有已登录账号的角色列表
     * 网关请求头按优先账号生成，查询每个账号前需切换优先账号，查询结束后恢复原优先账号
     * @param serverId 服务器ID
     * @return 账号与其角色列表
     */
    public static Task<NetServerMultiAccountVo[]> GetAllAccountCharactersAsync(string serverId)
    {
        return ServerMultiAccountHelper.QueryByLoginAccountsAsync(async account =>
        {
            // 查询角色
            var characters = await NetServer.GetUserCharactersAsync(serverId);
            // 保存角色列表
            return new NetServerMultiAccountVo
            {
                AccountId = account.Id.ToString(),
                AccountName = account.Name,
                Characters = characters
            };
        }, "查询角色失败");
    }

    /**
     * 批量启动网络服代理
     * 网关请求与启动配置都依赖优先账号，每个角色启动前切换到对应账号
     * @param serverId 服务器ID
     * @param characters 账号与角色列表
     */
    public static async Task StartNetProxyBatch(string serverId, NetServerMultiCharacterVo[] characters)
    {
        // 多开为会员功能，涅槃账号剩余天数不足时禁止启动
        await ServerMultiAccountHelper.EnsureMultiAccountAvailableAsync();
        await ServerMultiAccountHelper.RunBatchAsync(characters,
            item => item.AccountId,
            item => item.CharacterId,
            "代理",
            item => StartNetProxy(serverId, item.CharacterId));
    }

    /**
     * 获取网络服启动配置
     * @param name 服务类型名称（代理）
     * @param serverId 服务器ID
     * @param characterId 角色ID
     * @return EntityLauncher 启动配置
     */
    private static async Task<EntityLauncher> GetNetGameLauncher(string name, string serverId, string characterId)
    {
        // 获取服务器地址
        var address = await NetServer.GetNetGameAddressAsync(serverId);

        // 检查服务器状态
        if (address.GameStatus is not 0)
        {
            var errorCode = new ErrorCode(500, address.Announcement ?? "服务器正在维护中，请等待维护完成");
            throw errorCode.ThrowException(serverId);
        }

        // 获取服务器详情
        var detail = await NetServer.GetNetGameDetailAsync(serverId);
        var gameVersion = detail.McVersionList[0].Name;

        // 获取角色详情
        var character = await NetServer.GetUserCharacterAsync(serverId, characterId);
        var startName = $"网络服{name}（{detail.Name}）: {character.Name}";
        Log.Information("正在处理{Name}-{StartName}", name, startName);

        // 创建启动配置
        var launcher = new EntityLauncher
        {
            UserId = GameAccountManager.GetAccount().GetUserId(),
            StartName = startName,
            GameVersion = gameVersion,
            ServerId = serverId,
            ServerName = detail.Name,
            CharacterId = characterId,
            CharacterName = character.Name,
            GameType = int.Parse(detail.MasterTypeId),
            ServerIp = address.Ip,
            ServerPort = address.Port
        };

        return launcher;
    }

}

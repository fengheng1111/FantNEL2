using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities;
using Nirvana.Main.Entities.NetServer;
using Nirvana.Main.Entities.NetServer.Address;
using Nirvana.Main.Entities.NetServer.Detail;
using Nirvana.Main.Entities.NetServer.Search;
using Nirvana.Main.Entities.NetServer.UserCharacters;
using Nirvana.Main.Entities.NetServer.UserCharacters.AddCharacters;
using Nirvana.Main.Managers;

namespace Nirvana.Main.Clients.Server;

/**
 * 网络服客户端
 * 提供网络服列表、搜索、详情、地址与角色相关接口
 */
public static class NetServer
{

    /**
     * 服务器列表缓存
     * 缓存分页获取的服务器信息，供标题图等场景复用，避免重复按渠道拉取
     */
    private static readonly List<EntityNetServersItemB> Servers = [];

    /**
     * 服务器列表锁
     */
    private static readonly Lock Lock = new();

    /**
     * 添加服务器
     * 如果服务器已存在，则不添加
     * @param server 服务器
     */
    private static void Add(EntityNetServersItemB server)
    {
        lock (Lock)
        {
            if (ContainsById(server.EntityId))
            {
                return;
            }
            Servers.Add(server);
        }
    }

    /**
     * 添加服务器
     * 如果服务器已存在，则不添加
     * @param servers 服务器列表
     */
    private static void Add(params EntityNetServersItemB[] servers)
    {
        foreach (var server in servers)
        {
            Add(server);
        }
    }

    /**
     * 是否包含服务器
     * @param id 服务器 ID
     * @return 是否包含服务器
     */
    private static bool ContainsById(string id)
    {
        lock (Lock)
        {
            return Servers.Any(x => x.EntityId.Equals(id));
        }
    }

    /**
     * 根据 ID 获取服务器详情
     * @param id 服务器 ID
     * @return 服务器详情
     */
    public static EntityNetServersItemB? GetServerById(string id)
    {
        lock (Lock)
        {
            return Servers.FirstOrDefault(item => item.EntityId.Equals(id));
        }
    }

    /**
     * 获取服务器列表
     * @param offset 偏移量
     * @param length 数量
     * @return 服务器列表
     */
    private static async Task<EntitiesFLauncher<EntityNetServersItemB>> GetAvailableNetGamesAllAsync(int offset = 0, int length = 20)
    {
        var list = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityNetServersItemB>>("/item/query/available", new EntityNetServersRequest
        {
            Offset = offset,
            Length = length
        });
        return list;
    }

    /**
     * 获取服务器列表
     * @param offset 偏移量
     * @param length 数量
     * @return 服务器列表
     */
    private static async Task<EntityNetServersItemB[]> GetAvailableNetGamesByOffsetAsync(int offset, int length)
    {
        var response = await GetAvailableNetGamesAllAsync(offset, length);
        var list = response.GetData();
        // 添加服务器到缓存
        Add(list);
        return list;
    }

    /**
     * 获取服务器列表
     * @param page 页码，从 1 开始
     * @return 服务器列表
     */
    public static async Task<EntityNetServersItemB[]> GetAvailableNetGamesAsync(int page = 1)
    {
        var offset = (page - 1) * 12;
        return await GetAvailableNetGamesByOffsetAsync(offset, 12);
    }

    /**
     * 获取服务器列表
     * @param page 页码，从 1 开始
     * @return 服务器列表
     */
    public static EntityNetServersItemB[] GetAvailableNetGames(int page = 1)
    {
        return GetAvailableNetGamesAsync(page).GetAwaiter().GetResult();
    }

    /**
     * 搜索服务器
     * @param keyword 查询关键词
     * @return 服务器列表
     */
    public static async Task<EntityNetServersItemA[]> SearchNetGamesAsync(string keyword)
    {
        var response = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityNetServersItemA>>("/item/query/search-by-keyword", new EntityNetServersSearchRequest
        {
            Keyword = keyword
        });
        return response.GetData();
    }

    /**
     * 查询服务器的渠道资源信息
     * @param itemId 服务器ID
     * @param channelId 渠道ID，默认 24
     * @return 渠道资源列表
     */
    private static async Task<EntityNetServersSearchChannelItem[]> SearchNetGamesChannelAsync(string itemId, string channelId = "24")
    {
        var response = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityNetServersSearchChannelItem>>("/item-channel/query/search-by-item-channel", new EntityNetServersSearchChannelRequest
        {
            ItemId = itemId,
            ChannelId = channelId
        });
        return response.GetData();
    }

    /**
     * 查询服务器的渠道资源信息
     * @param itemId 服务器ID
     * @param channelId 渠道ID，默认 24
     * @return 渠道资源列表
     */
    public static EntityNetServersSearchChannelItem[] SearchNetGamesChannel(string itemId, string channelId = "24")
    {
        return SearchNetGamesChannelAsync(itemId, channelId).GetAwaiter().GetResult();
    }

    /**
     * 获取服务器详情
     * @param itemId 服务器ID
     * @return 服务器详情
     */
    public static async Task<EntityNetServerDetailItemItem> GetNetGameDetailAsync(string itemId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityNetServerDetailItemItem>>("/item-details/get_v2", new EntityNetServerDetailItemRequest
        {
            ItemId = itemId
        });
        var detail = response.GetData();
        return detail;
    }

    /**
     * 获取服务器地址
     * @param itemId 服务器ID
     * @return 服务器地址
     */
    public static async Task<EntityNetServerAddressItem> GetNetGameAddressAsync(string itemId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityNetServerAddressItem>>(
            "/item-address/get", new EntityNetServerAddressItemRequest
            {
                ItemId = itemId
            });
        return response.GetData();
    }

    /**
     * 获取用户角色列表
     * @param gameId 服务器ID
     * @return 角色列表
     */
    public static async Task<EntityUserCharactersItem[]> GetUserCharactersAsync(string gameId)
    {
        var response = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityUserCharactersItem>>("/game-character/query/user-game-characters", new EntityUserCharactersRequest
        {
            UserId = GameAccountManager.GetAccount().GetUserId(),
            GameId = gameId
        });
        var characters = response.GetData();
        return characters;
    }

    /**
     * 获取指定角色的信息
     * @param gameId 服务器ID
     * @param characterId 角色ID
     * @return 角色信息
     */
    public static async Task<EntityUserCharactersItem> GetUserCharacterAsync(string gameId, string characterId)
    {
        var list = await GetUserCharactersAsync(gameId);
        var character = list.FirstOrDefault(x => characterId.Equals(x.EntityId));
        return ErrorCodes.NotFoundName.IsNull(character, characterId);
    }

    /**
     * 添加角色
     * @param gameId 服务器ID
     * @param name 角色名称
     * @return 创建后的角色
     */
    public static async Task<EntityAddUserCharactersItem> AddCharacterAsync(string gameId, string name)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityAddUserCharactersItem>>("/game-character", new EntityAddUserCharactersRequest
        {
            Name = name,
            GameId = gameId,
            UserId = GameAccountManager.GetAccount().GetUserId()
        });
        return response.GetData();
    }

}

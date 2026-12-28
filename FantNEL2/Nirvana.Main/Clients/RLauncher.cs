using System;
using System.Linq;
using System.Threading.Tasks;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities;
using Nirvana.Main.Entities.Launcher.PatchInfo;
using Nirvana.Main.Entities.Launcher.Resource.AuthItem;
using Nirvana.Main.Entities.Launcher.Resource.GameResource;
using Nirvana.Main.Entities.Launcher.Resource.ServerResource;

namespace Nirvana.Main.Clients;

/**
 * 资源修补客户端类
 * 用于获取游戏补丁与下载资源信息
 */
public static class RLauncher
{
    /**
     * 获取游戏补丁信息
     * @param mcVersion 游戏版本号
     * @return 游戏补丁信息
     */
    public static async Task<EntityNetServerGamePatchInfoItem> GetGamePatchInfoAsync(int mcVersion = 0)
    {
        var response = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityNetServerGamePatchInfoItem>>("/game-patch-info", new EntityNetServerGamePatchInfoRequest
        {
            McVersion = mcVersion
        });
        return response.GetData();
    }

    /**
     * 获取下载服务器资源信息
     * @param itemId 资源ID
     * @return 下载服务器资源信息
     */
    public static async Task<EntityDownloadServerResourceItem> GetDownloadServerResourceAsync(string itemId)
    {
        var entity = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityDownloadServerResourceItem>>("/user-item-download-v2", new EntityDownloadServerResourceRequest
        {
            ItemId = itemId
        });
        return ErrorCodes.NotFound.IsNull(entity, itemId).GetData();
    }

    /**
     * 获取游戏验证资源信息列表
     * @param gameVersionId 游戏版本ID
     * @param gameType 游戏类型
     * @return 游戏验证资源信息列表
     */
    public static async Task<EntityGameAuthItemListItem> GetGameAuthItemListAsync(int gameVersionId, int gameType)
    {
        var entity = await X19Extensions.Gateway.PostSync<EntityFLauncher<EntityGameAuthItemListItem>>("/game-auth-item-list/query/search-by-game", new EntityGameAuthItemListRequest
        {
            GameVersionId = gameVersionId,
            GameType = gameType
        });
        return ErrorCodes.LoginError.IsNull(entity, gameVersionId).GetData();
    }

    /**
     * 下载物品信息
     * @param gameItemIds 游戏物品ID列表
     * @return 下载物品信息列表
     */
    public static async Task<EntityDownloadGameResourceItem[]> GetGameItemAsync(params long[] gameItemIds)
    {
        return await GetGameItemAsync([.. gameItemIds.Select(x => x.ToString())]);
    }

    /**
     * 下载物品信息
     * @param gameItemIds 游戏物品ID列表
     * @return 下载物品信息列表
     */
    private static async Task<EntityDownloadGameResourceItem[]> GetGameItemAsync(params string[] gameItemIds)
    {
        var entity = await X19Extensions.Gateway.PostSync<EntitiesFLauncher<EntityDownloadGameResourceItem>>("/user-item-download-v2/get-list", new EntityDownloadGameResourceRequest
        {
            ItemIdList = gameItemIds
        });
        return ErrorCodes.LoginError.IsNull(entity, gameItemIds).GetData();
    }

}

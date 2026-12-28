using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Managers;
using Nirvana.Main.Models.Favorites;
using Nirvana.Services.Utils;

namespace Nirvana.Services.Controller;

/**
 * 游玩收藏控制器
 */
public static class FavoriteController
{
    /**
     * 获取收藏列表
     */
    public static async Task GetFavorites(IHttpContext ctx)
    {
        var list = FavoritesManager.GetAll();
        await ErrorCodes.Success.SendJsonAsync(ctx, list);
    }

    /**
     * 添加或更新收藏
     */
    public static async Task AddFavorite(IHttpContext ctx)
    {
        var item = await ctx.DeserializePostBodySafe<EntityFavoriteItem>();
        Validate(item.Type, item.ServerId);
        // 网络服详情没有标题图，按列表页的方式补齐封面
        if (item.Type is FavoriteTypes.NetServer && string.IsNullOrWhiteSpace(item.ImageUrl))
        {
            item.ImageUrl = ServersManager.GetTitleImageUrl(item.ServerId);
        }
        // 未传收藏时间时使用当前时间
        if (item.FavoritedAt is 0)
        {
            item.FavoritedAt = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
        var saved = FavoritesManager.AddOrUpdate(item);
        await ErrorCodes.Success.SendJsonAsync(ctx, saved);
    }

    /**
     * 取消收藏
     */
    public static async Task RemoveFavorite(IHttpContext ctx)
    {
        var type = ctx.GetRouteValue("type");
        var serverId = ctx.GetRouteValue("serverId");
        Validate(type, serverId);
        FavoritesManager.Remove(type, serverId);
        await ErrorCodes.Success.SendJsonAsync(ctx);
    }

    /**
     * 校验收藏类型与服务器ID
     */
    private static void Validate(string type, string serverId)
    {
        if (!FavoriteTypes.IsValid(type) || string.IsNullOrWhiteSpace(serverId))
        {
            throw ErrorCodes.ParamError.ThrowException($"{type}/{serverId}");
        }
    }
}

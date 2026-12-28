using System.Collections.Generic;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Main.Models.Favorites;

namespace Nirvana.Main.Configuration;

/**
 * 游玩收藏配置
 * 独立于 config.json，避免收藏数据混入系统配置接口
 */
public static class FavoritesConfig
{
    /**
     * 游玩收藏配置访问器，对应 resources/favorites.json
     */
    public static readonly AppConfig Config = AppConfig.Create("favorites.json",
        new ConfigValue<List<EntityFavoriteItem>>("items")
        {
            Default = []
        } // 收藏列表
    );
}

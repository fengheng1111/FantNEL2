using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Configuration;
using Nirvana.Main.Models.Favorites;

namespace Nirvana.Main.Managers;

/**
 * 收藏类型
 */
public static class FavoriteTypes
{
    /**
     * 网络服收藏类型
     */
    public const string NetServer = "netserver";
    /**
     * 租赁服收藏类型
     */
    private const string Rental = "rental";

    /**
     * 检查收藏类型是否合法
     * @param type 收藏类型
     * @return 是否合法
     */
    public static bool IsValid(string type)
    {
        return type is NetServer or Rental;
    }
}

/**
 * 游玩收藏管理器
 * 以 type + serverId 为唯一键，读写 favorites.json
 */
public static class FavoritesManager
{
    /**
     * 收藏数量上限，避免配置文件无限膨胀
     */
    private const int MaxItems = 200;

    /**
     * 收藏配置读写锁
     */
    private static readonly Lock Lock = new();

    /**
     * 获取全部收藏，按收藏时间倒序
     * @return 收藏列表快照
     */
    public static EntityFavoriteItem[] GetAll()
    {
        lock (Lock)
        {
            return [.. GetItems().OrderByDescending(item => item.FavoritedAt)];
        }
    }

    /**
     * 添加或更新收藏
     * 相同 type + serverId 视为同一条，直接覆盖；超过数量上限时抛出异常
     * @param item 收藏项
     * @return 保存后的收藏项
     */
    public static EntityFavoriteItem AddOrUpdate(EntityFavoriteItem item)
    {
        lock (Lock)
        {
            var items = GetItems();
            var index = items.FindIndex(x => x.Type.Equals(item.Type) && x.ServerId.Equals(item.ServerId));
            if (index >= 0)
            {
                items[index] = item;
            }
            else
            {
                if (items.Count >= MaxItems)
                {
                    throw new ErrorCode(400, $"收藏数量已达上限（{MaxItems}）").ThrowException(item.ServerId);
                }
                items.Add(item);
            }
            Save(items);
            return item;
        }
    }

    /**
     * 取消收藏
     * @param type 收藏类型
     * @param serverId 服务器ID
     */
    public static void Remove(string type, string serverId)
    {
        lock (Lock)
        {
            var items = GetItems();
            if (items.RemoveAll(item => item.Type.Equals(type) && item.ServerId.Equals(serverId)) > 0)
            {
                Save(items);
            }
        }
    }

    /**
     * 读取收藏列表副本，避免调用方直接修改配置内的列表
     */
    private static List<EntityFavoriteItem> GetItems()
    {
        var items = FavoritesConfig.Config.GetValue<List<EntityFavoriteItem>>("items");
        return [.. items];
    }

    /**
     * 将收藏列表写回 favorites.json
     * @param items 收藏列表
     */
    private static void Save(List<EntityFavoriteItem> items)
    {
        FavoritesConfig.Config.SetValue("items", items);
    }
}

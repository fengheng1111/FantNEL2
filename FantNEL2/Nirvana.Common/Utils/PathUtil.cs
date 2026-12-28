using System;
using System.IO;

namespace Nirvana.Common.Utils;

/**
 * 应用路径工具
 * 按运行平台统一确定资源、更新、日志等分类目录的位置
 */
public static class PathUtil
{

    /**
     * 更新文件根目录
     */
    public static string UpdatePath => Path.Combine(AppContext.BaseDirectory, "update");

    /**
     * 便携版更新暂存目录
     */
    public static string PortableUpdatePath => Path.Combine(UpdatePath, "portable");

    /**
     * 便携版更新清单文件
     */
    public static string PortableUpdateManifestPath => Path.Combine(UpdatePath, "portable.json");

    /**
     * 资源根目录
     */
    public static string ResourcePath => Path.Combine(AppContext.BaseDirectory, "resources");

    /**
     * 日志目录
     */
    public static string LogsPath => Path.Combine(ResourcePath, "logs");

    /**
     * 更新器资源目录
     */
    public static string UpdateResourcePath => Path.Combine(ResourcePath, "update_resource");

    /**
     * 插件目录
     */
    public static string PluginsPath => Path.Combine(ResourcePath, "plugins");

    /**
     * 游戏资源根目录
     */
    public static string GameResourcePath => Path.Combine(ResourcePath, "game_resource");

    /**
     * 游戏版本文件缓存目录
     */
    public static string GameVersionCachePath => Path.Combine(GameResourcePath, "version_cache");

    /**
     * 游戏验证资源目录
     */
    public static string GameAuthResourcePath => Path.Combine(GameResourcePath, "auth_resource");

    /**
     * 游戏通用资源根目录
     */
    public static string GameResourceBasePath => Path.Combine(GameResourcePath, "games");

    /**
     * 游戏 .minecraft 目录
     */
    public static string GameMcPath => Path.Combine(GameResourceBasePath, ".minecraft");

    /**
     * 游戏版本目录
     */
    public static string GameVersionPath => Path.Combine(GameMcPath, "versions");

    /**
     * 游戏依赖库（libraries）目录
     */
    public static string GameLibrariesPath => Path.Combine(GameMcPath, "libraries");

    /**
     * 服务器资源目录
     */
    public static string ServerResourcePath => Path.Combine(GameResourcePath, "server_resource");

    /**
     * 租赁服列表 JSON 缓存文件
     */
    public static string RentalServerListCachePath => Path.Combine(GameResourcePath, "rental_server_list.json");

    /**
     * 游戏异常包目录
     */
    public static string GameExceptionPath => Path.Combine(GameResourcePath, "packet_exception");

    /**
     * 静态网站资源目录
     */
    public static string WebSitePath => Path.Combine(ResourcePath, "static");

    /**
     * 静态网站静态资源目录
     */
    public static string ResourcesPath => Path.Combine(WebSitePath, "resources");

    /**
     * 过滤模板目录
     */
    public static string FilterTemplatePath => Path.Combine(ResourcesPath, "fltmp");
}

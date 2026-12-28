using System;

namespace Nirvana.Services;

/**
 * Web 路由常量
 */
public static class WebConstants
{
    /**
     * 页面与 API 路由定义
     */
    public static class Pages
    {
        /**
         * API 路由前缀
         */
        private static BaseWebMessage Api => new("/api/v1");

        /**
         * 主页面
         */
        public static BaseWebMessage Index => new("/index.html");

        /**
         * 主题API
         */
        public static BaseWebMessage Theme => new(Api, "theme");

        /**
         * 获取主信息API
         */
        public static BaseWebMessage MainConfig => new(Api, "index/main");

        /**
         * 涅槃账号登录与登录信息API
         */
        public static BaseWebMessage Nirvana => new(Api, "nirvana");

        /**
         * 打开指定网页API
         */
        public static BaseWebMessage OpenHref => new(Api, "open/href");

        /**
         * 游戏账号列表API
         */
        public static BaseWebMessage GameAccountList => new(Api, "gameaccounts");

        /**
         * 登录游戏账号API
         */
        public static BaseWebMessage GameAccountLogin => new(GameAccountList, "login");

        /**
         * 设置为优先游戏账号API
         */
        public static BaseWebMessage GameAccountSetPrimary => new(GameAccountList, "primary/{id}");

        /**
         * 随机登录游戏账号API（Nac4399 账号池）
         */
        public static BaseWebMessage GameAccountRandomLogin => new(GameAccountList, "random");

        /**
         * 发送短信验证码API（网易手机号登录）
         */
        public static BaseWebMessage GameAccountSmsCode => new(GameAccountList, "sms/{id}");

        /**
         * 安全验证API
         */
        public static BaseWebMessage SecurityVerify => new(Api, "security-verify");

        /**
         * 获取当前待处理的安全验证API
         */
        public static BaseWebMessage SecurityVerifyCurrent => new(SecurityVerify, "current");

        /**
         * 确认安全验证完成API
         */
        public static BaseWebMessage SecurityVerifyConfirm => new(SecurityVerify, "{id}/confirm");

        /**
         * 取消安全验证API
         */
        public static BaseWebMessage SecurityVerifyCancel => new(SecurityVerify, "{id}/cancel");

        /**
         * 设置游戏账号字段隐藏状态API
         */
        public static BaseWebMessage GameAccountHide => new(GameAccountList, "hide/{id}");

        /**
         * 删除游戏账号API
         */
        public static BaseWebMessage GameAccountId => new(GameAccountList, "{id}");

        /**
         * 验证码相关接口的路由前缀
         */
        private static BaseWebMessage Captcha => new(Api, "captcha");

        /**
         * 获取验证码图片API
         */
        public static BaseWebMessage Captcha4399 => new(Captcha, "c4399");

        /**
         * 识别验证码图片内容API
         */
        public static BaseWebMessage Captcha4399Content => new(Captcha, "c4399content");

        /**
         * 获取验证码IDAPI
         */
        public static BaseWebMessage Captcha4399Id => new(Captcha, "c4399id");

        /**
         * 刷新验证码API
         */
        public static BaseWebMessage Captcha4399Refresh => new(Captcha, "c4399refresh");

        /**
         * 租赁服务器列表API
         */
        public static BaseWebMessage RentalServerList => new(Api, "rentalservers/{page}");

        /**
         * 搜索租赁服务器API
         */
        public static BaseWebMessage RentalServerSearch => new(Api, "rentalservers/search");

        /**
         * 获取租赁服务器详情API
         */
        public static BaseWebMessage RentalServerDetail => new(Api, "rentalservers/detail/{serverId}");

        /**
         * 预取租赁服务器地址与线路API
         */
        public static BaseWebMessage RentalServerAddress => new(Api, "rentalservers/address/{serverId}");

        /**
         * 获取租赁服务器角色列表API
         */
        public static BaseWebMessage RentalServerRoleList => new(Api, "rentalservers/role/{serverId}");

        /**
         * 启动租赁服务器代理API
         */
        public static BaseWebMessage RentalServerStartProxy => new(Api, "rentalservers/proxy/{serverId}");

        /**
         * 获取租赁服务器多开角色列表API
         */
        public static BaseWebMessage RentalServerMultiRoles => new(Api, "rentalservers/multi/roles/{serverId}");

        /**
         * 批量启动租赁服务器代理API
         */
        public static BaseWebMessage RentalServerMultiStartProxy => new(Api, "rentalservers/multi/proxy/{serverId}");

        /**
         * 网络服务器列表API
         */
        public static BaseWebMessage NetServerList => new(Api, "netservers/{page}");

        /**
         * 搜索网络服务器API
         */
        public static BaseWebMessage NetServerSearch => new(Api, "netservers/search");

        /**
         * 获取网络服务器详情API
         */
        public static BaseWebMessage NetServerDetail => new(Api, "netservers/detail/{itemId}");

        /**
         * 获取网络服务器角色列表API
         */
        public static BaseWebMessage NetServerRoleList => new(Api, "netservers/role/{itemId}");

        /**
         * 启动网络服务器代理API
         */
        public static BaseWebMessage NetServerStartProxy => new(Api, "netservers/proxy/{itemId}");

        /**
         * 获取网络服务器多开角色列表API
         */
        public static BaseWebMessage NetServerMultiRoles => new(Api, "netservers/multi/roles/{itemId}");

        /**
         * 批量启动网络服务器代理API
         */
        public static BaseWebMessage NetServerMultiStartProxy => new(Api, "netservers/multi/proxy/{itemId}");

        /**
         * 获取网络服务器代理API
         */
        public static BaseWebMessage NetServerProxyList => new(Api, "netservers/proxy");

        /**
         * 关闭网络服务器服务API
         */
        public static BaseWebMessage NetServerEnd => new(Api, "netservers/close/{itemId}");

        /**
         * 游玩收藏列表API
         */
        public static BaseWebMessage Favorites => new(Api, "favorites");

        /**
         * 取消游玩收藏API
         */
        public static BaseWebMessage FavoriteRemove => new(Api, "favorites/{type}/{serverId}");

        /**
         * 系统配置列表API
         */
        public static BaseWebMessage SysConfig => new(Api, "system/config");

        /**
         * 获取与清空日志内容API
         */
        public static BaseWebMessage SysLogs => new(Api, "system/logs");

        /**
         * 获取当前主题名称API
         */
        public static BaseWebMessage SysTheme => new(Api, "system/theme");

        /**
         * 获取已安装插件列表API
         */
        public static BaseWebMessage SysPlugins => new(Api, "system/plugins");

        /**
         * 获取代理插件信息API
         */
        public static BaseWebMessage SysPluginInfo => new(Api, "system/plugins/{id}");

        /**
         * 获取可安装插件列表API
         */
        public static BaseWebMessage SysAvailablePluginsList => new(Api, "system/plugins/available");

        /**
         * 安装代理插件API
         */
        public static BaseWebMessage SysPluginInstall => new(Api, "system/plugins/{id}/install");

        /**
         * 禁用指定代理插件API
         */
        public static BaseWebMessage SysPluginDisable => new(Api, "system/plugins/{id}/disable");

        /**
         * 启用指定代理插件API
         */
        public static BaseWebMessage SysPluginEnable => new(Api, "system/plugins/{id}/enable");

        /**
         * 卸载指定代理插件API
         */
        public static BaseWebMessage SysPluginUninstall => new(Api, "system/plugins/{id}/uninstall");

        /**
         * 获取所有主队列任务API
         */
        public static BaseWebMessage MainQueueTasks => new(Api, "system/mainqueue");

        /**
         * 暂停指定主队列任务API
         */
        public static BaseWebMessage MainQueueTaskPause => new(Api, "system/mainqueue/{id}/pause");

        /**
         * 继续指定主队列任务API
         */
        public static BaseWebMessage MainQueueTaskContinue => new(Api, "system/mainqueue/{id}/continue");

        /**
         * 取消指定主队列任务API
         */
        public static BaseWebMessage MainQueueTaskStop => new(Api, "system/mainqueue/{id}/stop");
    }
}

/**
 * 基础 Web 消息路由
 * 使用占位主机拼接路径以构造 Uri，仅通过 LocalPath 保存与拼接路由，实际访问地址由 WebManager.CreateUri 生成
 * @param baseUrl 路由路径（不含主机地址）
 */
public class BaseWebMessage(string baseUrl) : Uri("http://localhost:13529" + baseUrl)
{
    /**
     * 基于父级路由拼接子路径
     * @param baseMessage 父级路由
     * @param baseUrl 子路径
     */
    public BaseWebMessage(BaseWebMessage baseMessage, string baseUrl) : this(baseMessage.LocalPath + "/" + baseUrl)
    {
    }

    /**
     * 基于当前路由创建完整访问 URI
     * @param path 追加到路由后的路径或查询字符串
     * @return 完整 URI
     */
    public Uri CreateUri(string path = "")
    {
        var uri = WebManager.CreateUri(LocalPath + path);
        return uri;
    }
}

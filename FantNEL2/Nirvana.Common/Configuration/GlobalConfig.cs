using System;

namespace Nirvana.Common.Configuration;

/**
 * 全局运行时配置
 */
public static class GlobalConfig
{
    /**
     * 应用版本
     */
    public const string Version = "1.0.0.0";

    /**
     * 主 Web 服务地址
     * WebManager 启动 Web 服务时写入，供需要本机 Web 地址的逻辑读取
     */
    public static Uri? MainWebUri { get; set; }
}

using System.Text.Json.Serialization;
using Nirvana.Main.Entities.Plugins;
using Nirvana.Main.Interceptor;

namespace Nirvana.Main.Models.Plugin;

/**
 * 插件状态信息（包含本地安装状态与依赖可用性）
 */
public class EntityPluginStatus
{
    /**
     * 插件是否被启用
     * -1: 未安装插件
     * 0: 未启用
     * 1: 已启用
     * 3: 插件自身或其任意层级依赖已禁用/已删除（禁止安装）
     */
    [JsonPropertyName("status")]
    public required int Status { get; init; }

    /**
     * 插件信息
     */
    [JsonPropertyName("plugin")]
    public required EntityPlugin Plugin { get; init; }

    /**
     * 创建插件状态
     * @param plugin 插件信息
     * @param pluginState 本地插件状态
     * @param dependenciesAvailable 插件所有层级的依赖是否均可用
     */
    public static EntityPluginStatus Create(EntityPlugin plugin, PluginState? pluginState, bool dependenciesAvailable)
    {
        var status = -1;
        if (pluginState is not null)
        {
            status = pluginState.IsEnabled ? 1 : 0;
        }
        // 插件自身或其任意层级依赖已禁用/已删除，禁止安装
        if (plugin.Status is not 1 || !dependenciesAvailable)
        {
            status = 3;
        }
        return new EntityPluginStatus
        {
            Status = status,
            Plugin = new EntityPlugin
            {
                Id = plugin.Id,
                Name = plugin.Name,
                Version = plugin.Version,
                Description = plugin.Description,
                Tag = plugin.Tag,
                Status = plugin.Status,
                IsOfficial = plugin.IsOfficial,
                DownloadCount = plugin.DownloadCount,
                AuthorName = plugin.AuthorName,
                DownloadUrl = plugin.DownloadUrl,
                DownloadSha256 = plugin.DownloadSha256,
                FileSize = plugin.FileSize,
                CreatedAt = plugin.CreatedAt,
                UpdatedAt = plugin.UpdatedAt,
                Dependencies = plugin.Dependencies
            }
        };
    }

}

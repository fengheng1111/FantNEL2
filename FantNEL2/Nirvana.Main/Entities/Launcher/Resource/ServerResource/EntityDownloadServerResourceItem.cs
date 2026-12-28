using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.Launcher.Resource.ServerResource;

/**
 * 服务器资源下载项
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityDownloadServerResourceItem
{
    /**
     * 子实体
     */
    [JsonPropertyName("sub_entities")]
    public required EntityDownloadServerResourceSubEntity[] SubEntities { get; init; }

    /**
     * 当前账号已领取的该资源数量
     */
    [JsonPropertyName("user_item_count")]
    public int UserItemCount { get; init; }
}

/**
 * 资源列表响应数据
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class EntityDownloadServerResourceList
{
    /**
     * 资源列表，对应 JSON 字段 list
     */
    [JsonPropertyName("list")]
    public required EntityDownloadServerResourceItem[] Items { get; init; }
}

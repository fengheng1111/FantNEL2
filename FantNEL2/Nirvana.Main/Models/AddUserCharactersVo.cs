using System.Text.Json.Serialization;

namespace Nirvana.Main.Models;

/**
 * 创建网络服角色请求
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class AddUserCharactersVo
{
    /**
     * 角色名称
     */
    [JsonPropertyName("name")]
    public required string Name { get; set; }
}

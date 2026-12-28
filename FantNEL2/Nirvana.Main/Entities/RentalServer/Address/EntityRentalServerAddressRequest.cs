using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities.RentalServer.Address;

/**
 * 租赁服进入地址查询请求
 */
public class EntityRentalServerAddressRequest
{
    /**
     * 租赁服ID
     */
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }

    /**
     * 服务器密码，无密码时传空字符串
     */
    [JsonPropertyName("pwd")]
    public string Pwd { get; set; } = string.Empty;
}

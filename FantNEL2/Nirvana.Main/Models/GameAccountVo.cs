using System;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Models;

/**
 * 游戏账号信息
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class GameAccountVo
{

    /**
     * 账户ID
     */
    [JsonPropertyName("id")]
    public Guid Id { get; init; } = Guid.NewGuid();

    /**
    * 账户名称
    */
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /**
     * 账户模式
     */
    [JsonPropertyName("mode")]
    public required string Mode { get; init; }

    /**
     * 账户类型
     */
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    /**
     * 账户账号
     */
    [JsonPropertyName("account")]
    public string? Account { get; init; }

    /**
     * 账户密码
     */
    [JsonPropertyName("password")]
    public string? Password { get; init; }

    /**
    * Cookie/SAuth 账号
    */
    [JsonPropertyName("sAuth")]
    public string? SAuth { get; init; }
}

/**
 * 游戏账号隐藏状态视图
 */
// ReSharper disable once ClassNeverInstantiated.Global
public class GameAccountHideVo
{
    /**
     * 是否隐藏用户ID
     */
    [JsonPropertyName("hide_user_id")]
    public bool HideUserId { get; init; }

    /**
     * 是否隐藏账号
     */
    [JsonPropertyName("hide_account")]
    public bool HideAccount { get; init; }
}

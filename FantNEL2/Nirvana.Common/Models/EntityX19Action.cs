using System;
using System.Collections.Generic;

namespace Nirvana.Common.Models;

/**
 * X19 请求信息，可在请求过程中修改请求头与请求内容
 */
public class EntityX19Action
{
    /**
     * 请求头
     */
    public required Dictionary<string, string> Headers = [];
    /**
     * 请求地址
     */
    public required Uri Url;
    /**
     * 请求内容，用于参与 token 签名
     */
    public string Content = string.Empty;

    /**
     * 从请求头获取账号ID
     * @return 请求头 user-id 的值，不存在时为 null
     */
    protected string? GetUserId()
    {
        var userId = Headers.GetValueOrDefault("user-id");
        return userId;
    }

    /**
     * 用实际发出的请求信息覆盖当前实体的请求地址、内容与请求头
     * @param action 请求信息
     */
    public void SyncAction(EntityX19Action action)
    {
        Url = action.Url;
        Content = action.Content;
        Headers = action.Headers;
    }

}

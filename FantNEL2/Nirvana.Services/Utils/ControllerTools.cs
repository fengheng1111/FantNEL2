using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using EmbedIO;
using Nirvana.Common.Utils.Errors;

namespace Nirvana.Services.Utils;

/**
 * 控制器通用扩展方法
 */
public static class ControllerTools
{
    /**
     * 业务错误码响应扩展
     */
    extension(ErrorCode errorCode)
    {
        /**
         * 将业务错误码以 JSON 响应写回
         * @param ctx 当前 HTTP 上下文
         */
        public async Task SendJsonAsync(IHttpContext ctx)
        {
            var body = errorCode.ToJsonString();
            await ctx.SendJsonAsync(body);
        }

        /**
         * 将业务错误码及附加数据以 JSON 响应写回
         * @param ctx 当前 HTTP 上下文
         * @param data 响应附带的数据
         */
        public async Task SendJsonAsync<T>(IHttpContext ctx, T? data)
        {
            var body = errorCode.ToJsonString(data);
            await ctx.SendJsonAsync(body);
        }
    }

    /**
     * HTTP 请求上下文处理扩展
     */
    extension(IHttpContext ctx)
    {
        /**
         * 读取 POST 请求体原始文本
         * @return 请求体文本
         */
        private async Task<string> GetPostBody()
        {
            return await new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding).ReadToEndAsync();
        }

        /**
         * 将 POST 请求体 JSON 反序列化为指定类型
         * @return 反序列化结果，JSON 为 null 时为 null
         */
        private async Task<T?> DeserializePostBody<T>()
        {
            var json = await ctx.GetPostBody();
            return JsonSerializer.Deserialize<T>(json);
        }

        /**
         * 将 POST 请求体 JSON 反序列化为指定类型，并确保结果不为 null
         * @return 非空的请求体对象
         * @throws ArgumentNullException 请求体为空或反序列化为 null 时抛出
         */
        public async Task<T> DeserializePostBodySafe<T>()
        {
            var obj = await ctx.DeserializePostBody<T>();
            ArgumentNullException.ThrowIfNull(obj);
            return obj;
        }

        /**
         * 将对象序列化为 JSON 并写回响应
         * @param body 响应对象
         */
        public async Task SendJsonAsync<T>(T body)
        {
            await ctx.SendJsonAsync(JsonSerializer.Serialize(body));
        }

        /**
         * 将已序列化的 JSON 字符串写回响应
         * @param body JSON 字符串
         */
        private async Task SendJsonAsync(string body)
        {
            await ctx.SendStringAsync(body, MimeType.Json, Encoding.UTF8);
        }

        /**
         * 将 HTML 字符串写回响应
         * @param body HTML 内容
         */
        public async Task SendHtmlAsync(string body)
        {
            await ctx.SendStringAsync(body, MimeType.Html, Encoding.UTF8);
        }

        /**
         * 获取路由参数值，缺失或为空白时抛出异常
         * @param key 路由参数名
         * @return 路由参数值
         */
        public string GetRouteValue(string key)
        {
            var itemId = ctx.Route[key];
            ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
            return itemId;
        }

        /**
         * 获取路由参数并解析为 Guid
         * @param key 路由参数名
         * @return 解析后的 Guid
         */
        public Guid GetRouteValueToGuid(string key)
        {
            var itemId = ctx.GetRouteValue(key);
            return Guid.Parse(itemId);
        }

        /**
         * 获取路由参数并解析为 int
         * @param key 路由参数名
         * @return 解析后的整数
         */
        public int GetRouteValueToInt(string key)
        {
            var itemId = ctx.GetRouteValue(key);
            return int.Parse(itemId);
        }

    }
}

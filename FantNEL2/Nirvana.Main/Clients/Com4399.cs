using Nirvana.Common.Configuration;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities.Com4399;
using Nirvana.Main.Utils;

namespace Nirvana.Main.Clients;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

/**
 * Com4399 客户端类
 * 用于与 Com4399 服务进行通信
 */
public static class Com4399
{

    /**
     * HTTP客户端
     */
    private static HttpClient _client = new(CreateHandler());

    /**
     * 创建HTTP客户端处理程序
     */
    private static HttpClientHandler CreateHandler()
    {
        return new HttpClientHandler
        {
            UseCookies = true,
            CookieContainer = new CookieContainer()
        };
    }

    /**
     * 密码登录
     *
     * @param username 用户名
     * @param password 密码
     * @param sessionId 验证码会话ID
     * @param captcha 验证码
     * @return sAuth 登录凭证
     */
    public static string LoginWithPassword(string username, string password, string sessionId, string captcha)
    {
        return LoginWithPasswordAsync(username, password, sessionId, captcha).GetAwaiter().GetResult();
    }

    /**
     * 密码登录异步
     *
     * @param username 用户名
     * @param password 密码
     * @param sessionId 验证码会话ID
     * @param captcha 验证码
     * @return sAuth 登录凭证
     */
    private static async Task<string> LoginWithPasswordAsync(string username, string password, string sessionId, string captcha)
    {
        // 清空cookie
        _client.Dispose();
        _client = new HttpClient(CreateHandler());

        // 获取oauth回调
        var request = new HttpRequestMessage(HttpMethod.Get, "https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770&game_key=115716");
        request.Headers.Add("User-Agent", "WPFLauncher/" + X19.GetLatestVersion());
        var oauthResp = await _client.SendAsync(request);
        var oauthText = await oauthResp.Content.ReadAsStringAsync();

        var oauthCallback = JsonSerializer.Deserialize<Entity4399OAuthCallback>(oauthText);
        ErrorCodes.DecryptError.IsNull(oauthCallback, oauthText);

        var queryParams = QueryBuilder.FromParameters(oauthCallback.Result);
        var clientId = queryParams.Get("client_id");
        var state = queryParams.Get("state");
        var ref1 = queryParams.Get("ref");

        // 构建登录参数
        var parameters = BuildLoginParameters(clientId, state, ref1);
        parameters.Add("username", username);
        parameters.Add("password", password);
        parameters.Add("captcha_id", sessionId);
        parameters.Add("captcha", captcha);

        // 执行登录请求
        var request1 = new HttpRequestMessage(HttpMethod.Post, "https://ptlogin.4399.com/oauth2/loginAndAuthorize.do?channel=&sdk=op&sdk_version=3.18.0.682");
        request1.Headers.Add("User-Agent", "WPFLauncher/" + X19.GetLatestVersion());
        request1.Headers.Add("Referer", "https://ptlogin.4399.com/oauth2/authorize.do");
        request1.Content = new StringContent(parameters.BuildQuery(), Encoding.UTF8, "application/x-www-form-urlencoded");
        var loginResponse = await _client.SendAsync(request1);

        var loginText = await loginResponse.Content.ReadAsStringAsync();

        // 找到错误信息
        var errText = ExtractErrorTip(loginText);
        if (errText.Length > 0)
        {
            throw new ErrorCode(500, errText).ThrowException(loginText);
        }

        // 校验响应是否包含 code 字段，提前拦截非预期内容
        if (!loginText.Contains("code"))
        {
            throw new ErrorCode(500, "Failed to deserialize: " + loginText).ThrowException(loginText);
        }

        var userInfoResponse = JsonSerializer.Deserialize<Entity4399UserInfoResponse>(loginText);

        if (userInfoResponse is null)
        {
            throw new ErrorCode(500, "Failed to deserialize: " + loginText).ThrowException(loginText);
        }

        if (!"100".Equals(userInfoResponse.Code))
        {
            throw new ErrorCode(500, userInfoResponse.Message).ThrowException(loginText);
        }

        var entity4399UserInfoResult = userInfoResponse.Result;

        // ReSharper disable once ConvertIfStatementToReturnStatement
        if (entity4399UserInfoResult is null)
        {
            throw new ErrorCode(500, "Failed to deserialize: " + loginText).ThrowException(loginText);
        }

        // 生成SAuth令牌
        return MgbSdk.GenerateSAuth(entity4399UserInfoResult.Uid.ToString(), entity4399UserInfoResult.State, "4399com", "ad");
    }

    /**
     * 从登录响应 HTML 中提取错误提示文本
     * @param html 登录响应内容
     * @return 错误提示文本，未找到时返回空字符串
     */
    private static string ExtractErrorTip(string html)
    {
        const string startMarker = "login_err_msg\">";
        const string endMarker = "</p>";

        var startIndex = html.IndexOf(startMarker, StringComparison.Ordinal);
        if (startIndex is -1)
        {
            return string.Empty;
        }

        startIndex += startMarker.Length;
        var endIndex = html.IndexOf(endMarker, startIndex, StringComparison.Ordinal);

        if (endIndex is -1)
        {
            return string.Empty;
        }

        // 提取内容并删除前后空格
        var content = html.Substring(startIndex, endIndex - startIndex);
        return content.Trim();
    }

    /**
     * 构建 4399 OAuth 登录参数
     * @param clientId OAuth 客户端ID
     * @param state OAuth 状态值
     * @param ref1 来源标识
     * @return 登录参数
     */
    private static QueryBuilder BuildLoginParameters(string clientId, string state, string ref1)
    {
        var queryBuilder = new QueryBuilder();
        queryBuilder.Add("isInputRealname", "false");
        queryBuilder.Add("isVaildRealname", "false");
        queryBuilder.Add("sec", "0");
        queryBuilder.Add("client_id", clientId);
        queryBuilder.Add("state", state);
        queryBuilder.Add("ref", ref1);
        queryBuilder.Add("response_type", "TOKEN");
        queryBuilder.Add("scope", "basic");
        queryBuilder.Add("bizId", "2100001792");
        queryBuilder.Add("auth_action", "ORILOGIN");
        queryBuilder.Add("redirect_uri", "https://m.4399api.com/openapi/oauth-callback.html?gamekey=44770&game_key=115716");
        return queryBuilder;
    }
}

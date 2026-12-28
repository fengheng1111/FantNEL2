using System;
using System.Net.Mime;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Nirvana.Common.Configuration;
using Nirvana.Common.Configuration.AppConfigs;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Nirvana.Main.Entities.FNetEase;
using Nirvana.Main.Models.FNetEase;
using Nirvana.Main.Utils;
using Serilog;

namespace Nirvana.Main.Clients;

/**
 * 网易账号客户端
 * 通过 163 服务完成网易邮箱与短信验证码登录，并生成 sAuth
 */
public static class FNetEase
{
    /**
     * 设备创建锁，避免并发登录/短信请求重复创建设备
     */
    private static readonly SemaphoreSlim DeviceLock = new(1, 1);

    /**
     * 登录网易账号
     * @param email 邮箱
     * @param password 密码
     * @return sAuth 登录凭证
    */
    public static string LoginEmail(string email, string password)
    {
        return LoginEmailAsync(email, password).GetAwaiter().GetResult();
    }

    /**
     * 登录网易账号异步
     * @param email 邮箱
     * @param password 密码
     * @return sAuth 登录凭证
    */
    private static async Task<string> LoginEmailAsync(string email, string password)
    {
        var (uniqueId, device) = await GetOrCreateDeviceAsync();
        var response = await RequestLoginAsync(email, password, uniqueId, device);
        // 触发安全验证时等待内嵌验证页完成，并使用同一设备与唯一标识重试一次登录，避免失败时反复弹出验证页
        for (var attempt = 0; response.User is null && response.VerifyUrl is not null && attempt < 1; attempt++)
        {
            Log.Information("[FNetEase] 触发登录安全验证，等待用户完成验证");
            if (!await SecurityVerifyService.VerifyRiskAsync(response.VerifyUrl))
            {
                break;
            }
            response = await RequestLoginAsync(email, password, uniqueId, device);
            if (response.User is null)
            {
                Log.Warning("[FNetEase] 安全验证后重试登录仍未完成，code={Code}，reason={Reason}", response.Code, response.Reason);
            }
        }
        // 登录成功
        if (response.User is not null)
        {
            return MgbSdk.GenerateSAuth(response.User.Id, response.User.Token, "netease", "pc", auth =>
            {
                auth.DeviceId = device.Id;
            });
        }
        // 登录失败
        if (response.Code is not null && response.Reason is not null)
        {
            throw new ErrorCode(response.Code.Value, response.Reason).ThrowException();
        }
        throw ErrorCodes.LoginResponseParseFailed.ThrowException();
    }

    /**
     * 请求邮箱登录接口
     * @param email 邮箱
     * @param password 密码
     * @param uniqueId 唯一标识
     * @param device 设备信息
     * @return 登录响应
     */
    private static async Task<EntityNetEaseLogin> RequestLoginAsync(string email, string password, string uniqueId, EntityNetEaseDeviceCache device)
    {
        var parameters = new EntityUsersParameters
        {
            Password = password.EncodeMd5(),
            Unique = uniqueId,
            Username = email
        };
        var parametersJson = JsonSerializer.Serialize(parameters);
        var encodeAes = parametersJson.EncodeAes(device.Key.DecodeHex());
        var encodeHex = encodeAes.EncodeHex();
        var queryBuilder = BuildBaseParams(device.SystemVersion);
        queryBuilder.Add("opt_fields", "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status");
        queryBuilder.Add("params", encodeHex);
        queryBuilder.Add("un", email.EncodeBase64());
        var queryString = queryBuilder.BuildQuery();
        return await X19Extensions.Service163.SendPostSync<EntityNetEaseLogin>($"/mpay/games/x19/devices/{device.Id}/users", queryString, MediaTypeNames.Application.FormUrlEncoded);
    }

    /**
     * 发送短信验证码
     * @param phoneNumber 手机号
     */
    public static void SendSmsCode(string phoneNumber)
    {
        SendSmsCodeAsync(phoneNumber).GetAwaiter().GetResult();
    }

    /**
     * 发送短信验证码异步
     * @param phoneNumber 手机号
     */
    private static async Task SendSmsCodeAsync(string phoneNumber)
    {
        var (_, device) = await GetOrCreateDeviceAsync();
        var queryBuilder = BuildBaseParams(device.SystemVersion);
        queryBuilder.Add("device_id", device.Id);
        queryBuilder.Add("mobile", phoneNumber);
        var response = await X19Extensions.Service163.SendPostSync<EntityNetEaseLogin>("/mpay/api/users/login/mobile/get_sms", queryBuilder.BuildQuery(), MediaTypeNames.Application.FormUrlEncoded);
        // 发送短信验证码失败
        if (response.Code is not null && response.Reason is not null)
        {
            throw new ErrorCode(response.Code.Value, response.Reason).ThrowException();
        }
        // 无法解析响应
        if (response.Code is not null || response.Reason is not null)
        {
            throw ErrorCodes.LoginResponseParseFailed.ThrowException();
        }
    }

    /**
     * 验证短信验证码
     * @param phoneNumber 手机号
     * @param smsCode 短信验证码
     * @return sAuth 登录凭证
     */
    public static string VerifySmsCode(string phoneNumber, string smsCode)
    {
        return VerifySmsCodeAsync(phoneNumber, smsCode).GetAwaiter().GetResult();
    }

    /**
     * 验证短信验证码异步
     * @param phoneNumber 手机号
     * @param smsCode 短信验证码
     * @return sAuth 登录凭证
     */
    private static async Task<string> VerifySmsCodeAsync(string phoneNumber, string smsCode)
    {
        var (_, device) = await GetOrCreateDeviceAsync();
        var response = await RequestVerifySmsAsync(phoneNumber, smsCode, device);
        // 触发安全验证时等待内嵌验证页完成，并使用同一设备重试验证一次
        for (var attempt = 0; response.Ticket is null && response.VerifyUrl is not null && attempt < 1; attempt++)
        {
            Log.Information("[FNetEase] 触发短信登录安全验证，等待用户完成验证");
            if (!await SecurityVerifyService.VerifyRiskAsync(response.VerifyUrl))
            {
                break;
            }
            response = await RequestVerifySmsAsync(phoneNumber, smsCode, device);
        }
        // 登录成功
        if (response.Ticket is not null)
        {
            return await FinishSmsCodeAsync(device, phoneNumber, smsCode, response.Ticket);
        }
        // 登录失败
        if (response.Code is not null && response.Reason is not null)
        {
            throw new ErrorCode(response.Code.Value, response.Reason).ThrowException();
        }
        throw ErrorCodes.LoginResponseParseFailed.ThrowException();
    }

    /**
     * 请求短信验证码校验接口
     * @param phoneNumber 手机号
     * @param smsCode 短信验证码
     * @param device 设备信息
     * @return 验证响应
     */
    private static async Task<EntityNetEaseVerifySmsCode> RequestVerifySmsAsync(string phoneNumber, string smsCode, EntityNetEaseDeviceCache device)
    {
        var queryBuilder = BuildBaseParams(device.SystemVersion);
        queryBuilder.Add("device_id", device.Id);
        queryBuilder.Add("mobile", phoneNumber);
        queryBuilder.Add("smscode", smsCode);
        queryBuilder.Add("up_content", string.Empty);
        return await X19Extensions.Service163.SendPostSync<EntityNetEaseVerifySmsCode>("/mpay/api/users/login/mobile/verify_sms", queryBuilder.BuildQuery(), MediaTypeNames.Application.FormUrlEncoded);
    }

    /**
     * 完成短信验证码登录
     * @param device 设备信息
     * @param phoneNumber 手机号
     * @param smsCode 短信验证码
     * @param ticket 登录票据
     * @return sAuth 登录凭证
     */
    private static async Task<string> FinishSmsCodeAsync(EntityNetEaseDeviceCache device, string phoneNumber, string smsCode, string ticket)
    {
        var queryBuilder = BuildBaseParams(device.SystemVersion);
        queryBuilder.Add("device_id", device.Id);
        queryBuilder.Add("mobile", phoneNumber);
        queryBuilder.Add("smscode", smsCode);
        queryBuilder.Add("up_content", string.Empty);
        queryBuilder.Add("opt_fields", "nickname,avatar,realname_status,mobile_bind_status,mask_related_mobile,related_login_status");
        queryBuilder.Add("ticket", ticket);
        var response = await X19Extensions.Service163.SendPostSync<EntityNetEaseLogin>("/mpay/api/users/login/mobile/finish?un=" + phoneNumber, queryBuilder.BuildQuery(), MediaTypeNames.Application.FormUrlEncoded);
        // 登录成功
        if (response.User is not null)
        {
            return MgbSdk.GenerateSAuth(response.User.Id, response.User.Token, "netease", "pc", auth =>
            {
                auth.DeviceId = device.Id;
            });
        }
        // 需要验证
        if (response.VerifyUrl is not null)
        {
            PlatformActions.OpenUrl(response.VerifyUrl);
        }
        // 登录失败
        if (response.Code is not null && response.Reason is not null)
        {
            throw new ErrorCode(response.Code.Value, response.Reason).ThrowException();
        }
        throw ErrorCodes.LoginResponseParseFailed.ThrowException();
    }

    /**
     * 获取或创建设备信息
     * 设备与唯一标识持久化保存，后续登录复用同一设备，避免每次登录都被判定为新设备
     * @return 唯一标识与设备信息
     */
    private static async Task<(string UniqueId, EntityNetEaseDeviceCache Device)> GetOrCreateDeviceAsync()
    {
        await DeviceLock.WaitAsync();
        try
        {
            // 唯一标识不存在时生成并持久化
            var uniqueId = AppConfig.Config.GetValueTo<string>("netease_unique");
            if (string.IsNullOrWhiteSpace(uniqueId))
            {
                uniqueId = Guid.NewGuid().ToString().Replace("-", "");
                AppConfig.Config.SetValue("netease_unique", uniqueId);
            }
            // 设备信息已缓存时直接复用
            var cachedNode = AppConfig.Config.GetValueTo<JsonNode>("netease_device");
            if (cachedNode is not null)
            {
                try
                {
                    var cached = cachedNode.Deserialize<EntityNetEaseDeviceCache>();
                    if (cached is not null && !string.IsNullOrWhiteSpace(cached.Id) && !string.IsNullOrWhiteSpace(cached.Key))
                    {
                        if (string.IsNullOrWhiteSpace(cached.SystemVersion))
                        {
                            cached.SystemVersion = RandomUtil.GetRandomWindowSystemVersion();
                        }
                        return (uniqueId, cached);
                    }
                }
                catch (Exception e)
                {
                    Log.Warning(e, "[FNetEase] 读取本地设备信息失败，将重新创建设备");
                }
            }
            // 注册新设备并持久化
            var systemVersion = RandomUtil.GetRandomWindowSystemVersion();
            var device = await CreateDeviceAsync(uniqueId, systemVersion);
            var cache = new EntityNetEaseDeviceCache
            {
                Id = device.Id,
                Key = device.Key,
                SystemVersion = systemVersion
            };
            AppConfig.Config.SetValue("netease_device", JsonSerializer.SerializeToNode(cache));
            return (uniqueId, cache);
        }
        finally
        {
            DeviceLock.Release();
        }
    }

    /**
     * 注册网易设备
     * @param uniqueId 唯一标识
     * @param systemVersion 系统版本号
     * @return 设备信息
     */
    private static async Task<EntityNetEaseDevicesDevice> CreateDeviceAsync(string uniqueId, string systemVersion)
    {
        var queryBuilder = BuildBaseParams(systemVersion);
        queryBuilder.Add("unique_id", uniqueId);
        queryBuilder.Add("brand", "Microsoft");
        queryBuilder.Add("device_model", "pc_mode");
        queryBuilder.Add("device_name", "PC-" + RandomUtil.GetRandomString(12));
        queryBuilder.Add("device_type", "Computer");
        queryBuilder.Add("init_urs_device", "0");
        queryBuilder.Add("mac", RandomUtil.GetRandomMacAddress());
        queryBuilder.Add("resolution", "1920x1080");
        queryBuilder.Add("system_name", "windows");
        queryBuilder.Add("system_version", $"10.0.{systemVersion}");
        var content = queryBuilder.BuildQuery();
        var devices = await X19Extensions.Service163.SendPostSync<EntityNetEaseDevices>("/mpay/games/x19/devices", content, MediaTypeNames.Application.FormUrlEncoded);
        return devices.Device;
    }

    /**
     * 构建网易账号接口公共参数
     * @param windowSystemVersion Windows 系统版本号
     * @return 公共查询参数
     */
    private static QueryBuilder BuildBaseParams(string windowSystemVersion)
    {
        var queryBuilder = new QueryBuilder();
        queryBuilder.Add("app_channel", "netease");
        queryBuilder.Add("app_mode", "2");
        queryBuilder.Add("app_type", "games");
        queryBuilder.Add("arch", "win_x64");
        queryBuilder.Add("cv", "c4.2.0");
        queryBuilder.Add("mcount_app_key", "EEkEEXLymcNjM42yLY3Bn6AO15aGy4yq");
        queryBuilder.Add("mcount_transaction_id", "0");
        queryBuilder.Add("process_id", $"{Environment.ProcessId}");
        queryBuilder.Add("sv", $"10.0.{windowSystemVersion}");
        queryBuilder.Add("updater_cv", "c1.0.0");
        queryBuilder.Add("game_id", "x19");
        queryBuilder.Add("gv", X19.GetLatestVersion());
        return queryBuilder;
    }

}

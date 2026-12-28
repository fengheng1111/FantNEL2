using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Nirvana.Common.Utils;
using Nirvana.Common.Utils.Errors;
using Serilog;

namespace Nirvana.Common.Configuration.AppConfigs;

/**
 * JSON 配置文件访问器
 * 启动时加载配置项默认值并从文件读取覆盖，写入时加锁并整体保存
 */
public class AppConfig
{

    /**
     * 用于锁住配置文件的读写操作，防止并发访问导致的异常
     */
    private readonly Lock _lock = new();

    /**
     * 配置文件路径，常用于保存配置
     */
    private readonly string _filePath;

    /**
     * 配置值列表，用于存储配置文件中的所有配置项
     */
    private readonly List<IConfigValue> _configValues;

    /**
     * 全局系统配置，对应 resources/config.json
     */
    public static readonly AppConfig Config = Create("config.json",
        new ConfigValue<bool>("hide_account")
        {
            Default = true
        }, // 隐藏账号
        new ConfigValue<bool>("auto_login_game")
        {
            Default = true
        }, // 主动登录游戏
        new ConfigValue<bool>("auto_login_game_cookie")
        {
            Default = true
        }, // 主动登录 Cookie
        new ConfigValue<bool>("auto_update_plugin")
        {
            Default = true
        }, // 自动更新插件
        new ConfigValue<string>("nirvana_account")
        {
            Default = string.Empty
        }, // 涅槃账号
        new ConfigValue<string>("nirvana_token")
        {
            Default = string.Empty
        }, // 涅槃在线密钥
        new ConfigValue<JsonNode>("netease_device")
        {
            Default = null
        }, // 163Email 设备 ID
        new ConfigValue<string>("netease_unique")
        {
            Default = string.Empty
        }, // 163Email 唯一标识
        new ConfigValue<string>("theme")
        {
            Default = "default"
        }, // 界面主题
        new ConfigValue<bool>("packet_exception_enable")
        {
            Default = true
        }, // 包异常管理器功能是否开启
        new ConfigValue<int[]>("disabled_plugin_ids")
        {
            Default = []
        } // 禁用插件ID
    );

    /**
     * 在资源目录下创建配置文件访问器
     * @param fileName 配置文件名
     * @param configValues 配置项列表
     * @return 配置访问器
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public static AppConfig Create(string fileName, params List<IConfigValue> configValues)
    {
        return new AppConfig(Path.Combine(PathUtil.ResourcePath, fileName), configValues);
    }

    /**
     * 创建配置文件访问器，先将配置项重置为默认值再读取文件覆盖，文件不存在时自动生成
     * @param filePath 配置文件路径
     * @param configValues 配置项列表
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public AppConfig(string filePath, params List<IConfigValue> configValues)
    {
        _filePath = filePath;
        _configValues = configValues;
        // 值类型配置的 _value 默认是零值而非 Default，先统一初始化为 Default，再由配置文件覆盖
        foreach (var configValue in _configValues)
        {
            configValue.SetFrom(null);
        }
        Flush();
    }

    /**
     * 刷新配置
     * 从配置文件中读取配置
     */
    private void Flush()
    {
        lock (_lock)
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return;
                }
                var context = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(context))
                {
                    return;
                }
                var jsonObject = JsonSerializer.Deserialize<JsonObject>(context);
                if (jsonObject is null)
                {
                    return;
                }
                foreach (var configValue in jsonObject)
                {
                    try
                    {
                        SetValue(configValue.Key, configValue.Value, false);
                    }
                    catch (Exception e)
                    {
                        Log.Error(e, "初始化 {FilePath} 配置 {Name} 失败", _filePath, configValue.Key);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(e, "刷新 {FilePath} 配置失败 : {Message}", _filePath, e.Message);
            }
        }
    }

    /**
     * 获取配置值
     * @param name 配置名称
     * @return 配置值
     * @throws KeyNotFoundException 如果配置值不存在
     */
    private IConfigValue GetConfig(string name)
    {
        var configValue = _configValues.FirstOrDefault(obj => obj.EqualsName(name));
        return configValue ?? throw new KeyNotFoundException();
    }

    /**
     * 设置配置值
     * @param name 配置名称
     * @param value 配置值
     * @param save 是否保存配置文件
     */
    private void SetValue(string name, object? value, bool save)
    {
        GetConfig(name).SetFrom(value);
        if (save)
        {
            SaveConfig();
        }
    }

    /**
    * 设置配置值并自动保存配置
    * @param name 配置名称
    * @param value 配置值
    */
    public void SetValue(string name, object? value)
    {
        SetValue(name, value, true);
    }

    /**
     * 获取配置的字符串，包含默认值
     * @return 配置的字符串
     */
    public override string ToString()
    {
        return ToString(true);
    }

    /**
     * 获取配置的字符串
     * @param showDefault 是否包含默认值
     * @return 配置的字符串
     */
    private string ToString(bool showDefault)
    {
        return JsonSerializer.Serialize(GetJsonObject(showDefault));
    }

    /**
     * 获取配置的 JsonObject，可自由控制是否包含默认值
     * @param showDefault 是否包含默认值
     * @return 配置的 JsonObject
     */
    public JsonObject GetJsonObject(bool showDefault = true)
    {
        var jsonObj = new JsonObject();
        // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
        foreach (var obj in _configValues)
        {
            if (showDefault || !obj.IsDefault())
            {
                obj.ToAdd(jsonObj);
            }
        }
        return jsonObj;
    }

    /**
     * 安全保存配置
     */
    private void SaveConfig()
    {
        lock (_lock)
        {
            File.WriteAllText(_filePath, ToString(false), Encoding.UTF8);
        }
    }

    /**
     * 获取配置值
     * @param name 配置名称
     * @return 配置值
     * @throws KeyNotFoundException 如果配置值不存在
     * @throws InvalidOperationException 如果配置值无法转换为指定类型
     */
    // ReSharper disable once MemberCanBePrivate.Global
    public T? GetValueTo<T>(string name)
    {
        var config = GetConfig(name);
        if (config is ConfigValue<T> configValue)
        {
            return configValue.GetValue();
        }
        throw new InvalidOperationException();
    }

    /**
     * 获取配置值
     * @param name 配置名称
     * @return 配置值
     * @throws ArgumentNullException 值为空
     * @throws KeyNotFoundException 如果配置值不存在
     * @throws InvalidOperationException 如果配置值无法转换为指定类型
    */
    public T GetValue<T>(string name)
    {
        var context = GetValueTo<T>(name);
        ArgumentNullException.ThrowIfNull(context);
        return context;
    }

    /**
     * 比较配置值是否相等
     * @param name 配置名称
     * @param value 配置值
     * @return 是否相等
     * @throws KeyNotFoundException 如果配置值不存在
     * @throws InvalidOperationException 如果配置值无法转换为指定类型
    */
    public bool EqualsTo<T>(string name, T value)
    {
        var context = GetValueTo<T>(name);
        if (context is null)
        {
            return value is null;
        }
        return context.Equals(value);
    }

    /**
     * 比较配置值是否相等，并按比较结果返回对应值
     * @param name 配置名称
     * @param value 配置值
     * @param trueValue 相等时返回的值
     * @param falseValue 不相等时返回的值
     * @return 比较结果对应的值
     * @throws KeyNotFoundException 如果配置值不存在
     * @throws InvalidOperationException 如果配置值无法转换为指定类型
     */
    public TE EqualsTo<T, TE>(string name, T value, TE trueValue, TE falseValue)
    {
        return EqualsTo(name, value) ? trueValue : falseValue;
    }

    /**
     * 获取涅槃账号与在线密钥并校验
     * 未提供任何错误回调时，账号或密钥为空会直接抛出异常；否则分别触发对应回调
     * @param onError 存在错误时均会触发的回调
     * @param onAccountError 账号为空时触发的回调
     * @param onTokenError 密钥为空时触发的回调
     * @return 账号 和 在线密钥
     * @throws CodeException 账号或密钥为空且未提供错误回调
     */
    public static (string Account, string Token) GetAccount(Action? onError = null, Action? onAccountError = null, Action? onTokenError = null)
    {
        // 从配置文件中获取账号和密码
        var account = Config.GetValue<string>("nirvana_account");
        var token = Config.GetValue<string>("nirvana_token");
        // 校验账号和密码是否为空
        if (string.IsNullOrWhiteSpace(account))
        {
            if (onError is null && onAccountError is null && onTokenError is null)
            {
                throw ErrorCodes.AccountError.ThrowException();
            }
            onError?.Invoke();
            onAccountError?.Invoke();
        }
        // ReSharper disable once InvertIf
        if (string.IsNullOrWhiteSpace(token))
        {
            if (onError is null && onAccountError is null && onTokenError is null)
            {
                throw ErrorCodes.PasswordError.ThrowException();
            }
            onError?.Invoke();
            onTokenError?.Invoke();
        }
        return (account, token);
    }

}

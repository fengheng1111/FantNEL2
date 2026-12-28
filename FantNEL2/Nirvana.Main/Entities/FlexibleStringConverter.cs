using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities;

/**
 * 兼容数字与字符串形式的字符串字段。
 * 例如 entity_id 可能返回 4681772002453086237，也可能返回 "4681772002453086237"。
 */
public sealed class FlexibleStringConverter : JsonConverter<string>
{
    /**
     * 读取字符串，兼容数字与字符串形式
     */
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // ReSharper disable once SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
        return reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number => reader.GetInt64().ToString(),
            _ => throw new JsonException($"FlexibleStringConverter 不支持 TokenType: {reader.TokenType}")
        };
    }

    /**
     * 写入字符串，空值时写入 null
     */
    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }
        writer.WriteStringValue(value);
    }
}

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nirvana.Main.Entities;

/**
 * 兼容数字与字符串形式的整数
 * 例如 total 字段可能返回 12，也可能返回 "12"
 */
public sealed class FlexibleIntConverter : JsonConverter<int?>
{
    /**
     * 读取整数，兼容数字与字符串形式
     */
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // ReSharper disable once SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
        return reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetInt32(),
            JsonTokenType.String => int.TryParse(reader.GetString(), out var value) ? value : null,
            JsonTokenType.Null => null,
            _ => throw new JsonException($"无法将 {reader.TokenType} 解析为整数")
        };
    }

    /**
     * 写入整数，空值时写入 null
     */
    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteNumberValue(value.Value);
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using HyRest.OnBase.Core;

namespace HyRest.Utilities;

/// <summary>Writes a keyword's values as a JSON array of strings.</summary>
public class KeywordValuesToStringConverter : JsonConverter<KeywordValueCollection>
{
    /// <inheritdoc />
    public override KeywordValueCollection Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, KeywordValueCollection values, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var value in values)
        {
            JsonSerializer.Serialize(writer, value.ToString(), options);
        }
        writer.WriteEndArray();
    }
}
/// <summary>Writes a keyword value as a JSON string.</summary>
public class KeywordValueToStringConverter : JsonConverter<KeywordValue>
{
    /// <inheritdoc />
    public override KeywordValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, KeywordValue value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
/// <summary>Writes a keyword data type as its name.</summary>
public class DataTypeToStringConverter : JsonConverter<KeywordDataType>
{
    /// <inheritdoc />
    public override KeywordDataType Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected a string for Type.");

        string[] value = reader.GetString()?.Split(' ') ?? [];
        if (value.Length != 2)
            return new KeywordDataType { };
        return KeywordDataType.Get(value[0]);
    }
    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, KeywordDataType value, JsonSerializerOptions options)
    {
        writer.WriteStringValue($"{value.DataType} ({value.CommonType})");
    }
}
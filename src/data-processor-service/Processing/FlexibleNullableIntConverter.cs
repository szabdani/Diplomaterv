using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataProcessor.Processing;

/// <summary>
/// Reads a nullable int from JSON regardless of how the value is encoded
/// The Wyscout dataset is inconsistent about numeric fields: 
/// - Some fields are encoded as numbers (e.g. 4502)
/// - Some fields are encoded as JSON null
/// - Some fields are encoded as the literal string "null"
/// </summary>
public class FlexibleNullableIntConverter : JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                return reader.GetInt32();
            case JsonTokenType.String:
                return int.TryParse(reader.GetString(), out var value) ? value : null;
            default:
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteNumberValue(value.Value);
    }
}

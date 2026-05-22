using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace schedule_service.Infrastructure;

public sealed class FlexibleTimeOnlyJsonConverter : JsonConverter<TimeOnly>
{
    private static readonly string[] AcceptedFormats =
    [
        "HH':'mm",
        "H':'mm",
        "HH':'mm':'ss",
        "H':'mm':'ss"
    ];

    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Time value must be a string.");
        }

        var raw = reader.GetString();
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new JsonException("Time value cannot be empty.");
        }

        if (TimeOnly.TryParseExact(raw, AcceptedFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
        {
            return value;
        }

        if (TimeOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
        {
            return value;
        }

        throw new JsonException($"Invalid time format '{raw}'. Expected HH:mm or HH:mm:ss.");
    }

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("HH':'mm':'ss", CultureInfo.InvariantCulture));
    }
}

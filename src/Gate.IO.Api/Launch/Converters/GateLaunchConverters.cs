namespace Gate.IO.Api.Launch;

internal sealed class GateLaunchTextIntegerConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(long) || type == typeof(long?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(long?)) return null;
        if (reader.TokenType == JsonToken.String && reader.Value is string text
            && long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            return number;
        throw new JsonSerializationException("Invalid HODLer identifier or count");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        => writer.WriteValue(value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture));
}

internal sealed class GateLaunchPendingAmountConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
        => reader.TokenType == JsonToken.String && (string)reader.Value == "" ? null : base.ReadJson(reader, type, existing, serializer);
}

internal sealed class GateLaunchUtcTextConverter : JsonConverter
{
    private const string Format = "yyyy-MM-dd HH:mm:ss";
    public override bool CanConvert(Type type) => type == typeof(DateTime) || type == typeof(DateTime?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (type == typeof(DateTime?) && (reader.TokenType == JsonToken.Null || reader.Value is "")) return null;
        if (reader.TokenType == JsonToken.String) return ParseUtc((string)reader.Value);
        throw new JsonSerializationException("Expected a launch UTC date");
    }

    internal static DateTime ParseUtc(string text)
    {
        if (DateTime.TryParseExact(text, new[] { Format, Format + "'(UTC)'" }, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc))
            return utc;
        throw new JsonSerializationException("Expected a launch UTC date");
    }

    internal static string FormatUtc(DateTime value)
        => GateHistoryTime.WithUtcDefault(value).ToUniversalTime().ToString(Format, CultureInfo.InvariantCulture);

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        => writer.WriteValue(value == null ? null : FormatUtc((DateTime)value));
}

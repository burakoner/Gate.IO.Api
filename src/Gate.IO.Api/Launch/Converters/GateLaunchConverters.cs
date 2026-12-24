namespace Gate.IO.Api.Launch;

internal sealed class GateLaunchValueConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(string) || type == typeof(long) || type == typeof(long?)
        || type == typeof(int) || type == typeof(int?);
    public override bool CanWrite => false;

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && Nullable.GetUnderlyingType(type) != null) return null;
        if (type == typeof(string) && reader.TokenType == JsonToken.String) return reader.Value;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long number)
        {
            if (type == typeof(long) || type == typeof(long?)) return number;
            if ((type == typeof(int) || type == typeof(int?)) && number >= int.MinValue && number <= int.MaxValue) return (int)number;
        }
        throw new JsonSerializationException("Invalid launch field type");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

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

    internal static string FormatUtc(DateTime value) => value.ToUniversalTime().ToString(Format, CultureInfo.InvariantCulture);

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        => writer.WriteValue(value == null ? null : FormatUtc((DateTime)value));
}

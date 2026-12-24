namespace Gate.IO.Api.Converters;

internal sealed class GateUnixSecondsConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(DateTime) || type == typeof(DateTime?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(DateTime?)) return null;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long seconds)
        {
            try { return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime; }
            catch (ArgumentOutOfRangeException) { }
        }
        throw new JsonSerializationException("Expected Unix seconds");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else writer.WriteValue(new DateTimeOffset(GateHistoryTime.WithUtcDefault((DateTime)value)).ToUnixTimeSeconds());
    }
}

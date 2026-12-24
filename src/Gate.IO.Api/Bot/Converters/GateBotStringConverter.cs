namespace Gate.IO.Api.Bot;

// Keep opaque IDs, units, and stop expressions as strings without JSON token coercion.
internal sealed class GateBotStringConverter : JsonConverter<string>
{
    public override string ReadJson(JsonReader reader, Type type, string existing, bool hasExisting, JsonSerializer serializer)
        => reader.TokenType switch
        {
            JsonToken.Null => null,
            JsonToken.String => (string)reader.Value,
            _ => throw new JsonSerializationException($"Expected a Bot string at {reader.Path}"),
        };

    public override void WriteJson(JsonWriter writer, string value, JsonSerializer serializer) => writer.WriteValue(value);
}

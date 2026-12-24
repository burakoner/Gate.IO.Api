namespace Gate.IO.Api.Bot;

// Gate returns JSON text. Older snapshots used an object directly.
internal sealed class GateBotPreviewConverter : JsonConverter<JObject>
{
    public override JObject ReadJson(JsonReader reader, Type type, JObject existing, bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;
        if (reader.TokenType == JsonToken.StartObject) return JObject.Load(reader);
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Invalid Bot preview");

        using var input = new JsonTextReader(new System.IO.StringReader((string)reader.Value))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal,
        };
        var preview = JObject.Load(input, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        if (input.Read()) throw new JsonSerializationException("Expected a single Bot preview");
        return preview;
    }

    public override void WriteJson(JsonWriter writer, JObject value, JsonSerializer serializer)
        => writer.WriteValue(value?.ToString(Formatting.None));
}

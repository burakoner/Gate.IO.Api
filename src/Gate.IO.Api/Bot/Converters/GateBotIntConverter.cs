namespace Gate.IO.Api.Bot;

// Do not let fractional JSON values round to another leverage, count or flag.
internal sealed class GateBotIntConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(int) || type == typeof(int?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(int?)) return null;
        if (reader.TokenType == JsonToken.Integer && int.TryParse(Convert.ToString(reader.Value, CultureInfo.InvariantCulture),
            NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) return number;
        throw new JsonSerializationException($"Expected a Bot integer at {reader.Path}");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => writer.WriteValue((int?)value);
}

namespace Gate.IO.Api.Converters;

// Do not coerce a saved string or a nonzero number into a financial opt-in.
internal sealed class GateInstructionBooleanConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(bool?) || type == typeof(bool);

    public override object ReadJson(JsonReader reader, Type type, object value, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(bool?)) return null;
        if (reader.TokenType == JsonToken.Boolean) return reader.Value;
        throw new JsonSerializationException($"Expected an explicit boolean at {reader.Path}");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        => writer.WriteValue((bool?)value);
}

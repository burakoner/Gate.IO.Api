namespace Gate.IO.Api.Converters;

// Reject unrecognized values instead of selecting the enum default.
internal class GateExactEnumConverter<T> : JsonConverter where T : struct, Enum
{
    public override bool CanConvert(Type type) => type == typeof(T) || type == typeof(T?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(T?)) return null;
        if (reader.TokenType == JsonToken.String)
            foreach (T value in Enum.GetValues(typeof(T)))
                if (MapConverter.GetString(value) == (string)reader.Value) return value;
        throw new JsonSerializationException($"Unknown mapped enum at {reader.Path}");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else if (value is T item && Enum.IsDefined(typeof(T), item)) writer.WriteValue(MapConverter.GetString(item));
        else throw new JsonSerializationException("Invalid mapped enum");
    }
}

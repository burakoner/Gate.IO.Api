namespace Gate.IO.Api.Converters;

internal sealed class GateStrictValueConverter : JsonConverter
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
        throw new JsonSerializationException("Invalid field type");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

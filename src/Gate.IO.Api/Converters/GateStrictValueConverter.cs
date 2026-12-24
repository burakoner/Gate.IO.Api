namespace Gate.IO.Api.Converters;

internal sealed class GateStrictValueConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(string) || type == typeof(long) || type == typeof(long?)
        || type == typeof(int) || type == typeof(int?);
    public override bool CanWrite => false;

    // JsonTextReader normally returns Int64, while JObject.FromObject can preserve Int32.
    internal static bool TryReadInteger(JsonReader reader, out long number)
    {
        number = 0;
        if (reader.TokenType != JsonToken.Integer || reader.Value is not (int or long)) return false;
        number = Convert.ToInt64(reader.Value, CultureInfo.InvariantCulture);
        return true;
    }

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && Nullable.GetUnderlyingType(type) != null) return null;
        if (type == typeof(string) && reader.TokenType == JsonToken.String) return reader.Value;
        if (TryReadInteger(reader, out var number))
        {
            if (type == typeof(long) || type == typeof(long?)) return number;
            if ((type == typeof(int) || type == typeof(int?)) && number >= int.MinValue && number <= int.MaxValue) return (int)number;
        }
        throw new JsonSerializationException("Invalid field type");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

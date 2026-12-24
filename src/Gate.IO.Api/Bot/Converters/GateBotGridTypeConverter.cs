namespace Gate.IO.Api.Bot;

// Gate's grid type is numeric. Do not default omitted required fields to arithmetic.
internal sealed class GateBotGridTypeConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(GateBotGridPriceType) || type == typeof(GateBotGridPriceType?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(GateBotGridPriceType?)) return null;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long value && value is 0 or 1)
            return (GateBotGridPriceType)value;
        throw new JsonSerializationException("Expected grid price type 0 or 1");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else if (value is GateBotGridPriceType type && Enum.IsDefined(typeof(GateBotGridPriceType), type))
            writer.WriteValue((int)type);
        else throw new JsonSerializationException("Invalid grid price type");
    }
}

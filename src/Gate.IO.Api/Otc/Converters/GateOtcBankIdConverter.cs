namespace Gate.IO.Api.Otc;

// Gate specifies a positive decimal string on supplement and resubmit, unlike legacy compliance JSON.
internal sealed class GateOtcBankIdConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(long) || type == typeof(long?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(long?)) return null;
        if (reader.TokenType == JsonToken.String && reader.Value is string text && !text.StartsWith("0", StringComparison.Ordinal)
            && long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0) return id;
        throw new JsonSerializationException("Invalid bank identifier");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) { writer.WriteNull(); return; }
        if (value is not long id || id <= 0) throw new JsonSerializationException("Invalid bank identifier");
        writer.WriteValue(id.ToString(CultureInfo.InvariantCulture));
    }
}

namespace Gate.IO.Api.Converters;

// Financial instructions require exact decimal strings, not unquoted JSON numbers.
internal sealed class GateInstructionAmountConverter : GateFuturesOrderDecimalStringConverter
{
    internal bool AllowNull { get; set; }

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (AllowNull && type == typeof(decimal?) && reader.TokenType == JsonToken.Null) return null;
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Expected a decimal string");
        return base.ReadJson(reader, type, existing, serializer);
    }
}

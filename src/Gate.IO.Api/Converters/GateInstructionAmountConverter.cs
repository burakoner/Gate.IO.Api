namespace Gate.IO.Api.Converters;

// Financial instructions require exact decimal strings, not unquoted JSON numbers.
internal sealed class GateInstructionAmountConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Expected a decimal string");
        return base.ReadJson(reader, type, existing, serializer);
    }
}

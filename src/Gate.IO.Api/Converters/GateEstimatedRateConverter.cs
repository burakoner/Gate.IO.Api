namespace Gate.IO.Api.Converters;

/// <summary>Hourly rates are decimal strings. Only Unified documents "" as unavailable.</summary>
internal sealed class GateEstimatedRateConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existingValue, JsonSerializer serializer)
    {
        if (reader.TokenType != JsonToken.String)
            throw new JsonSerializationException("Expected a string interest rate");
        if (type == typeof(decimal?) && (string)reader.Value == "") return null;
        return base.ReadJson(reader, type, existingValue, serializer);
    }

    internal static JsonSerializer CreateSerializer()
        => JsonSerializer.Create(new JsonSerializerSettings { Converters = { new GateEstimatedRateConverter() } });
}

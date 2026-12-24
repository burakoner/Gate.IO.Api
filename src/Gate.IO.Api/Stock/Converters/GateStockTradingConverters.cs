namespace Gate.IO.Api.Stock;

// A missing or new session must not look like PreMarket (the legacy enum default).
internal sealed class GateStockTradingStatusConverter : JsonConverter<GateStockTradingStatus>
{
    public override GateStockTradingStatus ReadJson(JsonReader reader, Type type, GateStockTradingStatus existing,
        bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType is not (JsonToken.String or JsonToken.Null))
            throw new JsonSerializationException("Expected a stock trading status string");
        return reader.Value switch
        {
            "pre_market" => GateStockTradingStatus.PreMarket,
            "open" => GateStockTradingStatus.Open,
            "post_market" => GateStockTradingStatus.PostMarket,
            "night_market" => GateStockTradingStatus.NightMarket,
            "closed" => GateStockTradingStatus.Closed,
            "gt_lp" => GateStockTradingStatus.GateLiquidityProvider,
            _ => GateStockTradingStatus.Unknown,
        };
    }

    public override void WriteJson(JsonWriter writer, GateStockTradingStatus value, JsonSerializer serializer)
    {
        if (value == GateStockTradingStatus.Unknown) writer.WriteNull();
        else writer.WriteValue(MapConverter.GetString(value));
    }
}

internal sealed class GateStockTradeModeConverter : JsonConverter<GateStockTradeMode>
{
    public override GateStockTradeMode ReadJson(JsonReader reader, Type type, GateStockTradeMode existing,
        bool hasExisting, JsonSerializer serializer)
    {
        // The open-order example contains 3, which has no documented permissions.
        // Older saved models may contain the string form of a mapped integer.
        if (reader.TokenType is not (JsonToken.Integer or JsonToken.String or JsonToken.Null))
            throw new JsonSerializationException("Expected a stock trading mode");
        if (GateStrictValueConverter.TryReadInteger(reader, out var code)
            || reader.TokenType == JsonToken.String && long.TryParse((string)reader.Value, NumberStyles.None, CultureInfo.InvariantCulture, out code))
        {
            if (code is >= 0 and <= int.MaxValue && Enum.IsDefined(typeof(GateStockTradeMode), (int)code))
                return (GateStockTradeMode)code;
        }
        return GateStockTradeMode.Unknown;
    }

    public override void WriteJson(JsonWriter writer, GateStockTradeMode value, JsonSerializer serializer)
    {
        if (value == GateStockTradeMode.Unknown) writer.WriteNull();
        else writer.WriteValue((int)value);
    }
}

// Only used for the five current HTTP contracts, not for saved Stock models.
internal sealed class GateStockAmountConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (type == typeof(decimal?) && (reader.TokenType == JsonToken.Null || reader.Value is "")) return null;
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Expected a stock decimal string");
        return base.ReadJson(reader, type, existing, serializer);
    }
}

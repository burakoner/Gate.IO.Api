namespace Gate.IO.Api.StockOptions;

// All order sides are integers. Order type and validity are strings, never enum ordinals.
internal sealed class GateStockOptionEnumConverter<T> : JsonConverter where T : struct, Enum
{
    public override bool CanConvert(Type type) => type == typeof(T) || type == typeof(T?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        var target = typeof(T);
        if (target != type && reader.TokenType == JsonToken.Null) return null;
        if (IsNumber(target))
        {
            if (reader.TokenType == JsonToken.Integer && reader.Value is long n && n >= 0 && n <= int.MaxValue
                && Enum.IsDefined(target, (int)n))
                return Enum.ToObject(target, (int)n);
        }
        else if (reader.TokenType == JsonToken.String)
            foreach (T value in Enum.GetValues(target))
                if (MapConverter.GetString(value) == (string)reader.Value) return value;
        throw new JsonSerializationException("Invalid stock option enum");
    }

    private static bool IsNumber(Type type) => type == typeof(GateStockOptionOrderSide)
        || type == typeof(GateStockOptionOrderStatus) || type == typeof(GateStockOptionTradeMode);

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else if (!Enum.IsDefined(value.GetType(), value)) throw new JsonSerializationException("Invalid stock option enum");
        else if (IsNumber(value.GetType())) writer.WriteValue(Convert.ToInt32(value, CultureInfo.InvariantCulture));
        else writer.WriteValue(MapConverter.GetString((T)value));
    }
}

internal sealed class GateStockOptionAmountConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Expected a decimal string");
        return base.ReadJson(reader, type, existing, serializer);
    }
}

internal sealed class GateStockOptionOptionalAmountConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null || reader.Value is "") return null;
        if (reader.TokenType != JsonToken.String) throw new JsonSerializationException("Expected a decimal string");
        return base.ReadJson(reader, type, existing, serializer);
    }
}

internal sealed class GateStockOptionIdConverter : JsonConverter<long>
{
    public override long ReadJson(JsonReader reader, Type type, long existing, bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.String && long.TryParse((string)reader.Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out var id) && id > 0) return id;
        throw new JsonSerializationException("Expected a positive option order ID string");
    }

    public override void WriteJson(JsonWriter writer, long value, JsonSerializer serializer)
        => writer.WriteValue(value.ToString(CultureInfo.InvariantCulture));
}

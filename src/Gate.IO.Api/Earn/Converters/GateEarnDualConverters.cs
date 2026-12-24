namespace Gate.IO.Api.Earn;

// Preserve opaque preview tokens and reject duplicate or misspelled funding instructions in saved JSON.
internal sealed class GateEarnStockDualRequestConverter : JsonConverter
{
    public override bool CanWrite => false;
    public override bool CanConvert(Type type) => type == typeof(GateEarnStockDualOrderRequest)
        || type == typeof(GateEarnStockDualRefundRequest) || type == typeof(GateEarnStockDualReinvestUpdateRequest);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        var dates = reader.DateParseHandling;
        try
        {
            reader.DateParseHandling = DateParseHandling.None;
            var json = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (json.Properties().Any(p => p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal)))
                throw new JsonSerializationException("Expected Gate stock dual field names");
            var request = Activator.CreateInstance(type);
            using var input = json.CreateReader();
            serializer.Populate(input, request);
            return request;
        }
        finally { reader.DateParseHandling = dates; }
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

internal sealed class GateEarnDualIdStringConverter : JsonConverter<long>
{
    public override long ReadJson(JsonReader reader, Type type, long existing, bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.String && reader.Value is string text && !text.StartsWith("0", StringComparison.Ordinal)
            && long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0)
            return id;
        throw new JsonSerializationException("Expected a positive stock dual ID string");
    }

    public override void WriteJson(JsonWriter writer, long value, JsonSerializer serializer)
        => writer.WriteValue(value.ToString(CultureInfo.InvariantCulture));
}

internal sealed class GateEarnDualSwitchConverter : JsonConverter<bool?>
{
    public override bool? ReadJson(JsonReader reader, Type type, bool? existing, bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long flag && flag is 0 or 1) return flag == 1;
        throw new JsonSerializationException("Expected 0 or 1 for a stock dual instruction");
    }

    public override void WriteJson(JsonWriter writer, bool? value, JsonSerializer serializer)
    {
        if (value.HasValue) writer.WriteValue(value.Value ? 1 : 0);
        else writer.WriteNull();
    }
}

internal sealed class GateEarnDualValueConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(long) || type == typeof(long?) || type == typeof(int?) || type == typeof(string);
    public override bool CanWrite => false;

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type != typeof(long)) return null;
        if (type == typeof(string) && reader.TokenType == JsonToken.String) return reader.Value;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long number)
        {
            if (type == typeof(long) || type == typeof(long?)) return number;
            if (type == typeof(int?) && number >= int.MinValue && number <= int.MaxValue) return (int)number;
        }
        throw new JsonSerializationException("Invalid dual investment value");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

internal sealed class GateEarnDualTimeConverter : JsonConverter
{
    public override bool CanConvert(Type type) => type == typeof(DateTime) || type == typeof(DateTime?);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && type == typeof(DateTime?)) return null;
        if (reader.TokenType == JsonToken.Integer && reader.Value is long seconds)
        {
            try { return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime; }
            catch (ArgumentOutOfRangeException) { }
        }
        throw new JsonSerializationException("Expected Unix seconds");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else writer.WriteValue(new DateTimeOffset((DateTime)value).ToUnixTimeSeconds());
    }
}

internal sealed class GateEarnDualTypeConverter : JsonConverter
{
    public override bool CanConvert(Type type) => (Nullable.GetUnderlyingType(type) ?? type) == typeof(GateEarnDualOptionType)
        || (Nullable.GetUnderlyingType(type) ?? type) == typeof(GateEarnDualPlanStatus);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && Nullable.GetUnderlyingType(type) != null) return null;
        var text = reader.Value as string;
        if ((Nullable.GetUnderlyingType(type) ?? type) == typeof(GateEarnDualOptionType))
        {
            if (text == "put") return GateEarnDualOptionType.Put;
            if (text == "call") return GateEarnDualOptionType.Call;
        }
        else
        {
            if (text == "NOTSTARTED") return GateEarnDualPlanStatus.NotStarted;
            if (text == "ONGOING") return GateEarnDualPlanStatus.Ongoing;
            if (text == "ENDED") return GateEarnDualPlanStatus.Ended;
        }
        throw new JsonSerializationException("Invalid dual investment type or status");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else if (value is GateEarnDualOptionType option) writer.WriteValue(MapConverter.GetString(option));
        else writer.WriteValue(MapConverter.GetString((GateEarnDualPlanStatus)value));
    }
}

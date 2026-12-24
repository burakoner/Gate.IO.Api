namespace Gate.IO.Api.Converters;

// Reject ambiguous saved financial instructions before Json.NET can normalize names or values.
internal sealed class GateSavedInstructionConverter : JsonConverter
{
    public override bool CanWrite => false;
    public override bool CanConvert(Type type) => type == typeof(GateLaunchPoolOrderRequest)
        || type == typeof(GateLaunchPoolRedeemRequest) || type == typeof(GateHodlerAirdropOrderRequest)
        || type == typeof(GateCandyDropRegisterRequest)
        || type == typeof(GateEarnStockDualOrderRequest) || type == typeof(GateEarnStockDualRefundRequest)
        || type == typeof(GateEarnStockDualReinvestUpdateRequest)
        || type == typeof(GateStockOptionOrderRequest) || type == typeof(GateStockOptionOrderUpdateRequest)
        || type == typeof(GateStockOptionClosePositionRequest) || type == typeof(GateStockOptionCancelOrdersRequest);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        var dates = reader.DateParseHandling;
        try
        {
            reader.DateParseHandling = DateParseHandling.None;
            var json = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (json.Properties().Any(p => p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal)))
                throw new JsonSerializationException("Expected Gate instruction field names");
            var request = Activator.CreateInstance(type);
            using var input = json.CreateReader();
            serializer.Populate(input, request);
            return request;
        }
        finally { reader.DateParseHandling = dates; }
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

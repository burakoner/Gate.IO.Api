using Newtonsoft.Json.Serialization;

namespace Gate.IO.Api.Converters;

// Reject ambiguous saved financial instructions before Json.NET can normalize names or values.
internal sealed class GateSavedInstructionConverter : JsonConverter
{
    public override bool CanWrite => false;
    public override bool CanConvert(Type type) =>
        Attribute.GetCustomAttribute(type, typeof(JsonConverterAttribute)) is JsonConverterAttribute attribute
        && attribute.ConverterType == typeof(GateSavedInstructionConverter);

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (type == typeof(GateSpotOrderTpsl) && reader.TokenType == JsonToken.Null) return null;

        var dates = reader.DateParseHandling;
        try
        {
            reader.DateParseHandling = DateParseHandling.None;
            var json = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (type == typeof(GateCrossExOrderUpdateRequest))
            {
                // Old snapshots use CLR names. Never choose between two values for the same instruction.
                RestoreAlias(json, "Quantity", "qty");
                RestoreAlias(json, "Price", "price");
            }

            var contract = (JsonObjectContract)serializer.ContractResolver.ResolveContract(type);
            foreach (var field in json.Properties())
            {
                var property = contract.Properties.GetProperty(field.Name, StringComparison.Ordinal);
                if (property == null || property.Ignored || !property.Writable)
                    throw new JsonSerializationException("Expected exact Gate instruction field names");

                if ((type == typeof(GateFuturesTrailOrderUpdateRequest) || type == typeof(GateFuturesTrailOrderCancelRequest))
                    && property.UnderlyingName == "OrderId" && field.Value.Type != JTokenType.Null
                    && !GateOrderIdentity.TryRead(field.Value, out long _))
                    throw new JsonSerializationException("Expected a positive trail order ID");

                // An empty object cancels protection. No nonempty input may collapse to it.
                if (type == typeof(GateSpotOrderTpsl)
                    && (field.Value.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)field.Value)))
                    throw new JsonSerializationException("Expected a nonempty Spot TP/SL price string");
            }

            var request = Activator.CreateInstance(type);
            using var input = json.CreateReader();
            serializer.Populate(input, request);
            return request;
        }
        finally
        {
            reader.DateParseHandling = dates;
        }
    }

    private static void RestoreAlias(JObject json, string alias, string name)
    {
        if (!json.TryGetValue(alias, out var value)) return;
        if (json.ContainsKey(name)) throw new JsonSerializationException("Conflicting CrossEx amendment fields");
        json.Remove(alias);
        json.Add(name, value);
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

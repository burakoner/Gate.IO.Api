namespace Gate.IO.Api.Otc;

/// <summary>Preserves OTC submission strings before the default saved-JSON reader can normalize them into dates.</summary>
public class GateOtcBankJsonConverter : JsonConverter
{
    /// <inheritdoc />
    public override bool CanConvert(Type objectType)
        => typeof(GateOtcBankSubmission).IsAssignableFrom(objectType) || objectType == typeof(GateOtcBankCreateResponse)
        || objectType == typeof(GateOtcBankMaterialFile)
        || objectType == typeof(GateOtcMarkOrderPaidRequest);

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        if (reader.TokenType != JsonToken.StartObject) throw new JsonSerializationException("Expected an OTC submission JSON object");
        var dateHandling = reader.DateParseHandling;
        JObject json;
        try
        {
            reader.DateParseHandling = DateParseHandling.None;
            json = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        }
        finally { reader.DateParseHandling = dateHandling; }
        // Json.NET also matches DTO property names case-insensitively. Never let a second
        // spelling override an earlier instruction (notably agreement_accepted).
        if (json.Properties().Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != json.Count)
            throw new JsonSerializationException("Ambiguous OTC submission field");
        object result = Activator.CreateInstance(objectType);
        using var tokenReader = json.CreateReader();
        serializer.Populate(tokenReader, result);
        if (result is GateOtcBankSupplementRequest or GateOtcBankResubmitRequest
            && string.IsNullOrWhiteSpace(((GateOtcBankSubmission)result).RequestId))
            throw new JsonSerializationException("An explicit request_id is required");
        return result;
    }

    /// <inheritdoc />
    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) => throw new NotSupportedException();
}

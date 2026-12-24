namespace Gate.IO.Api.Converters;

/// <summary>Reject ambiguous responses without copying sensitive payloads into parser errors.</summary>
internal sealed class GateSensitiveEnvelopeConverter : JsonConverter
{
    public override bool CanConvert(Type objectType) => objectType == typeof(JToken);
    public override bool CanWrite => false;

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        try { return JToken.ReadFrom(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error }); }
        catch (JsonException) { return null; }
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        => throw new NotSupportedException();
}

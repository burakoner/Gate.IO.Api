namespace Gate.IO.Api.Converters;

/// <summary>Reject ambiguous responses without copying sensitive payloads into parser errors.</summary>
internal sealed class GateSensitiveEnvelopeConverter : JsonConverter
{
    internal static JsonSerializer CreateSerializer() => JsonSerializer.Create(new JsonSerializerSettings
    {
        DateParseHandling = DateParseHandling.None,
        CheckAdditionalContent = true,
        Converters = { new GateSensitiveEnvelopeConverter() },
    });

    // RawResponse can normalize dates and duplicate names before the supplied serializer runs.
    internal static JObject ReadObject(RestCallResult<JToken> result, JsonSerializer serializer)
    {
        if (string.IsNullOrEmpty(result.Raw)) return result.Data as JObject;
        using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
        try { return serializer.Deserialize<JToken>(reader) as JObject; }
        catch (JsonException) { return null; }
    }

    // Only check Gate's envelope or data keys, never opaque signed form fields.
    internal static bool HasUnexpectedNames(JObject value) => value.Properties().Any(p =>
        p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal));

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

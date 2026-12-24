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

    internal static JObject ReadObject(RestCallResult<JToken> result, JsonSerializer serializer)
        => ReadToken(result, serializer) as JObject;

    // RawResponse can normalize dates and duplicate names before the supplied serializer runs.
    internal static JToken ReadToken(RestCallResult<JToken> result, JsonSerializer serializer)
    {
        if (string.IsNullOrEmpty(result.Raw)) return result.Data;
        using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
        try { return serializer.Deserialize<JToken>(reader); }
        catch (JsonException) { return null; }
    }

    // Only check Gate's envelope or data keys, never opaque signed form fields.
    internal static bool HasUnexpectedNames(JObject value) => value.Properties().Any(p =>
        p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal));

    // Check structured Gate fields, but not keys in caller-defined dictionaries.
    internal static bool HasUnexpectedNestedNames(JContainer root, params string[] dictionaryFields) =>
        root.DescendantsAndSelf().OfType<JObject>().Any(obj =>
            !(obj.Parent is JProperty parent && dictionaryFields.Contains(parent.Name)) && HasUnexpectedNames(obj));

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

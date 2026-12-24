namespace Gate.IO.Api.Spot;

// The shared type is strict when loaded as an instruction. Keep normal response field handling.
internal sealed class GateSpotOrderTpslResponseConverter : JsonConverter<GateSpotOrderTpsl>
{
    public override bool CanWrite => false;

    public override GateSpotOrderTpsl ReadJson(JsonReader reader, Type type, GateSpotOrderTpsl existing, bool hasExisting, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null) return null;
        var settings = new GateSpotOrderTpsl();
        serializer.Populate(reader, settings);
        return settings;
    }

    public override void WriteJson(JsonWriter writer, GateSpotOrderTpsl value, JsonSerializer serializer)
        => throw new NotSupportedException();
}

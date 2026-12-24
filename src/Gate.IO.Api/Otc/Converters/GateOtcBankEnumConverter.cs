namespace Gate.IO.Api.Otc;

internal sealed class GateOtcBankEnumConverter : JsonConverter
{
    public override bool CanConvert(Type type)
        => (Nullable.GetUnderlyingType(type) ?? type) is var t && (t == typeof(GateOtcBankUserType) || t == typeof(GateOtcBankSupplementType));

    public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null && Nullable.GetUnderlyingType(type) != null) return null;
        var text = reader.Value as string;
        if ((Nullable.GetUnderlyingType(type) ?? type) == typeof(GateOtcBankUserType))
        {
            if (text == "personal") return GateOtcBankUserType.Personal;
            if (text == "enterprise") return GateOtcBankUserType.Enterprise;
        }
        else
        {
            if (text == "material_supplement") return GateOtcBankSupplementType.Material;
            if (text == "compliance_supplement") return GateOtcBankSupplementType.Compliance;
        }
        throw new JsonSerializationException("Unknown OTC bank flow");
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        if (value == null) writer.WriteNull();
        else if (!Enum.IsDefined(value.GetType(), value)) throw new JsonSerializationException("Invalid OTC bank enum");
        else if (value is GateOtcBankUserType user) writer.WriteValue(MapConverter.GetString(user));
        else writer.WriteValue(MapConverter.GetString((GateOtcBankSupplementType)value));
    }
}

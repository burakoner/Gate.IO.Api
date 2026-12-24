namespace Gate.IO.Api.CrossEx;

/// <summary>A pending transfer can have no received amount yet; an empty string is not a zero receipt.</summary>
internal sealed class GateCrossExTransferReceiptConverter : GateFuturesOrderDecimalStringConverter
{
    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        => reader.TokenType == JsonToken.String && (string)reader.Value == ""
            ? null
            : base.ReadJson(reader, objectType, existingValue, serializer);
}

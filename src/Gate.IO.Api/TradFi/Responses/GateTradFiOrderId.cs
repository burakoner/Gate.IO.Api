namespace Gate.IO.Api.TradFi;

/// <summary>
/// TradFi order submission acknowledgement, not an executed order
/// </summary>
public record GateTradFiOrderId
{
    /// <summary>
    /// Queue task ID, not an order ID. Do not pass it to update or cancel order methods.
    /// The documented string is parsed as an exact Int64 for wrapper compatibility;
    /// nonnumeric or out-of-range values fail deserialization. PlaceOrderAsync requires a positive task ID.
    /// A standalone DTO may still default to zero. A task ID does not confirm execution.
    /// </summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long Id { get; set; }
}

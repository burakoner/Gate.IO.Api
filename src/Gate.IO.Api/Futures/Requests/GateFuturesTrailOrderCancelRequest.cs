namespace Gate.IO.Api.Futures;

/// <summary>
/// Cancel one trail order by numeric ID or exact client text, never both.
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateFuturesTrailOrderCancelRequest
{
    /// <summary>
    /// Gets or sets the Order ID.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OrderId { get; set; }

    /// <summary>
    /// Gets or sets the Client Order ID.
    /// </summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ClientOrderId { get; set; }
}

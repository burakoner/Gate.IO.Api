namespace Gate.IO.Api.Futures;

/// <summary>
/// Futures trail order update request
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateFuturesTrailOrderUpdateRequest
{
    /// <summary>
    /// Gets or sets the Order ID.
    /// </summary>
    [JsonProperty(Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long OrderId { get; set; }

    /// <summary>
    /// Signed quantity in contracts. Zero or null leaves the quantity unchanged.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Amount { get; set; }

    /// <summary>
    /// Zero activates immediately. Omit to leave the activation price unchanged.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ActivationPrice { get; set; }

    /// <summary>
    /// Gets or sets the Is Greater Than Or Equal.
    /// </summary>
    [JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IsGreaterThanOrEqual { get; set; }

    /// <summary>
    /// Null or zero leaves the existing trigger price source unchanged.
    /// </summary>
    [JsonConverter(typeof(GateFuturesTrailUpdatePriceTypeConverter))]
    public GateFuturesTrailPriceType? PriceType { get; set; }

    /// <summary>
    /// Gets or sets the Price Offset.
    /// </summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string PriceOffset { get; set; }
}

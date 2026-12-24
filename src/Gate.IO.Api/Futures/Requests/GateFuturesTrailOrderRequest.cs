namespace Gate.IO.Api.Futures;

/// <summary>
/// Futures trail order request
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateFuturesTrailOrderRequest
{
    /// <summary>
    /// Gets or sets the Contract.
    /// </summary>
    [JsonProperty("contract", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Contract { get; set; }

    /// <summary>
    /// Gets or sets the Amount.
    /// </summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets the Activation Price.
    /// </summary>
    [JsonProperty("activation_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ActivationPrice { get; set; }

    /// <summary>
    /// Gets or sets the Is Greater Than Or Equal.
    /// </summary>
    [JsonProperty("is_gte", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IsGreaterThanOrEqual { get; set; }

    /// <summary>
    /// Required activation price source. Specify Latest, Index or Mark explicitly.
    /// </summary>
    [JsonProperty("price_type", Required = Required.Always), JsonConverter(typeof(GateFuturesNumericTriggerEnumConverter))]
    public GateFuturesTrailPriceType? PriceType { get; set; }

    /// <summary>
    /// Gets or sets the Price Offset.
    /// </summary>
    [JsonProperty("price_offset", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string PriceOffset { get; set; }

    /// <summary>
    /// Gets or sets the Reduce Only.
    /// </summary>
    [JsonProperty("reduce_only", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? ReduceOnly { get; set; }

    /// <summary>
    /// Gets or sets the Position Related.
    /// </summary>
    [JsonProperty("position_related", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? PositionRelated { get; set; }

    /// <summary>
    /// Gets or sets the Client Order ID.
    /// </summary>
    [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ClientOrderId { get; set; }

    /// <summary>
    /// Gets or sets the Position Margin Mode.
    /// </summary>
    [JsonProperty("pos_margin_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateExactEnumConverter<GateFuturesPositionMarginMode>))]
    public GateFuturesPositionMarginMode? PositionMarginMode { get; set; }

    /// <summary>
    /// Gets or sets the Position Mode.
    /// </summary>
    [JsonProperty("position_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string PositionMode { get; set; }
}

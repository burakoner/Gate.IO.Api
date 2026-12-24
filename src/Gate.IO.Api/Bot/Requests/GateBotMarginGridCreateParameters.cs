namespace Gate.IO.Api.Bot;

/// <summary>
/// Margin grid creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotMarginGridCreateParameters
{
    /// <summary>
    /// Gets or sets the Money.
    /// </summary>
    [JsonProperty("money", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Money { get; set; }

    /// <summary>
    /// Gets or sets the Low Price.
    /// </summary>
    [JsonProperty("low_price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal LowPrice { get; set; }

    /// <summary>
    /// Gets or sets the High Price.
    /// </summary>
    [JsonProperty("high_price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal HighPrice { get; set; }

    /// <summary>
    /// Gets or sets the Grid Number.
    /// </summary>
    [JsonProperty("grid_num", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int GridNumber { get; set; }

    /// <summary>
    /// Gets or sets the Price Type.
    /// </summary>
    [JsonProperty("price_type", Required = Required.Always), JsonConverter(typeof(GateBotGridTypeConverter))]
    public GateBotGridPriceType PriceType { get; set; }

    /// <summary>
    /// Gets or sets the Leverage.
    /// </summary>
    [JsonProperty("leverage", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Leverage { get; set; }

    /// <summary>
    /// Gets or sets the Direction.
    /// </summary>
    [JsonProperty("direction", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotEnumConverter<GateBotFuturesDirection>))]
    public GateBotFuturesDirection? Direction { get; set; }

    /// <summary>
    /// Gets or sets the Trigger Price.
    /// </summary>
    [JsonProperty("trigger_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TriggerPrice { get; set; }

    /// <summary>
    /// Gets or sets the Stop Profit.
    /// </summary>
    [JsonProperty("stop_profit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopProfit { get; set; }

    /// <summary>
    /// Gets or sets the Stop Loss.
    /// </summary>
    [JsonProperty("stop_loss", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLoss { get; set; }

    /// <summary>
    /// Gets or sets the Profit Sharing Ratio.
    /// </summary>
    [JsonProperty("profit_sharing_ratio", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ProfitSharingRatio { get; set; }

    /// <summary>
    /// Gets or sets the Is Use Base.
    /// </summary>
    [JsonProperty("is_use_base", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IsUseBase { get; set; }
}

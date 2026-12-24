namespace Gate.IO.Api.Bot;

/// <summary>
/// Infinite grid creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotInfiniteGridCreateParameters
{
    /// <summary>
    /// Gets or sets the Money.
    /// </summary>
    [JsonProperty("money", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Money { get; set; }

    /// <summary>
    /// Gets or sets the Price Floor.
    /// </summary>
    [JsonProperty("price_floor", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PriceFloor { get; set; }

    /// <summary>
    /// Gets or sets the Profit Per Grid.
    /// </summary>
    [JsonProperty("profit_per_grid", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal ProfitPerGrid { get; set; }

    /// <summary>
    /// Gets or sets the Grid Number.
    /// </summary>
    [JsonProperty("grid_num", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotIntConverter))]
    public int? GridNumber { get; set; }

    /// <summary>
    /// Gets or sets the Price Type.
    /// </summary>
    [JsonProperty("price_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotGridTypeConverter))]
    public GateBotGridPriceType? PriceType { get; set; }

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

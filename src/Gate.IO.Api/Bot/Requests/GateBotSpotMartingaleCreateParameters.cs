namespace Gate.IO.Api.Bot;

/// <summary>
/// Spot martingale creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotSpotMartingaleCreateParameters
{
    /// <summary>
    /// Gets or sets the Invest Amount.
    /// </summary>
    [JsonProperty("invest_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal InvestAmount { get; set; }

    /// <summary>
    /// Gets or sets the Price Deviation.
    /// </summary>
    [JsonProperty("price_deviation", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PriceDeviation { get; set; }

    /// <summary>
    /// Maximum additional entries, excluding the first.
    /// </summary>
    [JsonProperty("max_orders", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int MaxOrders { get; set; }

    /// <summary>
    /// Gets or sets the Take Profit Ratio.
    /// </summary>
    [JsonProperty("take_profit_ratio", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TakeProfitRatio { get; set; }

    /// <summary>
    /// Per-round loss ratio, not a fixed stop price.
    /// </summary>
    [JsonProperty("stop_loss_per_cycle", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLossPerCycle { get; set; }

    /// <summary>
    /// Gets or sets the Trigger Price.
    /// </summary>
    [JsonProperty("trigger_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TriggerPrice { get; set; }

    /// <summary>
    /// Gets or sets the Profit Sharing Ratio.
    /// </summary>
    [JsonProperty("profit_sharing_ratio", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ProfitSharingRatio { get; set; }
}

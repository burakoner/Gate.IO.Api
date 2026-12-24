namespace Gate.IO.Api.Bot;

/// <summary>
/// Contract martingale creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotContractMartingaleCreateParameters
{
    /// <summary>
    /// Total strategy budget, not first-order margin.
    /// </summary>
    [JsonProperty("invest_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal InvestAmount { get; set; }

    /// <summary>
    /// Gets or sets the Price Deviation.
    /// </summary>
    [JsonProperty("price_deviation", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PriceDeviation { get; set; }

    /// <summary>
    /// Maximum additional entries excluding the initial order.
    /// </summary>
    [JsonProperty("max_orders", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int MaxOrders { get; set; }

    /// <summary>
    /// Gets or sets the Take Profit Ratio.
    /// </summary>
    [JsonProperty("take_profit_ratio", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TakeProfitRatio { get; set; }

    /// <summary>
    /// Gets or sets the Direction.
    /// </summary>
    [JsonProperty("direction", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotContractMartingaleDirection>))]
    public GateBotContractMartingaleDirection Direction { get; set; }

    /// <summary>
    /// Gets or sets the Leverage.
    /// </summary>
    [JsonProperty("leverage", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Leverage { get; set; }

    /// <summary>
    /// Positive fixed stop price. Must be paired with StopLossPriceType.
    /// </summary>
    [JsonProperty("stop_loss_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLossPrice { get; set; }

    /// <summary>Explicit price basis for a fixed stop. No basis is inferred.</summary>
    [JsonProperty("stop_loss_price_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotEnumConverter<GateBotStopLossPriceType>))]
    public GateBotStopLossPriceType? StopLossPriceType { get; set; }

    /// <summary>
    /// Gets or sets the Profit Sharing Ratio.
    /// </summary>
    [JsonProperty("profit_sharing_ratio", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ProfitSharingRatio { get; set; }
}

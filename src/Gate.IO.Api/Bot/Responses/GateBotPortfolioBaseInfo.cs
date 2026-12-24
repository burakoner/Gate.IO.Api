namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy base information
/// </summary>
public record GateBotPortfolioBaseInfo
{
    /// <summary>
    /// Gets or sets the Strategy Name.
    /// </summary>
    [JsonProperty("strategy_name", Required = Required.Always)]
    public string StrategyName { get; set; }

    /// <summary>
    /// Gets or sets the Created At.
    /// </summary>
    [JsonProperty("created_at", Required = Required.Always)]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the Running Duration.
    /// </summary>
    [JsonProperty("running_duration", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? RunningDuration { get; set; }

    /// <summary>
    /// Gets or sets the Invest Amount.
    /// </summary>
    [JsonProperty("invest_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestAmount { get; set; }

    /// <summary>
    /// Gets or sets the Total Profit.
    /// </summary>
    [JsonProperty("total_profit", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TotalProfit { get; set; }

    /// <summary>
    /// Gets or sets the Profit Rate.
    /// </summary>
    [JsonProperty("profit_rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ProfitRate { get; set; }
}

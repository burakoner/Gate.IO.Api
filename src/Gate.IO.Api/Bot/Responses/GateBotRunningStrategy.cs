namespace Gate.IO.Api.Bot;

/// <summary>
/// Running bot strategy
/// </summary>
public record GateBotRunningStrategy
{
    /// <summary>
    /// Gets or sets the Strategy ID.
    /// </summary>
    [JsonProperty("strategy_id", Required = Required.Always)]
    public string StrategyId { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Type.
    /// </summary>
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    public GateBotStrategyType? StrategyType { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Name.
    /// </summary>
    [JsonProperty("strategy_name", Required = Required.Always)]
    public string StrategyName { get; set; }

    /// <summary>
    /// Gets or sets the Market.
    /// </summary>
    [JsonProperty("market", Required = Required.Always)]
    public string Market { get; set; }

    /// <summary>
    /// Gets or sets the Status.
    /// </summary>
    [JsonProperty("status", Required = Required.Always)]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the PnL.
    /// </summary>
    [JsonProperty("pnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Pnl { get; set; }

    /// <summary>
    /// Gets or sets the PnL Rate.
    /// </summary>
    [JsonProperty("pnl_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PnlRate { get; set; }

    /// <summary>
    /// Gets or sets the Invest Amount.
    /// </summary>
    [JsonProperty("invest_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestAmount { get; set; }

    /// <summary>
    /// Gets or sets the Created At.
    /// </summary>
    [JsonProperty("created_at")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? CreatedAt { get; set; }

    /// <summary>Spot portfolio members.</summary>
    [JsonProperty("assets")]
    public List<string> Assets { get; set; }

    /// <summary>Contract portfolio members.</summary>
    [JsonProperty("markets")]
    public List<string> Markets { get; set; }
}

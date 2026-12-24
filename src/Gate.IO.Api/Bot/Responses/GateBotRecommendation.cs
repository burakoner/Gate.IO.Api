namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy recommendation
/// </summary>
public record GateBotRecommendation
{
    /// <summary>
    /// Gets or sets the Recommendation ID.
    /// </summary>
    [JsonProperty("recommendation_id", Required = Required.Always)]
    public string RecommendationId { get; set; }

    /// <summary>
    /// Gets or sets the Market.
    /// </summary>
    [JsonProperty("market", Required = Required.Always)]
    public string Market { get; set; }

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
    /// Gets or sets the Backtest APR.
    /// </summary>
    [JsonProperty("backtest_apr"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? BacktestApr { get; set; }

    /// <summary>
    /// Gets or sets the Max Drawdown.
    /// </summary>
    [JsonProperty("max_drawdown"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaxDrawdown { get; set; }

    /// <summary>
    /// Gets or sets the Summary.
    /// </summary>
    [JsonProperty("summary", Required = Required.Always)]
    public string Summary { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Parameters Preview.
    /// </summary>
    [JsonProperty("strategy_params_preview"), JsonConverter(typeof(GateBotPreviewConverter))]
    public JObject StrategyParametersPreview { get; set; }
}

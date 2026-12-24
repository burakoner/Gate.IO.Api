namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy metrics
/// </summary>
public record GateBotPortfolioMetrics
{
    /// <summary>
    /// Gets or sets the Grid Profit.
    /// </summary>
    [JsonProperty("grid_profit"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? GridProfit { get; set; }

    /// <summary>
    /// Gets or sets the Floating PnL.
    /// </summary>
    [JsonProperty("floating_pnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? FloatingPnl { get; set; }

    /// <summary>
    /// Gets or sets the Arbitrage Count.
    /// </summary>
    [JsonProperty("arbitrage_count"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? ArbitrageCount { get; set; }

    /// <summary>
    /// Gets or sets the Price Range.
    /// </summary>
    [JsonProperty("price_range")]
    public string PriceRange { get; set; }

    /// <summary>
    /// Gets or sets the Grid Count.
    /// </summary>
    [JsonProperty("grid_count"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? GridCount { get; set; }

    /// <summary>
    /// Gets or sets the Estimated Liquidation Price.
    /// </summary>
    [JsonProperty("estimated_liquidation_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? EstimatedLiquidationPrice { get; set; }

    /// <summary>
    /// Gets or sets the Price Floor.
    /// </summary>
    [JsonProperty("price_floor"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PriceFloor { get; set; }

    /// <summary>
    /// Gets or sets the Grid Profit Rate.
    /// </summary>
    [JsonProperty("grid_profit_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? GridProfitRate { get; set; }

    /// <summary>
    /// Gets or sets the Realized PnL.
    /// </summary>
    [JsonProperty("realized_pnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? RealizedPnl { get; set; }

    /// <summary>
    /// Gets or sets the Finished Rounds.
    /// </summary>
    [JsonProperty("finished_rounds"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? FinishedRounds { get; set; }

    /// <summary>
    /// Gets or sets the Average Cost.
    /// </summary>
    [JsonProperty("avg_cost"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? AverageCost { get; set; }

    /// <summary>
    /// Gets or sets the Take Profit Price.
    /// </summary>
    [JsonProperty("take_profit_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TakeProfitPrice { get; set; }

    /// <summary>
    /// Gets or sets the Maintenance Margin Ratio.
    /// </summary>
    [JsonProperty("maintenance_margin_ratio"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaintenanceMarginRatio { get; set; }
}

namespace Gate.IO.Api.Stock;

/// <summary>
/// Stock account assets
/// </summary>
public record GateStockAssets
{
    /// <summary>Gets or sets total equity.</summary>
    [JsonProperty("equity")]
    public decimal Equity { get; set; }
    /// <summary>Gets or sets the account balance.</summary>
    [JsonProperty("balance")]
    public decimal Balance { get; set; }
    /// <summary>Gets or sets the available balance.</summary>
    [JsonProperty("available")]
    public decimal Available { get; set; }
    /// <summary>Non-negative outstanding loan.</summary>
    [JsonProperty("loan_amount")]
    public decimal? LoanAmount { get; set; }
    /// <summary>Buying power.</summary>
    [JsonProperty("buy_power")]
    public decimal? BuyingPower { get; set; }
    /// <summary>Leverage.</summary>
    [JsonProperty("leverage")]
    public decimal? Leverage { get; set; }
    /// <summary>Excess liquidity.</summary>
    [JsonProperty("leave_liquidity")]
    public decimal? ExcessLiquidity { get; set; }
    /// <summary>Excess liquidity ratio.</summary>
    [JsonProperty("leave_liquidity_rate")]
    public decimal? ExcessLiquidityRate { get; set; }
    /// <summary>Available excess equity.</summary>
    [JsonProperty("aee")]
    public decimal? AvailableExcessEquity { get; set; }
    /// <summary>Options margin.</summary>
    [JsonProperty("options_margin")]
    public decimal? OptionsMargin { get; set; }
    /// <summary>Whether financing is enabled.</summary>
    [JsonProperty("margin_enabled")]
    public bool? MarginEnabled { get; set; }
    /// <summary>Annual financing rate. Empty means unavailable.</summary>
    [JsonProperty("long_borrowing_rate")]
    public decimal? LongBorrowingRate { get; set; }
    /// <summary>Gets or sets the position market value.</summary>
    [JsonProperty("position_market_value")]
    public decimal PositionMarketValue { get; set; }
    /// <summary>Gets or sets position profit and loss.</summary>
    [JsonProperty("position_pnl")]
    public decimal PositionPnl { get; set; }
    /// <summary>Gets or sets today's profit and loss.</summary>
    [JsonProperty("today_pnl")]
    public decimal TodayPnl { get; set; }
    /// <summary>Gets or sets the option position market value, when returned by the server.</summary>
    [JsonProperty("option_position_market_value")]
    public decimal? OptionPositionMarketValue { get; set; }
    /// <summary>Gets or sets option position profit and loss, when returned by the server.</summary>
    [JsonProperty("option_position_pnl")]
    public decimal? OptionPositionPnl { get; set; }
    /// <summary>Gets or sets today's option profit and loss, when returned by the server.</summary>
    [JsonProperty("option_today_pnl")]
    public decimal? OptionTodayPnl { get; set; }
    /// <summary>Gets or sets whether the stock user exists.</summary>
    [JsonProperty("user_exists")]
    public bool UserExists { get; set; }
}

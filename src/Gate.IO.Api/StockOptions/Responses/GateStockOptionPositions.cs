namespace Gate.IO.Api.StockOptions;

/// <summary>Aggregate PnL includes contracts fully closed today.</summary>
public record GateStockOptionPositions
{
    /// <summary>Aggregate daily PnL, including fully closed positions.</summary>
    [JsonProperty("today_pnl", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodayPnl { get; set; }

    /// <summary>Items in this response.</summary>
    [JsonProperty("list", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionPosition> List { get; set; }
}

/// <summary>Current option position valued using the requested price type.</summary>
public record GateStockOptionPosition
{
    /// <summary>Full option contract symbol.</summary>
    [JsonProperty("symbol", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Option contract name for display.</summary>
    [JsonProperty("symbol_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SymbolDisplay { get; set; }

    /// <summary>Option underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>Long or short.</summary>
    [JsonProperty("side", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Side { get; set; }

    /// <summary>UTC position open time. Zero seconds from epoch indicates unavailable.</summary>
    [JsonProperty("open_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime? OpenTime { get; set; }

    /// <summary>Position quantity.</summary>
    [JsonProperty("quantity", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>Available quantity; currently equal to quantity.</summary>
    [JsonProperty("available", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Available { get; set; }

    /// <summary>Frozen quantity; may be empty when not calculated separately.</summary>
    [JsonProperty("frozen", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Frozen { get; set; }

    /// <summary>Average entry price.</summary>
    [JsonProperty("avg_entry_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? AverageEntryPrice { get; set; }

    /// <summary>Last traded price; 0 when no valid value is available.</summary>
    [JsonProperty("last_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? LastPrice { get; set; }

    /// <summary>Mark price; 0 when no valid value is available.</summary>
    [JsonProperty("mark_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MarkPrice { get; set; }

    /// <summary>Previous closing price.</summary>
    [JsonProperty("previous_close", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? PreviousClose { get; set; }

    /// <summary>Valuation price × signed position quantity × multiplier.</summary>
    [JsonProperty("market_value", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MarketValue { get; set; }

    /// <summary>(Valuation price - average entry price) × signed position quantity × multiplier.</summary>
    [JsonProperty("unrealized_pnl", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? UnrealizedPnl { get; set; }

    /// <summary>Daily PnL for this contract.</summary>
    [JsonProperty("today_pnl", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodayPnl { get; set; }

    /// <summary>Quantity bought today (user's daily trading totals).</summary>
    [JsonProperty("today_buy_qty", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodayBuyQuantity { get; set; }

    /// <summary>Quantity sold today (user's daily trading totals).</summary>
    [JsonProperty("today_sell_qty", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodaySellQuantity { get; set; }

    /// <summary>Amount bought today (user's daily trading totals).</summary>
    [JsonProperty("today_buy_value", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodayBuyValue { get; set; }

    /// <summary>Amount sold today (user's daily trading totals).</summary>
    [JsonProperty("today_sell_value", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodaySellValue { get; set; }

    /// <summary>Open or closed.</summary>
    [JsonProperty("trade_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TradingStatus { get; set; }

    /// <summary>Trading disabled or buy and sell.</summary>
    [JsonProperty("trade_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionTradeMode>))]
    public GateStockOptionTradeMode? TradeMode { get; set; }

    /// <summary>Contract multiplier.</summary>
    [JsonProperty("multiplier", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Multiplier { get; set; }

    /// <summary>Number of decimal places for prices.</summary>
    [JsonProperty("price_precision", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public int? PricePrecision { get; set; }

    /// <summary>Minimum order quantity.</summary>
    [JsonProperty("min_order_volume", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MinimumOrderVolume { get; set; }

    /// <summary>Maximum order quantity.</summary>
    [JsonProperty("max_order_volume", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MaximumOrderVolume { get; set; }

    /// <summary>Order quantity increment.</summary>
    [JsonProperty("step_order_volume", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? OrderVolumeStep { get; set; }
}

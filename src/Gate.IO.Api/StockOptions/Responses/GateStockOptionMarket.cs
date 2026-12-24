namespace Gate.IO.Api.StockOptions;

/// <summary>Option fee schedule. Empty max_sec means there is no SEC cap.</summary>
public record GateStockOptionFeeRates
{
    /// <summary>SEC fee rate.</summary>
    [JsonProperty("sec", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Sec { get; set; }

    /// <summary>Minimum SEC fee.</summary>
    [JsonProperty("min_sec", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MinimumSec { get; set; }

    /// <summary>Maximum SEC fee; empty means no limit.</summary>
    [JsonProperty("max_sec", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MaximumSec { get; set; }

    /// <summary>TAF fee rate.</summary>
    [JsonProperty("taf", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Taf { get; set; }

    /// <summary>Minimum TAF fee.</summary>
    [JsonProperty("min_taf", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MinimumTaf { get; set; }

    /// <summary>Maximum TAF fee.</summary>
    [JsonProperty("max_taf", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MaximumTaf { get; set; }

    /// <summary>OCC fee.</summary>
    [JsonProperty("occ", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Occ { get; set; }

    /// <summary>ORF fee.</summary>
    [JsonProperty("orf", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Orf { get; set; }

    /// <summary>CAT fee.</summary>
    [JsonProperty("cat", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Cat { get; set; }
}

/// <summary>Underlying and its trading limits.</summary>
public record GateStockOptionUnderlying
{
    /// <summary>Option underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>Underlying description.</summary>
    [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Description { get; set; }

    /// <summary>Localized descriptions.</summary>
    [JsonProperty("descs", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionDescription> Descriptions { get; set; }

    /// <summary>Underlying icon URL.</summary>
    [JsonProperty("icon_link", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string IconLink { get; set; }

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

/// <summary>Localized underlying name.</summary>
public record GateStockOptionDescription
{
    /// <summary>Language code.</summary>
    [JsonProperty("lang", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Language { get; set; }

    /// <summary>Description in this language.</summary>
    [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Value { get; set; }
}

/// <summary>Stock option contract terms.</summary>
public record GateStockOptionContract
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

    /// <summary>Trading market.</summary>
    [JsonProperty("exchange", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Exchange { get; set; }

    /// <summary>Option expiration date in YYYY-MM-DD format.</summary>
    [JsonProperty("expiration_date", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ExpirationDate { get; set; }

    /// <summary>Option settlement date in YYYY-MM-DD format.</summary>
    [JsonProperty("settlement_date", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SettlementDate { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("strike_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? StrikePrice { get; set; }

    /// <summary>Call or put.</summary>
    [JsonProperty("option_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionType>))]
    public GateStockOptionType? OptionType { get; set; }

    /// <summary>Contract multiplier.</summary>
    [JsonProperty("multiplier", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Multiplier { get; set; }

    /// <summary>Open interest.</summary>
    [JsonProperty("open_interest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? OpenInterest { get; set; }

    /// <summary>Quote currency.</summary>
    [JsonProperty("quote_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string QuoteCurrency { get; set; }

    /// <summary>Settlement type.</summary>
    [JsonProperty("settlement_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SettlementType { get; set; }

    /// <summary>Open or closed.</summary>
    [JsonProperty("trade_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TradingStatus { get; set; }

    /// <summary>Trading disabled or buy and sell.</summary>
    [JsonProperty("trade_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionTradeMode>))]
    public GateStockOptionTradeMode? TradeMode { get; set; }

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

/// <summary>Available expiration dates for an underlying.</summary>
public record GateStockOptionExpirations
{
    /// <summary>Option underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>Items in this response.</summary>
    [JsonProperty("list", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionExpiration> List { get; set; }
}

/// <summary>Exchange calendar date and corresponding UTC timestamp.</summary>
public record GateStockOptionExpiration
{
    /// <summary>Option expiration date in YYYY-MM-DD format.</summary>
    [JsonProperty("expiration_date", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ExpirationDate { get; set; }

    /// <summary>UTC expiration timestamp.</summary>
    [JsonProperty("expiration_date_ts", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime? ExpirationTime { get; set; }
}

/// <summary>Quotes for a single expiry.</summary>
public record GateStockOptionChain
{
    /// <summary>Option underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>Option expiration date in YYYY-MM-DD format.</summary>
    [JsonProperty("expiration_date", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ExpirationDate { get; set; }

    /// <summary>UTC expiration timestamp.</summary>
    [JsonProperty("expiration_date_ts", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime? ExpirationTime { get; set; }

    /// <summary>Underlying index price; empty when no valid value is available.</summary>
    [JsonProperty("index_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? IndexPrice { get; set; }

    /// <summary>Items in this response.</summary>
    [JsonProperty("list", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionQuote> List { get; set; }
}

/// <summary>Per-contract quotes, Greeks and trading permissions.</summary>
public record GateStockOptionQuote
{
    /// <summary>Full option contract symbol.</summary>
    [JsonProperty("symbol", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Option contract name for display.</summary>
    [JsonProperty("symbol_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SymbolDisplay { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("strike_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? StrikePrice { get; set; }

    /// <summary>Call or put.</summary>
    [JsonProperty("option_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionType>))]
    public GateStockOptionType? OptionType { get; set; }

    /// <summary>Best bid price.</summary>
    [JsonProperty("bid", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Bid { get; set; }

    /// <summary>Best ask price.</summary>
    [JsonProperty("ask", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Ask { get; set; }

    /// <summary>Mark price.</summary>
    [JsonProperty("mark_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MarkPrice { get; set; }

    /// <summary>Mark implied volatility.</summary>
    [JsonProperty("mark_iv", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? MarkImpliedVolatility { get; set; }

    /// <summary>Last traded price.</summary>
    [JsonProperty("last", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Last { get; set; }

    /// <summary>Display price.</summary>
    [JsonProperty("display_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? DisplayPrice { get; set; }

    /// <summary>Breakeven price.</summary>
    [JsonProperty("breakeven_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? BreakevenPrice { get; set; }

    /// <summary>Percentage distance to the breakeven price.</summary>
    [JsonProperty("to_breakeven_pct", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? ToBreakevenPercent { get; set; }

    /// <summary>Price change percentage today.</summary>
    [JsonProperty("today_change_pct", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? TodayChangePercent { get; set; }

    /// <summary>Open interest.</summary>
    [JsonProperty("open_interest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? OpenInterest { get; set; }

    /// <summary>Position quantity.</summary>
    [JsonProperty("position", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Position { get; set; }

    /// <summary>Option delta.</summary>
    [JsonProperty("delta", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Delta { get; set; }

    /// <summary>Option gamma.</summary>
    [JsonProperty("gamma", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Gamma { get; set; }

    /// <summary>Option theta.</summary>
    [JsonProperty("theta", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Theta { get; set; }

    /// <summary>Option vega.</summary>
    [JsonProperty("vega", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Vega { get; set; }

    /// <summary>Option rho.</summary>
    [JsonProperty("rho", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Rho { get; set; }

    /// <summary>Open or closed.</summary>
    [JsonProperty("trade_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TradingStatus { get; set; }

    /// <summary>Trading disabled or buy and sell.</summary>
    [JsonProperty("trade_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionTradeMode>))]
    public GateStockOptionTradeMode? TradeMode { get; set; }
}

/// <summary>At most one quote per side. No quantities are supplied.</summary>
public record GateStockOptionOrderBook
{
    /// <summary>Full option contract symbol.</summary>
    [JsonProperty("symbol", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Option contract name for display.</summary>
    [JsonProperty("symbol_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SymbolDisplay { get; set; }

    /// <summary>Bid prices; at most one level, or an empty array when no quote.</summary>
    [JsonProperty("bids", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionPriceLevel> Bids { get; set; }

    /// <summary>Ask prices; at most one level, or an empty array when no quote.</summary>
    [JsonProperty("asks", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateStockOptionPriceLevel> Asks { get; set; }
}

/// <summary>One bid or ask.</summary>
public record GateStockOptionPriceLevel
{
    /// <summary>Price in quote currency.</summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Price { get; set; }
}

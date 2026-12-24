namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx order
/// </summary>
public record GateCrossExOrder
{
    /// <summary>
    /// User ID.
    /// </summary>
    [JsonProperty("user_id")]
    public string UserId { get; set; }

    /// <summary>
    /// Order ID.
    /// </summary>
    [JsonProperty("order_id")]
    public string OrderId { get; set; }

    /// <summary>
    /// Client-defined order ID.
    /// </summary>
    [JsonProperty("text")]
    public string Text { get; set; }

    [JsonProperty("client_order_id")]
    private string ClientOrderId { set => Text = value; }

    /// <summary>
    /// Order state. NEW is validated and queued for the venue; OPEN, PARTIALLY_FILLED, and FILLED report venue progress;
    /// FAIL is a CrossEx validation failure; REJECT is a rejection by the venue.
    /// </summary>
    [JsonProperty("state")]
    public string State { get; set; }

    /// <summary>
    /// Unique trading pair identifier in Exchange_Business_Base_Counter form. Kraken and Hyperliquid support futures only in CrossEx; Bybit and Deribit do not currently support margin pairs.
    /// </summary>
    [JsonProperty("symbol")]
    public string Symbol { get; set; }

    /// <summary>
    /// Order side: BUY or SELL.
    /// </summary>
    [JsonProperty("side")]
    public string Side { get; set; }

    /// <summary>
    /// Order type: LIMIT or MARKET.
    /// </summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>
    /// Order attribute: COMMON, LIQ, REDUCE, ADL, or SETTLEMENT.
    /// </summary>
    [JsonProperty("attribute")]
    public string Attribute { get; set; }

    /// <summary>
    /// Venue: BINANCE, OKX, GATE, BYBIT, KRAKEN, HYPERLIQUID, or DERIBIT.
    /// </summary>
    [JsonProperty("exchange_type")]
    public string ExchangeType { get; set; }

    /// <summary>
    /// Business type: SPOT, FUTURE, or MARGIN.
    /// </summary>
    [JsonProperty("business_type")]
    public string BusinessType { get; set; }

    /// <summary>
    /// Order quantity in the base currency.
    /// </summary>
    [JsonProperty("qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Order quantity in the quote currency.
    /// </summary>
    [JsonProperty("quote_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? QuoteQuantity { get; set; }

    /// <summary>
    /// Order price.
    /// </summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>
    /// Time-in-force policy: GTC, IOC, FOK, POC, or RPI.
    /// </summary>
    [JsonProperty("time_in_force")]
    public string TimeInForce { get; set; }

    [JsonProperty("tif")]
    private string TimeInForceAlias { set => TimeInForce = value; }

    /// <summary>
    /// Filled base amount.
    /// </summary>
    [JsonProperty("executed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedQuantity { get; set; }

    /// <summary>
    /// Filled quote amount.
    /// </summary>
    [JsonProperty("executed_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedAmount { get; set; }

    /// <summary>
    /// Average filled price.
    /// </summary>
    [JsonProperty("executed_avg_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedAveragePrice { get; set; }

    /// <summary>
    /// Fee currency.
    /// </summary>
    [JsonProperty("fee_coin")]
    public string FeeCoin { get; set; }

    [JsonProperty("fee_currency")]
    private string FeeCurrency { set => FeeCoin = value; }

    /// <summary>
    /// Fee amount.
    /// </summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }

    /// <summary>
    /// Whether this is a reduce-only order.
    /// </summary>
    [JsonProperty("reduce_only"), JsonConverter(typeof(GateCrossExBooleanStringConverter))]
    public bool? ReduceOnly { get; set; }

    /// <summary>
    /// Order leverage multiplier.
    /// </summary>
    [JsonProperty("leverage"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Leverage { get; set; }

    /// <summary>
    /// Failure reason for FAIL or REJECT. CrossEx validation failures can contain a serialized JSON object with
    /// a machine-readable label and message; venue rejections can contain the venue's original error text.
    /// </summary>
    [JsonProperty("reason")]
    public string Reason { get; set; }

    /// <summary>
    /// Base quantity of the latest fill.
    /// </summary>
    [JsonProperty("last_executed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedQuantity { get; set; }

    /// <summary>
    /// Price of the latest fill.
    /// </summary>
    [JsonProperty("last_executed_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedPrice { get; set; }

    /// <summary>
    /// Quote amount of the latest fill.
    /// </summary>
    [JsonProperty("last_executed_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedAmount { get; set; }

    /// <summary>
    /// Position side: NONE, LONG, or SHORT.
    /// </summary>
    [JsonProperty("position_side")]
    public string PositionSide { get; set; }

    /// <summary>
    /// Created time.
    /// </summary>
    [JsonProperty("create_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? CreateTime { get; set; }

    /// <summary>
    /// Updated time.
    /// </summary>
    [JsonProperty("update_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? UpdateTime { get; set; }
}

namespace Gate.IO.Api.Stock;

/// <summary>One execution. Prices, trade value and fee use the instrument currency</summary>
public record GateStockOrderDeal
{
    /// <summary>Record ID.</summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? Id { get; set; }

    /// <summary>Trade ID.</summary>
    [JsonProperty("deal_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? DealId { get; set; }

    /// <summary>Order ID.</summary>
    [JsonProperty("order_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OrderId { get; set; }

    /// <summary>User-defined ID.</summary>
    [JsonProperty("client_order_id")]
    public string ClientOrderId { get; set; }

    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Symbol.</summary>
    [JsonProperty("symbol")]
    public string Symbol { get; set; }

    /// <summary>Exchange.</summary>
    [JsonProperty("exchange"), JsonConverter(typeof(MapConverter))]
    public GateStockExchange? Exchange { get; set; }

    /// <summary>Side.</summary>
    [JsonProperty("side"), JsonConverter(typeof(MapConverter))]
    public GateStockOrderSide? Side { get; set; }

    /// <summary>Liquidity role, maker or taker.</summary>
    [JsonProperty("role")]
    public string Role { get; set; }

    /// <summary>Price.</summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>Quantity.</summary>
    [JsonProperty("quantity"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>Position after execution.</summary>
    [JsonProperty("position_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PositionQuantity { get; set; }

    /// <summary>Average entry price.</summary>
    [JsonProperty("avg_entry_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? AverageEntryPrice { get; set; }

    /// <summary>Value.</summary>
    [JsonProperty("value"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Value { get; set; }

    /// <summary>Quote currency to USD rate.</summary>
    [JsonProperty("fx_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? FxRate { get; set; }

    /// <summary>Fee.</summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }
}

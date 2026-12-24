namespace Gate.IO.Api.CrossEx;

/// <summary>Prediction order snapshot. Use State to check the final outcome.</summary>
public record GateCrossExPredictionOrder
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Order ID.</summary>
    [JsonProperty("order_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OrderId { get; set; }

    /// <summary>Client reference.</summary>
    [JsonProperty("text"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Text { get; set; }

    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>YES or NO.</summary>
    [JsonProperty("outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Outcome { get; set; }

    /// <summary>Side.</summary>
    [JsonProperty("side"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Side { get; set; }

    /// <summary>Type.</summary>
    [JsonProperty("type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Type { get; set; }

    /// <summary>COMMON or PREDICTION_SETTLEMENT.</summary>
    [JsonProperty("attribute"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Attribute { get; set; }

    /// <summary>Share quantity.</summary>
    [JsonProperty("qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>USDC amount for a market buy.</summary>
    [JsonProperty("quote_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? QuoteQuantity { get; set; }

    /// <summary>Price.</summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>Executed quantity.</summary>
    [JsonProperty("executed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedQuantity { get; set; }

    /// <summary>Executed average price.</summary>
    [JsonProperty("executed_avg_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedAveragePrice { get; set; }

    /// <summary>Executed amount.</summary>
    [JsonProperty("executed_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExecutedAmount { get; set; }

    /// <summary>Time in force.</summary>
    [JsonProperty("time_in_force"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string TimeInForce { get; set; }

    /// <summary>State.</summary>
    [JsonProperty("state"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string State { get; set; }

    /// <summary>Reason.</summary>
    [JsonProperty("reason"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Reason { get; set; }

    /// <summary>Last executed quantity.</summary>
    [JsonProperty("last_executed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedQuantity { get; set; }

    /// <summary>Last executed price.</summary>
    [JsonProperty("last_executed_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedPrice { get; set; }

    /// <summary>Last executed amount.</summary>
    [JsonProperty("last_executed_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastExecutedAmount { get; set; }

    /// <summary>Fee.</summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }

    /// <summary>Fee coin.</summary>
    [JsonProperty("fee_coin"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string FeeCoin { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }

    /// <summary>Update time in Unix milliseconds.</summary>
    [JsonProperty("update_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UpdateTime { get; set; }
}

namespace Gate.IO.Api.CrossEx;

/// <summary>One prediction market fill.</summary>
public record GateCrossExPredictionTrade
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Transaction ID.</summary>
    [JsonProperty("transaction_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? TransactionId { get; set; }

    /// <summary>Order ID.</summary>
    [JsonProperty("order_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OrderId { get; set; }

    /// <summary>Client reference.</summary>
    [JsonProperty("text"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Text { get; set; }

    /// <summary>Exchange type.</summary>
    [JsonProperty("exchange_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string ExchangeType { get; set; }

    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>YES or NO.</summary>
    [JsonProperty("outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Outcome { get; set; }

    /// <summary>Side.</summary>
    [JsonProperty("side"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Side { get; set; }

    /// <summary>Share quantity.</summary>
    [JsonProperty("qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>Price.</summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>Fee coin.</summary>
    [JsonProperty("fee_coin"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string FeeCoin { get; set; }

    /// <summary>Fee.</summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }

    /// <summary>Fee rate.</summary>
    [JsonProperty("fee_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? FeeRate { get; set; }

    /// <summary>Match role.</summary>
    [JsonProperty("match_role"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string MatchRole { get; set; }

    /// <summary>Realized PnL.</summary>
    [JsonProperty("rpnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? RealizedPnl { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }
}

namespace Gate.IO.Api.CrossEx;

/// <summary>Partial or full prediction position closure.</summary>
public record GateCrossExPredictionHistoricalPosition
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Position ID.</summary>
    [JsonProperty("position_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? PositionId { get; set; }

    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>YES or NO.</summary>
    [JsonProperty("outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Outcome { get; set; }

    /// <summary>Partial or complete closure.</summary>
    [JsonProperty("closed_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string ClosedType { get; set; }

    /// <summary>Closed PnL.</summary>
    [JsonProperty("closed_pnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedPnl { get; set; }

    /// <summary>Closed PnL rate.</summary>
    [JsonProperty("closed_pnl_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedPnlRate { get; set; }

    /// <summary>Open average price.</summary>
    [JsonProperty("open_avg_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? OpenAveragePrice { get; set; }

    /// <summary>Closed average price.</summary>
    [JsonProperty("closed_avg_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedAveragePrice { get; set; }

    /// <summary>Maximum position quantity.</summary>
    [JsonProperty("max_position_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaximumPositionQuantity { get; set; }

    /// <summary>Closed quantity.</summary>
    [JsonProperty("closed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedQuantity { get; set; }

    /// <summary>Fee.</summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }

    /// <summary>Update time in Unix milliseconds.</summary>
    [JsonProperty("update_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UpdateTime { get; set; }

    /// <summary>Closed value.</summary>
    [JsonProperty("closed_value"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedValue { get; set; }
}

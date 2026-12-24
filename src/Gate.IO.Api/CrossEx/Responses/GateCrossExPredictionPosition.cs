namespace Gate.IO.Api.CrossEx;

/// <summary>Open prediction market position.</summary>
public record GateCrossExPredictionPosition
{
    /// <summary>Position ID.</summary>
    [JsonProperty("position_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? PositionId { get; set; }

    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>YES or NO.</summary>
    [JsonProperty("outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Outcome { get; set; }

    /// <summary>Opaque outcome token identifier.</summary>
    [JsonProperty("asset_id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string AssetId { get; set; }

    /// <summary>Position quantity.</summary>
    [JsonProperty("position_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PositionQuantity { get; set; }

    /// <summary>Position value.</summary>
    [JsonProperty("position_value"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PositionValue { get; set; }

    /// <summary>Unrealized PnL.</summary>
    [JsonProperty("upnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UnrealizedPnl { get; set; }

    /// <summary>Unrealized PnL rate.</summary>
    [JsonProperty("upnl_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UnrealizedPnlRate { get; set; }

    /// <summary>Entry price.</summary>
    [JsonProperty("entry_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? EntryPrice { get; set; }

    /// <summary>Last price.</summary>
    [JsonProperty("last_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LastPrice { get; set; }

    /// <summary>Fee.</summary>
    [JsonProperty("fee"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Fee { get; set; }

    /// <summary>Closed PnL.</summary>
    [JsonProperty("closed_pnl"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedPnl { get; set; }

    /// <summary>Closed PnL rate.</summary>
    [JsonProperty("closed_pnl_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedPnlRate { get; set; }

    /// <summary>Closed average price.</summary>
    [JsonProperty("closed_avg_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedAveragePrice { get; set; }

    /// <summary>Maximum position quantity.</summary>
    [JsonProperty("max_position_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaximumPositionQuantity { get; set; }

    /// <summary>Closed quantity.</summary>
    [JsonProperty("closed_qty"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedQuantity { get; set; }

    /// <summary>Closed value.</summary>
    [JsonProperty("closed_value"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ClosedValue { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }

    /// <summary>Update time in Unix milliseconds.</summary>
    [JsonProperty("update_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UpdateTime { get; set; }
}

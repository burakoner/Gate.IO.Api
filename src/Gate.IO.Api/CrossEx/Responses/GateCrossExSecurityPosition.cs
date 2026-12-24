namespace Gate.IO.Api.CrossEx;

/// <summary>Stock or ETF position. Prices, value and PnL are in the listing currency (USD/HKD/KRW/JPY).</summary>
public record GateCrossExSecurityPosition
{
    /// <summary>Account ID.</summary>
    [JsonProperty("user_id", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long UserId { get; set; }

    /// <summary>Complete listing symbol.</summary>
    [JsonProperty("symbol", Required = Required.Always), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Last price.</summary>
    [JsonProperty("price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Price { get; set; }

    /// <summary>Cost price.</summary>
    [JsonProperty("entry_price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal EntryPrice { get; set; }

    /// <summary>Diluted cost price.</summary>
    [JsonProperty("diluted_cost_price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal DilutedCostPrice { get; set; }

    /// <summary>Unrealized PnL.</summary>
    [JsonProperty("upnl", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal UnrealizedPnl { get; set; }

    /// <summary>Shares held.</summary>
    [JsonProperty("position_qty", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PositionQuantity { get; set; }

    /// <summary>Position value.</summary>
    [JsonProperty("position_value", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PositionValue { get; set; }
}

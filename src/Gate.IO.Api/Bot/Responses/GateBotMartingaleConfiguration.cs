namespace Gate.IO.Api.Bot;

/// <summary>Persisted spot or contract martingale settings only. Missing values are unknown.</summary>
public record GateBotMartingaleConfiguration
{
    /// <summary>Total budget.</summary>
    [JsonProperty("invest_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestAmount { get; set; }

    /// <summary>Investment Currency.</summary>
    [JsonProperty("investment_currency")]
    public string InvestmentCurrency { get; set; }

    /// <summary>Price Deviation.</summary>
    [JsonProperty("price_deviation"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PriceDeviation { get; set; }

    /// <summary>Take Profit Ratio.</summary>
    [JsonProperty("take_profit_ratio"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TakeProfitRatio { get; set; }

    /// <summary>Spot. Nonpositive legacy values are not effective protection.</summary>
    [JsonProperty("stop_loss_per_cycle"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLossPerCycle { get; set; }

    /// <summary>Spot trigger.</summary>
    [JsonProperty("trigger_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TriggerPrice { get; set; }

    /// <summary>Direction.</summary>
    [JsonProperty("direction")]
    public string Direction { get; set; }

    /// <summary>Exact contract quantity text. Empty means unverified.</summary>
    [JsonProperty("first_order_size"), JsonConverter(typeof(GateBotStringConverter))]
    public string FirstOrderSize { get; set; }

    /// <summary>Additional entries after the first.</summary>
    [JsonProperty("max_orders"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? MaxOrders { get; set; }

    /// <summary>Leverage.</summary>
    [JsonProperty("leverage"), JsonConverter(typeof(GateBotIntConverter))]
    public int? Leverage { get; set; }

    /// <summary>Stop Loss Price Rule.</summary>
    [JsonProperty("stop_loss_price_rule")]
    public GateBotMartingalePriceRule StopLossPriceRule { get; set; }
}

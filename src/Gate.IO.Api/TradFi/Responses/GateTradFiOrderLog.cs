namespace Gate.IO.Api.TradFi;

/// <summary>Order details returned by a TradFi log lookup.</summary>
public record GateTradFiOrderLog
{
    /// <summary>Order ID.</summary>
    [JsonProperty("order_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OrderId { get; set; }

    /// <summary>Log ID.</summary>
    [JsonProperty("log_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? LogId { get; set; }

    /// <summary>Trading pair.</summary>
    [JsonProperty("symbol")]
    public string Symbol { get; set; }

    /// <summary>Market or trigger.</summary>
    [JsonProperty("price_type")]
    public string PriceType { get; set; }

    /// <summary>1 placed, 2 canceled, 3 partially filled, 4 filled, 5 rejected.</summary>
    [JsonProperty("state")]
    public int? State { get; set; }

    /// <summary>1 sell, 2 buy.</summary>
    [JsonProperty("side")]
    public int? Side { get; set; }

    /// <summary>Order quantity.</summary>
    [JsonProperty("volume"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Volume { get; set; }

    /// <summary>Average fill price.</summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }
}

namespace Gate.IO.Api.Futures;

/// <summary>
/// Gate.IO Futures Trade
/// </summary>
public record GateFuturesTrade
{
    /// <summary>
    /// Trade ID
    /// </summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long Id { get; set; }

    /// <summary>
    /// Trading time
    /// </summary>
    [JsonProperty("create_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime CreateTime { get; set; }

    /// <summary>Exact Unix microseconds when returned. Never derived from lower precision timestamps.</summary>
    [JsonProperty("create_time_us"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTimeMicroseconds { get; set; }

    /// <summary>
    /// Trading time, with milliseconds set to 3 decimal places.
    /// </summary>
    [JsonProperty("create_time_ms")]
    public double CreateTimeMilliseconds { get; set; }

    /// <summary>
    /// Futures contract
    /// </summary>
    [JsonProperty("contract")]
    public string Contract { get; set; }

    /// <summary>
    /// Trading size
    /// </summary>
    [JsonProperty("size"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Size { get; set; }

    /// <summary>
    /// Trading price (quote currency)
    /// </summary>
    [JsonProperty("price")]
    public decimal Price { get; set; }

    /// <summary>
    /// Whether internal trade. Internal trade refers to the takeover of liquidation orders by the insurance fund and ADL users. Since it is not a normal matching on the market depth, the transaction price may deviate, and it will not be recorded in the K-line. If it is not an internal trade, this field will not be returned.
    /// </summary>
    [JsonProperty("is_internal")]
    public bool? IsInternal { get; set; }
}

namespace Gate.IO.Api.Stock;

/// <summary>Stock account balance history item</summary>
public record GateStockBalanceRecord
{
    /// <summary>Record ID.</summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? Id { get; set; }

    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Signed cash change.</summary>
    [JsonProperty("change"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Change { get; set; }

    /// <summary>Cash balance after this change.</summary>
    [JsonProperty("balance"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Balance { get; set; }

    /// <summary>Share quantity delta, possibly empty for cash movements.</summary>
    [JsonProperty("stock_change")]
    public string StockChange { get; set; }

    /// <summary>Type.</summary>
    [JsonProperty("type")]
    public string Type { get; set; }

    /// <summary>Business.</summary>
    [JsonProperty("business")]
    public string Business { get; set; }

    /// <summary>Related business ID.</summary>
    [JsonProperty("business_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? BusinessId { get; set; }

    /// <summary>Symbol.</summary>
    [JsonProperty("symbol")]
    public string Symbol { get; set; }

    /// <summary>Optional raw JSON string.</summary>
    [JsonProperty("detail")]
    public string Detail { get; set; }

    /// <summary>Version.</summary>
    [JsonProperty("version")]
    public int? Version { get; set; }

    /// <summary>Business event time in Unix seconds.</summary>
    [JsonProperty("time_create"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? EventTime { get; set; }

    /// <summary>Record creation time in Unix seconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }
}

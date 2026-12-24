namespace Gate.IO.Api.CrossEx;

/// <summary>Prediction account change, independent of the trading account ledger.</summary>
public record GateCrossExFundAccountBookRecord
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Id.</summary>
    [JsonProperty("id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Id { get; set; }

    /// <summary>Business ID.</summary>
    [JsonProperty("business_id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string BusinessId { get; set; }

    /// <summary>Coin.</summary>
    [JsonProperty("coin"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Coin { get; set; }

    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Statement type.</summary>
    [JsonProperty("statement_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string StatementType { get; set; }

    /// <summary>Exchange type.</summary>
    [JsonProperty("exchange_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string ExchangeType { get; set; }

    /// <summary>Balance.</summary>
    [JsonProperty("balance"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Balance { get; set; }

    /// <summary>Change.</summary>
    [JsonProperty("change"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Change { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }
}

namespace Gate.IO.Api.Bot;

/// <summary>Reported spot asset or futures market position. Quantities and valuations have separate units.</summary>
public record GateBotPortfolioAssetPosition
{
    /// <summary>Asset.</summary>
    [JsonProperty("asset")]
    public string Asset { get; set; }

    /// <summary>Market.</summary>
    [JsonProperty("market")]
    public string Market { get; set; }

    /// <summary>Side.</summary>
    [JsonProperty("side")]
    public string Side { get; set; }

    /// <summary>Amount.</summary>
    [JsonProperty("amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Amount { get; set; }

    /// <summary>Amount Unit.</summary>
    [JsonProperty("amount_unit")]
    public string AmountUnit { get; set; }

    /// <summary>Entry Price.</summary>
    [JsonProperty("entry_price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? EntryPrice { get; set; }

    /// <summary>Position Value.</summary>
    [JsonProperty("position_value"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PositionValue { get; set; }

    /// <summary>Position Value Unit.</summary>
    [JsonProperty("position_value_unit")]
    public string PositionValueUnit { get; set; }

    /// <summary>Target Weight.</summary>
    [JsonProperty("target_weight"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TargetWeight { get; set; }

    /// <summary>Leverage.</summary>
    [JsonProperty("leverage"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Leverage { get; set; }
}

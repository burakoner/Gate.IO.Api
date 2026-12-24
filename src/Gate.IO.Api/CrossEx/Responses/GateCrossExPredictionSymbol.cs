namespace Gate.IO.Api.CrossEx;

/// <summary>Prediction market rules. Outcome asset IDs are opaque strings.</summary>
public record GateCrossExPredictionSymbol
{
    /// <summary>Complete market symbol.</summary>
    [JsonProperty("symbol"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Exchange type.</summary>
    [JsonProperty("exchange_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string ExchangeType { get; set; }

    /// <summary>Market ID.</summary>
    [JsonProperty("market_id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string MarketId { get; set; }

    /// <summary>Title.</summary>
    [JsonProperty("title"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Title { get; set; }

    /// <summary>Question.</summary>
    [JsonProperty("question"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Question { get; set; }

    /// <summary>Slug.</summary>
    [JsonProperty("slug"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Slug { get; set; }

    /// <summary>Yes outcome.</summary>
    [JsonProperty("yes_outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string YesOutcome { get; set; }

    /// <summary>No outcome.</summary>
    [JsonProperty("no_outcome"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string NoOutcome { get; set; }

    /// <summary>Opaque YES outcome token identifier.</summary>
    [JsonProperty("yes_asset_id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string YesAssetId { get; set; }

    /// <summary>Opaque NO outcome token identifier.</summary>
    [JsonProperty("no_asset_id"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string NoAssetId { get; set; }

    /// <summary>State.</summary>
    [JsonProperty("state"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string State { get; set; }

    /// <summary>Minimum size.</summary>
    [JsonProperty("min_size"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MinimumSize { get; set; }

    /// <summary>Minimum notional.</summary>
    [JsonProperty("min_notional"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MinimumNotional { get; set; }

    /// <summary>Lot size.</summary>
    [JsonProperty("lot_size"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? LotSize { get; set; }

    /// <summary>Tick size.</summary>
    [JsonProperty("tick_size"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TickSize { get; set; }

    /// <summary>Taker rate.</summary>
    [JsonProperty("taker_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TakerRate { get; set; }

    /// <summary>Maker rate.</summary>
    [JsonProperty("maker_rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MakerRate { get; set; }

    /// <summary>Fee type.</summary>
    [JsonProperty("fee_type"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string FeeType { get; set; }

    /// <summary>Start time in Unix milliseconds.</summary>
    [JsonProperty("start_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? StartTime { get; set; }

    /// <summary>End time in Unix milliseconds.</summary>
    [JsonProperty("end_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? EndTime { get; set; }
}

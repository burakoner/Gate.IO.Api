namespace Gate.IO.Api.Earn;

/// <summary>Asset and interest equivalents, not available spending balances.</summary>
public record GateEarnStockDualBalance
{
    /// <summary>User Assets in USDT Equivalent.</summary>
    [JsonProperty("user_asset_usdt", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserAssetUsdt { get; set; }

    /// <summary>User Assets in BTC Equivalent.</summary>
    [JsonProperty("user_asset_btc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserAssetBtc { get; set; }

    /// <summary>Total User Interest in USDT Equivalent.</summary>
    [JsonProperty("user_total_interest_usdt", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserTotalInterestUsdt { get; set; }

    /// <summary>Total User Interest in BTC Equivalent.</summary>
    [JsonProperty("user_total_interest_btc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserTotalInterestBtc { get; set; }
}

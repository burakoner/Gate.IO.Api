namespace Gate.IO.Api.Stock;

/// <summary>
/// Stock trading status
/// </summary>
public enum GateStockTradingStatus
{
    /// <summary>Pre-market session</summary>
    [Map("pre_market")]
    PreMarket,
    /// <summary>Regular session</summary>
    [Map("open")]
    Open,
    /// <summary>Post-market session</summary>
    [Map("post_market")]
    PostMarket,
    /// <summary>Historical responses only. Removed from the current REST contract.</summary>
    [Map("closed")]
    Closed,
    /// <summary>Historical responses only. Removed from the current REST contract.</summary>
    [Map("gt_lp")]
    GateLiquidityProvider,
    /// <summary>Overnight session. This is a response status, not an order session.</summary>
    [Map("night_market")]
    NightMarket,
    /// <summary>Status absent or not recognized by this client.</summary>
    Unknown = -1,
}

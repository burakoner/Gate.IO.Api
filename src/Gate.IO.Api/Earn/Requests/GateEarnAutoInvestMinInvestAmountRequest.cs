namespace Gate.IO.Api.Earn;

/// <summary>
/// Auto invest minimum amount request
/// </summary>
public record GateEarnAutoInvestMinInvestAmountRequest
{
    /// <summary>Required asset class. Zero is invalid.</summary>
    public GateEarnAutoInvestAssetType AssetType { get; set; }

    /// <summary>
    /// Currency
    /// </summary>
    public string Money { get; set; }

    /// <summary>
    /// Investment portfolio
    /// </summary>
    public IEnumerable<GateEarnAutoInvestPortfolioItem> Items { get; set; }
}

/// <summary>Asset class for an auto-invest minimum amount query.</summary>
public enum GateEarnAutoInvestAssetType
{
    /// <summary>Cryptocurrency.</summary>
    Cryptocurrency = 1,
    /// <summary>TradFi stocks.</summary>
    Stock = 2,
}

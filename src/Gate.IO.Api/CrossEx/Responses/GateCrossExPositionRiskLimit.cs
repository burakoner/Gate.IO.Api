namespace Gate.IO.Api.CrossEx;

/// <summary>Per-position tiers, distinct from general venue risk limits.</summary>
public record GateCrossExPositionRiskLimit
{
    /// <summary>Position symbol.</summary>
    [JsonProperty("symbol", Required = Required.Always)]
    public string Symbol { get; set; }

    /// <summary>Applicable tiers.</summary>
    [JsonProperty("tiers", Required = Required.Always)]
    public List<GateCrossExRiskLimitTier> Tiers { get; set; }
}

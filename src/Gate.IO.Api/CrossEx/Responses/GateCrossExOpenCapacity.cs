namespace Gate.IO.Api.CrossEx;

/// <summary>Only sides below the reporting threshold are listed. Zero prevents opening, not closing.</summary>
public record GateCrossExOpenCapacity
{
    /// <summary>Futures symbol.</summary>
    [JsonProperty("symbol", Required = Required.Always), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Long or short.</summary>
    [JsonProperty("position_side", Required = Required.Always), JsonConverter(typeof(GateCrossExPositionSideConverter))]
    public GateCrossExPositionSide PositionSide { get; set; }

    /// <summary>Maximum additional opening notional.</summary>
    [JsonProperty("available_to_open_notional", Required = Required.Always)]
    public decimal AvailableToOpenNotional { get; set; }
}

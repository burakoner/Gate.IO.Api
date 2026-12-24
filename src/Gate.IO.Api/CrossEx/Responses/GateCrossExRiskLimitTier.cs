namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx risk limit tier
/// </summary>
public record GateCrossExRiskLimitTier
{
    /// <summary>
    /// Gets or sets the Minimum Risk Limit Value.
    /// </summary>
    [JsonProperty("min_risk_limit_value", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal MinimumRiskLimitValue { get; set; }

    /// <summary>
    /// Gets or sets the Maximum Risk Limit Value.
    /// </summary>
    [JsonProperty("max_risk_limit_value", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal MaximumRiskLimitValue { get; set; }

    /// <summary>
    /// Gets or sets the Quick Calculation Amount.
    /// </summary>
    [JsonProperty("quick_cal_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal QuickCalculationAmount { get; set; }

    /// <summary>
    /// Gets or sets the Maximum Leverage.
    /// </summary>
    [JsonProperty("leverage_max", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal MaximumLeverage { get; set; }

    /// <summary>
    /// Gets or sets the Maintenance Rate.
    /// </summary>
    [JsonProperty("maintenance_rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal MaintenanceRate { get; set; }

    /// <summary>
    /// Gets or sets the Tier.
    /// </summary>
    [JsonProperty("tier", Required = Required.Always)]
    public int Tier { get; set; }
}

namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx supported transfer currency
/// </summary>
public record GateCrossExTransferCoin
{
    /// <summary>
    /// Gets or sets the Coin.
    /// </summary>
    [JsonProperty("coin", Required = Required.Always)]
    public string Coin { get; set; }

    /// <summary>
    /// Gets or sets the Minimum Transfer Amount.
    /// </summary>
    [JsonProperty("min_trans_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal MinimumTransferAmount { get; set; }

    /// <summary>
    /// Gets or sets the Estimated Fee.
    /// </summary>
    [JsonProperty("est_fee", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal EstimatedFee { get; set; }

    /// <summary>
    /// Gets or sets the Precision.
    /// </summary>
    [JsonProperty("precision", Required = Required.Always)]
    public int Precision { get; set; }

    /// <summary>
    /// Gets or sets the Is Disabled.
    /// </summary>
    [JsonProperty("is_disabled", Required = Required.Always)]
    public int IsDisabled { get; set; }
}

namespace Gate.IO.Api.TradFi;

/// <summary>
/// TradFi order update request
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateTradFiOrderUpdateRequest
{
    /// <summary>
    /// New positive order price.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Price { get; set; }

    /// <summary>
    /// Positive price to set or retain. Leave null only when explicitly clearing take profit.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TakeProfitPrice { get; set; }

    /// <summary>
    /// Positive price to set or retain. Leave null only when explicitly clearing stop loss.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLossPrice { get; set; }

    /// <summary>Send price_tp = "0" to remove take profit. Do not also supply a price.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool ClearTakeProfit { get; set; }

    /// <summary>Send price_sl = "0" to remove stop loss. Do not also supply a price.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool ClearStopLoss { get; set; }
}

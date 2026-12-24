namespace Gate.IO.Api.Futures;

/// <summary>
/// Cancel trail orders with at least one explicit filter.
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateFuturesTrailOrdersCancelRequest
{
    /// <summary>
    /// Gets or sets the Contract.
    /// </summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Contract { get; set; }

    /// <summary>
    /// Limit cancellation to long (1) or short (2) positions.
    /// </summary>
    [JsonConverter(typeof(GateStrictValueConverter))]
    public int? RelatedPosition { get; set; }
}

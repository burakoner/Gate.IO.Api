namespace Gate.IO.Api.Futures;

/// <summary>
/// Futures public trade query request
/// </summary>
public record GateFuturesTradeQueryRequest
{
    /// <summary>Send the timeUnit: microsecond header. Availability varies by account and query.</summary>
    public bool RequestMicroseconds { get; set; }

    /// <summary>
    /// Gets or sets the Contract.
    /// </summary>
    public string Contract { get; set; }
    /// <summary>
    /// Gets or sets the From.
    /// </summary>
    public DateTime? From { get; set; }
    /// <summary>
    /// Gets or sets the To.
    /// </summary>
    public DateTime? To { get; set; }
    /// <summary>
    /// Gets or sets the Limit.
    /// </summary>
    public int? Limit { get; set; }
    /// <summary>
    /// Gets or sets the Offset.
    /// </summary>
    public int? Offset { get; set; }
    /// <summary>
    /// Gets or sets the Last ID.
    /// </summary>
    [JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? LastId { get; set; }
}

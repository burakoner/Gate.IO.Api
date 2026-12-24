namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx history query request
/// </summary>
public record GateCrossExHistoryQueryRequest
{
    /// <summary>
    /// Page number
    /// </summary>
    public int? Page { get; set; }

    /// <summary>
    /// Maximum number of records returned in a single list. GetHistoricalPositionsAsync documents a maximum of 1000.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// Trading pair
    /// </summary>
    public string Symbol { get; set; }

    /// <summary>
    /// Start time, serialized as a Unix timestamp in milliseconds. Prefer UTC.
    /// GetHistoricalPositionsAsync normalizes explicit Local values; Unspecified retains the legacy UTC interpretation.
    /// </summary>
    public DateTime? From { get; set; }

    /// <summary>
    /// End time, serialized as a Unix timestamp in milliseconds. Prefer UTC.
    /// GetHistoricalPositionsAsync normalizes explicit Local values; Unspecified retains the legacy UTC interpretation.
    /// </summary>
    public DateTime? To { get; set; }

    /// <summary>
    /// Order attributes used to filter historical orders. Do not supply this filter for trade history.
    /// </summary>
    public IEnumerable<GateCrossExOrderAttribute> Attributes { get; set; }

    /// <summary>Exact platform order ID for order or trade history.</summary>
    public long? OrderId { get; set; }

    /// <summary>Exact client reference for order history. Both filters apply when OrderId is also supplied.</summary>
    public string Text { get; set; }
}

namespace Gate.IO.Api.CrossEx;

/// <summary>Inclusive history filters. Time bounds start at 2025-01-01 UTC. Page numbering starts at one.</summary>
public record GateCrossExPredictionHistoryQueryRequest
{
    /// <summary>Market symbol.</summary>
    public string Symbol { get; set; }

    /// <summary>Platform order ID for order and trade histories only.</summary>
    public long? OrderId { get; set; }

    /// <summary>Exact client order reference, only for order history.</summary>
    public string Text { get; set; }

    /// <summary>Order history only: COMMON, PREDICTION_SETTLEMENT or both.</summary>
    public IEnumerable<string> Attributes { get; set; }

    /// <summary>Start instant, inclusive.</summary>
    public DateTime? From { get; set; }

    /// <summary>End instant, inclusive.</summary>
    public DateTime? To { get; set; }

    /// <summary>One-based page.</summary>
    public int? Page { get; set; }

    /// <summary>Records per page.</summary>
    public int? Limit { get; set; }
}

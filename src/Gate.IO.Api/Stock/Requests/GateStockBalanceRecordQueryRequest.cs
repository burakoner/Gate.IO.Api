namespace Gate.IO.Api.Stock;

/// <summary>Optional filters for the authenticated user's stock balance records.</summary>
public record GateStockBalanceRecordQueryRequest
{
    /// <summary>Comma-separated record types.</summary>
    public string Type { get; set; }
    /// <summary>Comma-separated business identifiers.</summary>
    public string Business { get; set; }
    /// <summary>Stock symbol.</summary>
    public string Symbol { get; set; }
    /// <summary>Start of the record creation time range in Unix seconds.</summary>
    public long? BeginTime { get; set; }
    /// <summary>End of range in Unix seconds, strictly after BeginTime.</summary>
    public long? EndTime { get; set; }
    /// <summary>Exclusive lower bound on record ID. Changes the default sort to ascending.</summary>
    [JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? StartId { get; set; }
    /// <summary>Sort by record ID, asc or desc.</summary>
    public string SortDirection { get; set; }
    /// <summary>Include raw business details only when explicitly requested.</summary>
    [JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IncludeDetail { get; set; }
    /// <summary>Page number starting at one.</summary>
    public int? Page { get; set; }
    /// <summary>Page size. The server caps it at 100.</summary>
    public int? PageSize { get; set; }
}

namespace Gate.IO.Api.Earn;

/// <summary>Public stock dual plans. The quote currency is not restricted to the crypto plan enum.</summary>
public record GateEarnStockDualPlanQueryRequest
{
    /// <summary>Specific plan ID, sent as a decimal string.</summary>
    public long? PlanId { get; set; }
    /// <summary>Underlying currency.</summary>
    public string Coin { get; set; }
    /// <summary>Buy low (put) or sell high (call).</summary>
    public GateEarnDualOptionType? Type { get; set; }
    /// <summary>Settlement currency. Gate defaults to USDT when omitted.</summary>
    public string QuoteCurrency { get; set; }
    /// <summary>Product ordering.</summary>
    public GateEarnDualPlanSort? Sort { get; set; }
    /// <summary>Page number.</summary>
    public int? Page { get; set; }
    /// <summary>At most 100 products.</summary>
    public int? PageSize { get; set; }
}

/// <summary>Both page_size and limit are independent filters on stock dual orders.</summary>
public record GateEarnStockDualOrderQueryRequest
{
    /// <summary>Investment token.</summary>
    public string Coin { get; set; }
    /// <summary>Order status. Omit for Gate's default (all).</summary>
    public GateEarnDualOrderQueryStatus? Status { get; set; }
    /// <summary>Put or call.</summary>
    public GateEarnDualOptionType? Type { get; set; }
    /// <summary>Beginning of the query range, sent in Unix seconds.</summary>
    public DateTime? From { get; set; }
    /// <summary>End of the query range, sent in Unix seconds.</summary>
    public DateTime? To { get; set; }
    /// <summary>Page number.</summary>
    public int? Page { get; set; }
    /// <summary>Maximum records in a single list.</summary>
    public int? Limit { get; set; }
    /// <summary>At most 100; the default is applied by Gate.</summary>
    public int? PageSize { get; set; }
}

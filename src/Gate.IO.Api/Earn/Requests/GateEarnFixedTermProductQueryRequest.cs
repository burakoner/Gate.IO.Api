namespace Gate.IO.Api.Earn;

/// <summary>
/// Fixed-term Earn product query request
/// </summary>
public record GateEarnFixedTermProductQueryRequest
{
    /// <summary>
    /// Currency
    /// </summary>
    public string Asset { get; set; }

    /// <summary>
    /// Product type
    /// </summary>
    public GateEarnFixedTermProductType? Type { get; set; }

    /// <summary>Product status. Use 2 for subscribable products.</summary>
    public int? Status { get; set; }

    /// <summary>Visibility filter. Use "2" for visible products.</summary>
    public string ShowStatus { get; set; }

    /// <summary>
    /// Page number
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Page size
    /// </summary>
    public int Limit { get; set; } = 100;
}

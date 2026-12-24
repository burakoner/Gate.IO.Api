namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC fiat order page
/// </summary>
public record GateOtcFiatOrderPage
{
    /// <summary>
    /// Page number
    /// </summary>
    [JsonProperty("pn", Required = Required.Always)]
    public int PageNumber { get; set; }

    /// <summary>
    /// Number of items per page
    /// </summary>
    [JsonProperty("ps", Required = Required.Always)]
    public int PageSize { get; set; }

    /// <summary>
    /// Total pages
    /// </summary>
    [JsonProperty("total_pn", Required = Required.Always)]
    public int TotalPages { get; set; }

    /// <summary>
    /// Total item count
    /// </summary>
    [JsonProperty("count", Required = Required.Always)]
    public int Count { get; set; }

    /// <summary>
    /// Orders
    /// </summary>
    [JsonProperty("lists", Required = Required.Always)]
    public List<GateOtcFiatOrder> List { get; set; } = [];
}

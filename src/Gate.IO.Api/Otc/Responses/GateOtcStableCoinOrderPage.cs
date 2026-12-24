namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC stablecoin order page
/// </summary>
public record GateOtcStableCoinOrderPage
{
    /// <summary>
    /// Total item count
    /// </summary>
    [JsonProperty("total", Required = Required.Always)]
    public int Total { get; set; }

    /// <summary>
    /// Number of records per page
    /// </summary>
    [JsonProperty("page_size", Required = Required.Always)]
    public int PageSize { get; set; }

    /// <summary>
    /// Page number
    /// </summary>
    [JsonProperty("page_number", Required = Required.Always)]
    public int PageNumber { get; set; }

    /// <summary>
    /// Total pages
    /// </summary>
    [JsonProperty("total_page", Required = Required.Always)]
    public int TotalPage { get; set; }

    /// <summary>
    /// Orders
    /// </summary>
    [JsonProperty("lists", Required = Required.Always)]
    public List<GateOtcStableCoinOrder> List { get; set; } = [];
}

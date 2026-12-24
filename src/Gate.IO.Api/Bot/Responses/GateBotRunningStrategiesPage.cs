namespace Gate.IO.Api.Bot;

/// <summary>
/// Running bot strategies page
/// </summary>
public record GateBotRunningStrategiesPage : GateBotResponse
{
    /// <summary>
    /// Gets or sets the Items.
    /// </summary>
    [JsonProperty("items", Required = Required.Always)]
    public List<GateBotRunningStrategy> Items { get; set; } = [];

    /// <summary>
    /// Gets or sets the Page.
    /// </summary>
    [JsonProperty("page", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int Page { get; set; }

    /// <summary>
    /// Gets or sets the Page Size.
    /// </summary>
    [JsonProperty("page_size", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the Total.
    /// </summary>
    [JsonProperty("total", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int Total { get; set; }
}

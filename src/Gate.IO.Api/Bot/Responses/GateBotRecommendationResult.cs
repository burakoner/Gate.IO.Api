namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot recommendation result
/// </summary>
public record GateBotRecommendationResult : GateBotResponse
{
    /// <summary>
    /// Gets or sets the Scene.
    /// </summary>
    [JsonProperty("scene", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotDiscoverScene>))]
    public GateBotDiscoverScene? Scene { get; set; }

    /// <summary>
    /// Gets or sets the Recommendations.
    /// </summary>
    [JsonProperty("recommendations", Required = Required.Always)]
    public List<GateBotRecommendation> Recommendations { get; set; } = [];

    /// <summary>
    /// Gets or sets the Unsupported Filters.
    /// </summary>
    [JsonProperty("unsupported_filters", Required = Required.Always)]
    public List<string> UnsupportedFilters { get; set; } = [];
}

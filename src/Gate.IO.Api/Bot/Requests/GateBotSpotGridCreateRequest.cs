namespace Gate.IO.Api.Bot;

/// <summary>
/// Spot grid creation request
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotSpotGridCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.SpotGrid;
        set { if (value != GateBotStrategyType.SpotGrid) throw new JsonSerializationException("Incorrect Bot strategy type"); }
    }

    /// <summary>
    /// Gets or sets the Market.
    /// </summary>
    [JsonProperty("market", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string Market { get; set; }

    /// <summary>
    /// Gets or sets the Create Parameters.
    /// </summary>
    [JsonProperty("create_params", Required = Required.Always)]
    public GateBotSpotGridCreateParameters CreateParameters { get; set; }
}

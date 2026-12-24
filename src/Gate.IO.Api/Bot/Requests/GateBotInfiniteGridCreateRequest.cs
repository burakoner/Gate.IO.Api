namespace Gate.IO.Api.Bot;

/// <summary>
/// Infinite grid creation request
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotInfiniteGridCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.InfiniteGrid;
        set { if (value != GateBotStrategyType.InfiniteGrid) throw new JsonSerializationException("Incorrect Bot strategy type"); }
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
    public GateBotInfiniteGridCreateParameters CreateParameters { get; set; }
}

namespace Gate.IO.Api.Bot;

/// <summary>
/// Futures grid creation request
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotFuturesGridCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.FuturesGrid;
        set { if (value != GateBotStrategyType.FuturesGrid) throw new JsonSerializationException("Incorrect Bot strategy type"); }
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
    public GateBotFuturesGridCreateParameters CreateParameters { get; set; }
}

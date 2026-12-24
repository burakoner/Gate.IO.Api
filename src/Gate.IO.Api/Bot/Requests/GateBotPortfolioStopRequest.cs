namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy stop request
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotPortfolioStopRequest : GateBotRequestHeaders
{
    /// <summary>
    /// Gets or sets the Strategy ID.
    /// </summary>
    [JsonProperty("strategy_id", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string StrategyId { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Type.
    /// </summary>
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    public GateBotStrategyType StrategyType { get; set; }

    /// <summary>Required for smart positions only. Other products have fixed exit rules.</summary>
    [JsonProperty("stop_mode", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotEnumConverter<GateBotStopMode>))]
    public GateBotStopMode? StopMode { get; set; }

    /// <summary>Required only for a smart-position limit exit.</summary>
    [JsonProperty("stop_options", NullValueHandling = NullValueHandling.Ignore)]
    public GateBotStopOptions StopOptions { get; set; }
}

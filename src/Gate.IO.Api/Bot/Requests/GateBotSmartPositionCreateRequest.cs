namespace Gate.IO.Api.Bot;

/// <summary>Create a multi-member strategy without a top-level market.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotSmartPositionCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.SmartPosition;
        set { if (value != GateBotStrategyType.SmartPosition) throw new JsonSerializationException("Incorrect Bot strategy type"); }
    }

    /// <summary>Portfolio allocation and rebalance instructions.</summary>
    [JsonProperty("create_params", Required = Required.Always)]
    public GateBotSmartPositionCreateParameters CreateParameters { get; set; }
}

namespace Gate.IO.Api.Bot;

/// <summary>Create a multi-member strategy without a top-level market.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotFuturesComboCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.FuturesCombo;
        set { if (value != GateBotStrategyType.FuturesCombo) throw new JsonSerializationException("Incorrect Bot strategy type"); }
    }

    /// <summary>Portfolio allocation and rebalance instructions.</summary>
    [JsonProperty("create_params", Required = Required.Always)]
    public GateBotFuturesComboCreateParameters CreateParameters { get; set; }
}

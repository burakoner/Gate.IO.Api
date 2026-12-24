namespace Gate.IO.Api.Bot;

/// <summary>
/// Contract martingale creation request
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotContractMartingaleCreateRequest : GateBotRequestHeaders
{
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    private GateBotStrategyType SavedStrategy
    {
        get => GateBotStrategyType.ContractMartingale;
        set { if (value != GateBotStrategyType.ContractMartingale) throw new JsonSerializationException("Incorrect Bot strategy type"); }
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
    public GateBotContractMartingaleCreateParameters CreateParameters { get; set; }
}

namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy detail
/// </summary>
public record GateBotPortfolioDetail : GateBotResponse
{
    /// <summary>
    /// Gets or sets the Strategy ID.
    /// </summary>
    [JsonProperty("strategy_id", Required = Required.Always)]
    public string StrategyId { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Type.
    /// </summary>
    [JsonProperty("strategy_type", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    public GateBotStrategyType? StrategyType { get; set; }

    /// <summary>
    /// Gets or sets the Market.
    /// </summary>
    [JsonProperty("market", Required = Required.Always)]
    public string Market { get; set; }

    /// <summary>
    /// Gets or sets the Status.
    /// </summary>
    [JsonProperty("status", Required = Required.Always)]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the Base Info.
    /// </summary>
    [JsonProperty("base_info", Required = Required.Always)]
    public GateBotPortfolioBaseInfo BaseInfo { get; set; }

    /// <summary>
    /// Gets or sets the Metrics.
    /// </summary>
    [JsonProperty("metrics", Required = Required.Always)]
    public GateBotPortfolioMetrics Metrics { get; set; }

    /// <summary>
    /// Gets or sets the Position.
    /// </summary>
    [JsonProperty("position")]
    public GateBotPortfolioPosition Position { get; set; }

    /// <summary>
    /// Gets or sets the Stop Supported.
    /// </summary>
    [JsonProperty("stop_supported", Required = Required.Always), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool StopSupported { get; set; }

    /// <summary>Spot portfolio members.</summary>
    [JsonProperty("assets")]
    public List<string> Assets { get; set; }

    /// <summary>Contract portfolio members.</summary>
    [JsonProperty("markets")]
    public List<string> Markets { get; set; }

    /// <summary>Positions.</summary>
    [JsonProperty("positions")]
    public List<GateBotPortfolioAssetPosition> Positions { get; set; }

    /// <summary>Verification state: verified, partial, unverified or historical.</summary>
    [JsonProperty("positions_status")]
    public string PositionsStatus { get; set; }

    /// <summary>Original product-specific settings. Missing means unverified.</summary>
    [JsonProperty("configuration")]
    public JObject Configuration { get; set; }

    /// <summary>Independent stop, refund and release facts.</summary>
    [JsonProperty("stop_progress")]
    public GateBotStopProgress StopProgress { get; set; }

    /// <summary>Typed view of saved Martingale settings only; other products retain the raw configuration.</summary>
    [JsonIgnore]
    public GateBotMartingaleConfiguration MartingaleConfiguration { get; private set; }

    internal void ReadConfiguration(JsonSerializer serializer)
    {
        if (StrategyType is GateBotStrategyType.SpotMartingale or GateBotStrategyType.ContractMartingale)
        {
            if (Configuration != null && GateSensitiveEnvelopeConverter.HasUnexpectedNestedNames(Configuration))
                throw new JsonSerializationException("Ambiguous Bot Martingale configuration");
            MartingaleConfiguration = Configuration?.ToObject<GateBotMartingaleConfiguration>(serializer);
        }
    }
}

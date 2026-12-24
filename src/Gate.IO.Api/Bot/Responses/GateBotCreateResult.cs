namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy creation result
/// </summary>
public record GateBotCreateResult : GateBotResponse
{
    /// <summary>
    /// Gets or sets the Strategy ID.
    /// </summary>
    [JsonProperty("strategy_id")]
    public string StrategyId { get; set; }

    /// <summary>
    /// Gets or sets the Strategy Type.
    /// </summary>
    [JsonProperty("strategy_type"), JsonConverter(typeof(GateBotEnumConverter<GateBotStrategyType>))]
    public GateBotStrategyType? StrategyType { get; set; }

    /// <summary>
    /// Gets or sets the Market.
    /// </summary>
    [JsonProperty("market")]
    public string Market { get; set; }

    /// <summary>
    /// Gets or sets the Status.
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the Jump URL.
    /// </summary>
    [JsonProperty("jump_url")]
    public string JumpUrl { get; set; }

    /// <summary>Pending requires verification. Rejected denotes refusal before effects.</summary>
    [JsonProperty("operation_status")]
    public string OperationStatus { get; set; }

    /// <summary>Null if Gate did not report recovery state.</summary>
    [JsonProperty("recovery_required"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? RecoveryRequired { get; set; }
}

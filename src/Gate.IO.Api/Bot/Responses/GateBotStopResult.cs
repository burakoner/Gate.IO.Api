namespace Gate.IO.Api.Bot;

/// <summary>
/// Bot strategy stop result
/// </summary>
public record GateBotStopResult : GateBotResponse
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
    /// Gets or sets the Status.
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the Result Message.
    /// </summary>
    [JsonProperty("result_message")]
    public string ResultMessage { get; set; }

    /// <summary>Pending requires verification. Rejected denotes refusal before effects.</summary>
    [JsonProperty("operation_status")]
    public string OperationStatus { get; set; }

    /// <summary>Null if Gate did not report recovery state.</summary>
    [JsonProperty("recovery_required"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? RecoveryRequired { get; set; }
}

namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC bank card supplement checklist
/// </summary>
public record GateOtcBankSupplementChecklist : GateOtcBankRequirementContext
{
    /// <summary>
    /// Verification type that determines the supplement endpoint
    /// </summary>
    [JsonProperty("user_type", Required = Required.Always)]
    [JsonConverter(typeof(GateOtcBankEnumConverter))]
    public GateOtcBankUserType UserType { get; set; }

    /// <summary>
    /// Required supplementary material descriptions
    /// </summary>
    [JsonProperty("items", Required = Required.Always)]
    public List<GateOtcBankSupplementChecklistItem> Items { get; set; } = [];

    /// <summary>Supplement Type.</summary>
    [JsonProperty("supplement_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankEnumConverter))]
    public GateOtcBankSupplementType? SupplementType { get; set; }
}

namespace Gate.IO.Api.Otc;

/// <summary>Reported submission state, not approval or permission to trade.</summary>
public record GateOtcBankMutationResult : GateOtcBankContext
{
    /// <summary>Bank Id.</summary>
    [JsonProperty("bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? BankId { get; set; }

    /// <summary>Original Bank Id.</summary>
    [JsonProperty("original_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? OriginalBankId { get; set; }

    /// <summary>Previous Bank Id.</summary>
    [JsonProperty("previous_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? PreviousBankId { get; set; }

    /// <summary>Status.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? Status { get; set; }

    /// <summary>Submission Version.</summary>
    [JsonProperty("submission_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? SubmissionVersion { get; set; }

    /// <summary>Supplement Status.</summary>
    [JsonProperty("supplement_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string SupplementStatus { get; set; }

    /// <summary>Activation Pending.</summary>
    [JsonProperty("activation_pending", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? ActivationPending { get; set; }

    /// <summary>Activation Block Reason.</summary>
    [JsonProperty("activation_block_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ActivationBlockReason { get; set; }

    /// <summary>Default Bank Id.</summary>
    [JsonProperty("default_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? DefaultBankId { get; set; }

    /// <summary>Has Default Bank.</summary>
    [JsonProperty("has_default_bank", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? HasDefaultBank { get; set; }

    /// <summary>Delete Target.</summary>
    [JsonProperty("delete_target", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string DeleteTarget { get; set; }
}

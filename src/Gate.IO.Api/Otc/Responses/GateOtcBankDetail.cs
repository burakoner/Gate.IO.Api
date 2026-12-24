namespace Gate.IO.Api.Otc;

/// <summary>Bank fields returned directly in data; status here is numeric, unlike bank/list.</summary>
public record GateOtcBankDetail : GateOtcBankContext
{
    /// <summary>Bank Id.</summary>
    [JsonProperty("bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? BankId { get; set; }

    /// <summary>Bank Account Name.</summary>
    [JsonProperty("bank_account_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankAccountName { get; set; }

    /// <summary>Bank Name.</summary>
    [JsonProperty("bank_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankName { get; set; }

    /// <summary>Bank Country.</summary>
    [JsonProperty("bank_country", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankCountry { get; set; }

    /// <summary>Bank Country Name.</summary>
    [JsonProperty("bank_country_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankCountryName { get; set; }

    /// <summary>Bank Address.</summary>
    [JsonProperty("bank_address", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankAddress { get; set; }

    /// <summary>Iban.</summary>
    [JsonProperty("iban", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Iban { get; set; }

    /// <summary>Iban Masked.</summary>
    [JsonProperty("iban_masked", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string IbanMasked { get; set; }

    /// <summary>Swift.</summary>
    [JsonProperty("swift", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Swift { get; set; }

    /// <summary>Remittance Line Number.</summary>
    [JsonProperty("remittance_line_number", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string RemittanceLineNumber { get; set; }

    /// <summary>Agent Bank Name.</summary>
    [JsonProperty("agent_bank_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string AgentBankName { get; set; }

    /// <summary>Agent Bank Swift.</summary>
    [JsonProperty("agent_bank_swift", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string AgentBankSwift { get; set; }

    /// <summary>Status.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? Status { get; set; }

    /// <summary>Is Default.</summary>
    [JsonProperty("is_default", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsDefault { get; set; }

    /// <summary>Is Same Name Account.</summary>
    [JsonProperty("is_same_name_account", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsSameNameAccount { get; set; }

    /// <summary>Is Corporate.</summary>
    [JsonProperty("is_corporate", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsCorporate { get; set; }

    /// <summary>Compliance Status.</summary>
    [JsonProperty("compliance_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ComplianceStatus { get; set; }

    /// <summary>Channel Status.</summary>
    [JsonProperty("channel_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ChannelStatus { get; set; }

    /// <summary>Channel Pending Reason.</summary>
    [JsonProperty("channel_pending_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ChannelPendingReason { get; set; }

    /// <summary>Supplement Status.</summary>
    [JsonProperty("supplement_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string SupplementStatus { get; set; }

    /// <summary>Review Version.</summary>
    [JsonProperty("review_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public long? ReviewVersion { get; set; }

    /// <summary>Submission Version.</summary>
    [JsonProperty("submission_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? SubmissionVersion { get; set; }

    /// <summary>Allowed Actions.</summary>
    [JsonProperty("allowed_actions", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> AllowedActions { get; set; }

    /// <summary>Binding Reason.</summary>
    [JsonProperty("binding_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BindingReason { get; set; }

    /// <summary>Withdrawal Relationship.</summary>
    [JsonProperty("withdrawal_relationship", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string WithdrawalRelationship { get; set; }

    /// <summary>Bank Materials.</summary>
    [JsonProperty("bank_materials", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, List<GateOtcBankMaterialViewFile>> BankMaterials { get; set; }

    /// <summary>Original Bank Id.</summary>
    [JsonProperty("original_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? OriginalBankId { get; set; }

    /// <summary>Active Supplement Bank Id.</summary>
    [JsonProperty("active_supplement_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? ActiveSupplementBankId { get; set; }

    /// <summary>Replaced By Bank Id.</summary>
    [JsonProperty("replaced_by_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? ReplacedByBankId { get; set; }

    /// <summary>Compliance Memo.</summary>
    [JsonProperty("compliance_memo", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ComplianceMemo { get; set; }

    /// <summary>Channel Memo.</summary>
    [JsonProperty("channel_memo", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ChannelMemo { get; set; }

    /// <summary>Reject Reason.</summary>
    [JsonProperty("reject_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string RejectReason { get; set; }

    /// <summary>Supplement Reject Reason.</summary>
    [JsonProperty("supplement_reject_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string SupplementRejectReason { get; set; }

    /// <summary>Approved At.</summary>
    [JsonProperty("approved_at", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? ApprovedAt { get; set; }

    /// <summary>First Approved At.</summary>
    [JsonProperty("first_approved_at", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? FirstApprovedAt { get; set; }

    /// <summary>Cooling Off Expire At.</summary>
    [JsonProperty("cooling_off_expire_at", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? CoolingOffExpireAt { get; set; }

    /// <summary>Deadline At.</summary>
    [JsonProperty("deadline_at", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? DeadlineAt { get; set; }

    /// <summary>Cooling Off Remaining Seconds.</summary>
    [JsonProperty("cooling_off_remaining_seconds", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? CoolingOffRemainingSeconds { get; set; }

    /// <summary>Can Order.</summary>
    [JsonProperty("can_order", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? CanOrder { get; set; }

    /// <summary>Can Delete.</summary>
    [JsonProperty("can_delete", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? CanDelete { get; set; }

    /// <summary>Activation Pending.</summary>
    [JsonProperty("activation_pending", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? ActivationPending { get; set; }

    /// <summary>Supplement Overdue.</summary>
    [JsonProperty("supplement_overdue", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? SupplementOverdue { get; set; }

    /// <summary>Activation Block Reason.</summary>
    [JsonProperty("activation_block_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ActivationBlockReason { get; set; }

    /// <summary>Trade Block Reason.</summary>
    [JsonProperty("trade_block_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string TradeBlockReason { get; set; }

    /// <summary>Supplement Source.</summary>
    [JsonProperty("supplement_source", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string SupplementSource { get; set; }

    /// <summary>Lifecycle Reject Reason.</summary>
    [JsonProperty("lifecycle_reject_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string LifecycleRejectReason { get; set; }
}

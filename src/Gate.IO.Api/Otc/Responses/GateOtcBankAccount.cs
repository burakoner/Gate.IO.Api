namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC bank account
/// </summary>
public record GateOtcBankAccount
{
    /// <summary>
    /// Bank ID
    /// </summary>
    [JsonProperty("id", Required = Required.Always)]
    public string Id { get; set; }

    /// <summary>
    /// Bank account name
    /// </summary>
    [JsonProperty("bank_account_name", Required = Required.Always)]
    public string BankAccountName { get; set; }

    /// <summary>
    /// Bank name
    /// </summary>
    [JsonProperty("bank_name", Required = Required.Always)]
    public string BankName { get; set; }

    /// <summary>
    /// Bank country
    /// </summary>
    [JsonProperty("bank_country")]
    public string BankCountry { get; set; }

    /// <summary>
    /// Bank address
    /// </summary>
    [JsonProperty("bank_address")]
    public string BankAddress { get; set; }

    /// <summary>
    /// Masked account number or IBAN. Do not resubmit as a full account number.
    /// </summary>
    [JsonProperty("iban")]
    public string Iban { get; set; }

    /// <summary>
    /// SWIFT code
    /// </summary>
    [JsonProperty("swift")]
    public string Swift { get; set; }

    /// <summary>
    /// Remittance routing number
    /// </summary>
    [JsonProperty("remittance_line_number")]
    public string RemittanceLineNumber { get; set; }

    /// <summary>
    /// Correspondent bank name
    /// </summary>
    [JsonProperty("agent_bank_name")]
    public string AgentBankName { get; set; }

    /// <summary>
    /// Correspondent bank SWIFT code
    /// </summary>
    [JsonProperty("agent_bank_swift")]
    public string AgentBankSwift { get; set; }

    /// <summary>
    /// Submission time
    /// </summary>
    [JsonProperty("submit_time")]
    public string SubmitTime { get; set; }

    /// <summary>
    /// Update time
    /// </summary>
    [JsonProperty("update_time")]
    public string UpdateTime { get; set; }

    /// <summary>
    /// Status
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>
    /// Whether it is the default bank card
    /// </summary>
    [JsonProperty("is_default"), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsDefault { get; set; }

    /// <summary>Bank id.</summary>
    [JsonProperty("bank_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? BankId { get; set; }

    /// <summary>Current bank id.</summary>
    [JsonProperty("current_bank_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CurrentBankId { get; set; }

    /// <summary>Bank country name.</summary>
    [JsonProperty("bank_country_name")]
    public string BankCountryName { get; set; }

    /// <summary>Iban masked.</summary>
    [JsonProperty("iban_masked")]
    public string IbanMasked { get; set; }

    /// <summary>Server-determined same-name flag (1 = yes, 0 = no).</summary>
    [JsonProperty("is_same_name_account"), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsSameNameAccount { get; set; }

    /// <summary>Is corporate.</summary>
    [JsonProperty("is_corporate"), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsCorporate { get; set; }

    /// <summary>Compliance status.</summary>
    [JsonProperty("compliance_status")]
    public string ComplianceStatus { get; set; }

    /// <summary>Channel status.</summary>
    [JsonProperty("channel_status")]
    public string ChannelStatus { get; set; }

    /// <summary>Channel pending reason.</summary>
    [JsonProperty("channel_pending_reason")]
    public string ChannelPendingReason { get; set; }

    /// <summary>Supplement status.</summary>
    [JsonProperty("supplement_status")]
    public string SupplementStatus { get; set; }

    /// <summary>Server review version. Do not increment locally.</summary>
    [JsonProperty("review_version"), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public long? ReviewVersion { get; set; }

    /// <summary>Submission version.</summary>
    [JsonProperty("submission_version"), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? SubmissionVersion { get; set; }

    /// <summary>Allowed actions.</summary>
    [JsonProperty("allowed_actions", ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> AllowedActions { get; set; }

    /// <summary>Binding reason.</summary>
    [JsonProperty("binding_reason")]
    public string BindingReason { get; set; }

    /// <summary>Withdrawal relationship.</summary>
    [JsonProperty("withdrawal_relationship")]
    public string WithdrawalRelationship { get; set; }

    /// <summary>Original bank id.</summary>
    [JsonProperty("original_bank_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OriginalBankId { get; set; }

    /// <summary>Active supplement bank id.</summary>
    [JsonProperty("active_supplement_bank_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? ActiveSupplementBankId { get; set; }

    /// <summary>Replaced by bank id.</summary>
    [JsonProperty("replaced_by_bank_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? ReplacedByBankId { get; set; }

    /// <summary>Compliance memo.</summary>
    [JsonProperty("compliance_memo")]
    public string ComplianceMemo { get; set; }

    /// <summary>Channel memo.</summary>
    [JsonProperty("channel_memo")]
    public string ChannelMemo { get; set; }

    /// <summary>Reject reason.</summary>
    [JsonProperty("reject_reason")]
    public string RejectReason { get; set; }

    /// <summary>Supplement reject reason.</summary>
    [JsonProperty("supplement_reject_reason")]
    public string SupplementRejectReason { get; set; }

    /// <summary>Approved at.</summary>
    [JsonProperty("approved_at")]
    public DateTimeOffset? ApprovedAt { get; set; }

    /// <summary>First approved at.</summary>
    [JsonProperty("first_approved_at")]
    public DateTimeOffset? FirstApprovedAt { get; set; }

    /// <summary>Cooling off expire at.</summary>
    [JsonProperty("cooling_off_expire_at")]
    public DateTimeOffset? CoolingOffExpireAt { get; set; }

    /// <summary>Deadline at.</summary>
    [JsonProperty("deadline_at")]
    public DateTimeOffset? DeadlineAt { get; set; }

    /// <summary>Cooling off remaining seconds.</summary>
    [JsonProperty("cooling_off_remaining_seconds"), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? CoolingOffRemainingSeconds { get; set; }

    /// <summary>Whether bank lifecycle conditions allow orders. Other trading restrictions may still apply.</summary>
    [JsonProperty("can_order"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? CanOrder { get; set; }

    /// <summary>Can delete.</summary>
    [JsonProperty("can_delete"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? CanDelete { get; set; }

    /// <summary>Activation pending.</summary>
    [JsonProperty("activation_pending"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? ActivationPending { get; set; }

    /// <summary>Supplement overdue.</summary>
    [JsonProperty("supplement_overdue"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? SupplementOverdue { get; set; }

    /// <summary>Activation block reason.</summary>
    [JsonProperty("activation_block_reason")]
    public string ActivationBlockReason { get; set; }

    /// <summary>Trade block reason.</summary>
    [JsonProperty("trade_block_reason")]
    public string TradeBlockReason { get; set; }

    /// <summary>Supplement source.</summary>
    [JsonProperty("supplement_source")]
    public string SupplementSource { get; set; }

    /// <summary>Lifecycle reject reason.</summary>
    [JsonProperty("lifecycle_reject_reason")]
    public string LifecycleRejectReason { get; set; }
}

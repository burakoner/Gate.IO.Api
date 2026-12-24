namespace Gate.IO.Api.Otc;

/// <summary>Fields common to compliance submissions. No consent, document or idempotency key is inferred.</summary>
public abstract record GateOtcBankSubmission
{
    /// <summary>Idempotency key, 1–64 characters. Required for supplement and resubmit.</summary>
    [JsonProperty("request_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string RequestId { get; set; }

    /// <summary>Optional categorized schema version: 2.</summary>
    [JsonProperty("material_schema_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? MaterialSchemaVersion { get; set; }

    /// <summary>Omit to retain, send [] to clear one category or send files to replace it.</summary>
    [JsonProperty("bank_materials", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, List<GateOtcBankMaterialFile>> BankMaterials { get; set; }

    /// <summary>Binding Reason.</summary>
    [JsonProperty("binding_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BindingReason { get; set; }

    /// <summary>Withdrawal Relationship.</summary>
    [JsonProperty("withdrawal_relationship", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string WithdrawalRelationship { get; set; }

    /// <summary>Only when the current agreement requires explicit confirmation.</summary>
    [JsonProperty("agreement_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string AgreementVersion { get; set; }

    /// <summary>Send true only with the version and explicit user consent. Otherwise omit both.</summary>
    [JsonProperty("agreement_accepted", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? AgreementAccepted { get; set; }
}

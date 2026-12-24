namespace Gate.IO.Api.Otc;

/// <summary>Quota, name-dependent material rules or evidence on file for the original bank.</summary>
public record GateOtcBankRequirements : GateOtcBankRequirementContext
{
    /// <summary>User Type.</summary>
    [JsonProperty("user_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankEnumConverter))]
    public GateOtcBankUserType? UserType { get; set; }

    /// <summary>Empty at quota lookup does not mean no evidence is required.</summary>
    [JsonProperty("items", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateOtcBankSupplementChecklistItem> Items { get; set; }
}

/// <summary>Shared compliance context returned by requirements and checklist.</summary>
public record GateOtcBankRequirementContext : GateOtcBankContext
{
    /// <summary>Is Same Name Account.</summary>
    [JsonProperty("is_same_name_account", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? IsSameNameAccount { get; set; }

    /// <summary>Material Rule Version.</summary>
    [JsonProperty("material_rule_version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string MaterialRuleVersion { get; set; }

    /// <summary>Skip Material Page.</summary>
    [JsonProperty("skip_material_page", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? SkipMaterialPage { get; set; }

    /// <summary>Material Reuse.</summary>
    [JsonProperty("material_reuse", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankMaterialReuse MaterialReuse { get; set; }

    /// <summary>Agreement.</summary>
    [JsonProperty("agreement", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankAgreement Agreement { get; set; }

    /// <summary>Readiness.</summary>
    [JsonProperty("readiness", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankReadiness Readiness { get; set; }

    /// <summary>Kyc Pending Items.</summary>
    [JsonProperty("kyc_pending_items", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> KycPendingItems { get; set; }

    /// <summary>Bank.</summary>
    [JsonProperty("bank", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankDetail Bank { get; set; }
}

/// <summary>Server authorization, scoped to the current owner and account.</summary>
public record GateOtcBankMaterialReuse
{
    /// <summary>Available.</summary>
    [JsonProperty("available", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? Available { get; set; }

    /// <summary>Source Bank Id.</summary>
    [JsonProperty("source_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? SourceBankId { get; set; }
}

/// <summary>Prerequisites reported by Gate.</summary>
public record GateOtcBankReadiness
{
    /// <summary>Kyc.</summary>
    [JsonProperty("kyc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? Kyc { get; set; }

    /// <summary>Material Rules.</summary>
    [JsonProperty("material_rules", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? MaterialRules { get; set; }
}

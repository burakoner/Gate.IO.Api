namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC bank card supplementary material item
/// </summary>
public record GateOtcBankSupplementChecklistItem
{
    /// <summary>
    /// Supplementary document submission description
    /// </summary>
    [JsonProperty("description")]
    public string Description { get; set; }

    /// <summary>Code.</summary>
    [JsonProperty("code", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Code { get; set; }

    /// <summary>Null means applicability is unresolved.</summary>
    [JsonProperty("required", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? Required { get; set; }

    /// <summary>Scope.</summary>
    [JsonProperty("scope", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Scope { get; set; }

    /// <summary>Min Files.</summary>
    [JsonProperty("min_files", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? MinFiles { get; set; }

    /// <summary>Max Files.</summary>
    [JsonProperty("max_files", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? MaxFiles { get; set; }

    /// <summary>Min File Bytes.</summary>
    [JsonProperty("min_file_bytes", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? MinFileBytes { get; set; }

    /// <summary>Max File Bytes.</summary>
    [JsonProperty("max_file_bytes", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? MaxFileBytes { get; set; }

    /// <summary>Allowed File Types.</summary>
    [JsonProperty("allowed_file_types", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> AllowedFileTypes { get; set; }

    /// <summary>Reuse Status.</summary>
    [JsonProperty("reuse_status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ReuseStatus { get; set; }

    /// <summary>Reusable Files.</summary>
    [JsonProperty("reusable_files", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateOtcBankMaterialViewFile> ReusableFiles { get; set; }

    /// <summary>Reuse Reason.</summary>
    [JsonProperty("reuse_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ReuseReason { get; set; }

    /// <summary>Zh.</summary>
    [JsonProperty("zh", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Zh { get; set; }

    /// <summary>En.</summary>
    [JsonProperty("en", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string En { get; set; }
}

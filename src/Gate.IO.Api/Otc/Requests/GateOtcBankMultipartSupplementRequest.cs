namespace Gate.IO.Api.Otc;

/// <summary>Shared personal and enterprise multipart fields.</summary>
public abstract record GateOtcBankMultipartSupplementRequest : GateOtcBankSubmission
{
    /// <summary>Supplement Type.</summary>
    [JsonProperty("supplement_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankEnumConverter))]
    public GateOtcBankSupplementType? SupplementType { get; set; }

    /// <summary>Direct compliance uploads grouped by category, never mixed with references in that category.</summary>
    [JsonProperty("material_uploads", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, List<GateOtcFileUpload>> MaterialUploads { get; set; }
}

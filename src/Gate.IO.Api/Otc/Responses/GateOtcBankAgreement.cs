namespace Gate.IO.Api.Otc;

/// <summary>Only an explicit, current confirmation permits sending agreement_accepted.</summary>
public record GateOtcBankAgreement
{
    /// <summary>Version.</summary>
    [JsonProperty("version", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Version { get; set; }

    /// <summary>Title.</summary>
    [JsonProperty("title", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Title { get; set; }

    /// <summary>Ordered paragraphs; an empty list does not confirm display or acceptance.</summary>
    [JsonProperty("content", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> Content { get; set; }

    /// <summary>Check pending dependencies before interpreting false.</summary>
    [JsonProperty("requires_confirmation", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? RequiresConfirmation { get; set; }

    /// <summary>Pending Dependencies.</summary>
    [JsonProperty("pending_dependencies", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> PendingDependencies { get; set; }
}

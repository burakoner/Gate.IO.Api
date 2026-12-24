namespace Gate.IO.Api.Otc;

/// <summary>Accounts awaiting user action; under-review applications are excluded.</summary>
public record GateOtcBankSupplementSummary : GateOtcBankContext
{
    /// <summary>Has Pending.</summary>
    [JsonProperty("has_pending", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? HasPending { get; set; }

    /// <summary>Count.</summary>
    [JsonProperty("count", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? Count { get; set; }

    /// <summary>Pending Count.</summary>
    [JsonProperty("pending_count", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankNonNegativeConverter))]
    public int? PendingCount { get; set; }

    /// <summary>Deadline At.</summary>
    [JsonProperty("deadline_at", NullValueHandling = NullValueHandling.Ignore)]
    public DateTimeOffset? DeadlineAt { get; set; }

    /// <summary>Update Url.</summary>
    [JsonProperty("update_url", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string UpdateUrl { get; set; }
}

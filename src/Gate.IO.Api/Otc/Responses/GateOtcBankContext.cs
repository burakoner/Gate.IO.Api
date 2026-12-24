namespace Gate.IO.Api.Otc;

/// <summary>Reported bank capacity, dependencies and field errors. Omission is not authorization.</summary>
public record GateOtcBankContext
{
    /// <summary>Quota.</summary>
    [JsonProperty("quota", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankQuota Quota { get; set; }

    /// <summary>Current Bank Id.</summary>
    [JsonProperty("current_bank_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long? CurrentBankId { get; set; }

    /// <summary>Pending Dependencies.</summary>
    [JsonProperty("pending_dependencies", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public List<string> PendingDependencies { get; set; }

    /// <summary>Add Bank Permission.</summary>
    [JsonProperty("add_bank_permission", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankAddPermission AddBankPermission { get; set; }

    /// <summary>Error Key.</summary>
    [JsonProperty("error_key", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string ErrorKey { get; set; }

    /// <summary>Message Key.</summary>
    [JsonProperty("message_key", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string MessageKey { get; set; }

    /// <summary>Message Params.</summary>
    [JsonProperty("message_params", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankMessageParams MessageParams { get; set; }

    /// <summary>Limit.</summary>
    [JsonProperty("limit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? Limit { get; set; }

    /// <summary>Errors.</summary>
    [JsonProperty("errors", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateOtcBankValueConverter))]
    public Dictionary<string, string> Errors { get; set; }
}

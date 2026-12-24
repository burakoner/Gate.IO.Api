namespace Gate.IO.Api.Otc;

/// <summary>Effective permission for a new bank, not trading eligibility.</summary>
public record GateOtcBankAddPermission
{
    /// <summary>Can Add Bank.</summary>
    [JsonProperty("can_add_bank", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? CanAddBank { get; set; }

    /// <summary>Block Reason.</summary>
    [JsonProperty("block_reason", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BlockReason { get; set; }

    /// <summary>Message Key.</summary>
    [JsonProperty("message_key", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string MessageKey { get; set; }

    /// <summary>Message Params.</summary>
    [JsonProperty("message_params", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcBankMessageParams MessageParams { get; set; }

    /// <summary>Limit.</summary>
    [JsonProperty("limit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? Limit { get; set; }
}

/// <summary>Arguments for the localized bank message.</summary>
public record GateOtcBankMessageParams
{
    /// <summary>Limit.</summary>
    [JsonProperty("limit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public int? Limit { get; set; }
}

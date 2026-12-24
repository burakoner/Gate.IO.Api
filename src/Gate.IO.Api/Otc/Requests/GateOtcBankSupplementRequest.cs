namespace Gate.IO.Api.Otc;

/// <summary>Materials only. Supply the original account and an explicit request ID.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateOtcBankJsonConverter))]
public record GateOtcBankSupplementRequest : GateOtcBankSubmission
{
    /// <summary>Current original bank, not a rejected application.</summary>
    [JsonProperty("original_bank_id", Required = Required.Always), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long OriginalBankId { get; set; }
}

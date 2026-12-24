namespace Gate.IO.Api.Otc;

/// <summary>JSON submission to the personal or enterprise supplement endpoint.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateOtcBankJsonConverter))]
public record GateOtcBankComplianceSupplementRequest : GateOtcBankSubmission
{
    /// <summary>Original bank, serialized as a JSON integer on these two routes.</summary>
    [JsonProperty("bank_id", Required = Required.Always), JsonConverter(typeof(GateOtcBankValueConverter))]
    public long BankId { get; set; }

    /// <summary>Supplement Type.</summary>
    [JsonProperty("supplement_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankEnumConverter))]
    public GateOtcBankSupplementType? SupplementType { get; set; }
}

namespace Gate.IO.Api.Otc;

/// <summary>Start a new review of a rejected application. Omit unchanged bank fields.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateOtcBankJsonConverter))]
public record GateOtcBankResubmitRequest : GateOtcBankSubmission
{
    /// <summary>Rejected application ID. For rejected supplements use the child ID.</summary>
    [JsonProperty("bank_id", Required = Required.Always), JsonConverter(typeof(GateOtcBankIdConverter))]
    public long BankId { get; set; }

    /// <summary>Latest server version. Zero is valid; do not increment it locally.</summary>
    [JsonProperty("review_version", Required = Required.Always), JsonConverter(typeof(GateOtcBankValueConverter))]
    public long? ReviewVersion { get; set; }

    /// <summary>Bank Account Name.</summary>
    [JsonProperty("bank_account_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankAccountName { get; set; }

    /// <summary>Bank Name.</summary>
    [JsonProperty("bank_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankName { get; set; }

    /// <summary>Bank Country.</summary>
    [JsonProperty("bank_country", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankCountry { get; set; }

    /// <summary>Bank Address.</summary>
    [JsonProperty("bank_address", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string BankAddress { get; set; }

    /// <summary>Only a full new account number, never a masked or unchanged number.</summary>
    [JsonProperty("iban", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Iban { get; set; }

    /// <summary>Swift.</summary>
    [JsonProperty("swift", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Swift { get; set; }

    /// <summary>Remittance Line Number.</summary>
    [JsonProperty("remittance_line_number", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string RemittanceLineNumber { get; set; }

    /// <summary>Agent Bank Name.</summary>
    [JsonProperty("agent_bank_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string AgentBankName { get; set; }

    /// <summary>Agent Bank Swift.</summary>
    [JsonProperty("agent_bank_swift", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string AgentBankSwift { get; set; }
}

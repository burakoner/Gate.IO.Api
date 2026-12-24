namespace Gate.IO.Api.Otc;

/// <summary>Displayed file, not an instruction or authorization to reuse it.</summary>
public record GateOtcBankMaterialViewFile
{
    /// <summary>Key.</summary>
    [JsonProperty("key", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Key { get; set; }

    /// <summary>Empty if unknown, not a valid submission type.</summary>
    [JsonProperty("file_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string FileType { get; set; }

    /// <summary>Name.</summary>
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Name { get; set; }

    /// <summary>File Name.</summary>
    [JsonProperty("file_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string FileName { get; set; }

    /// <summary>Temporary URL. Never submit as key.</summary>
    [JsonProperty("url", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Url { get; set; }
}

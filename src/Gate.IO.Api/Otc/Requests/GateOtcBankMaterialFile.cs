namespace Gate.IO.Api.Otc;

/// <summary>Authorized object reference, not a preview URL or a legacy encoded file key.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateOtcBankJsonConverter))]
public record GateOtcBankMaterialFile
{
    /// <summary>Plain object path from the upload form or authorized reusable evidence.</summary>
    [JsonProperty("key", Required = Required.Always), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string Key { get; set; }

    /// <summary>Plain MIME type from the current requirements.</summary>
    [JsonProperty("file_type", Required = Required.Always), JsonConverter(typeof(GateOtcBankValueConverter))]
    public string FileType { get; set; }
}

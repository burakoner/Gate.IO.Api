namespace Gate.IO.Api.P2p;

/// <summary>Temporary credentials. Never log the URL, signed fields, file key or raw response.</summary>
public sealed class GateP2pChatPreUpload
{
    /// <summary>S3 form submission URL.</summary>
    [JsonProperty("url")]
    public string Url { get; set; }

    /// <summary>Send all signed form fields unchanged, followed by the file.</summary>
    [JsonProperty("fields")]
    public Dictionary<string, string> Fields { get; set; }

    /// <summary>Use as a type 1 chat message only after the upload returns HTTP 204.</summary>
    [JsonProperty("file_key")]
    public string FileKey { get; set; }
}

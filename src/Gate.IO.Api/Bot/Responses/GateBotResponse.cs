namespace Gate.IO.Api.Bot;

/// <summary>Business metadata accompanying Bot data. Does not imply execution or settlement.</summary>
public abstract record GateBotResponse
{
    /// <summary>Gate business code, independent of the HTTP status.</summary>
    [JsonIgnore]
    public int? Code { get; internal set; }

    /// <summary>Business message, not a stable identifier.</summary>
    [JsonIgnore]
    public string Message { get; internal set; }

    /// <summary>Stable error label, if returned.</summary>
    [JsonIgnore]
    public string Label { get; internal set; }

    /// <summary>Gate trace identifier, if returned.</summary>
    [JsonIgnore]
    public string TraceId { get; internal set; }
}

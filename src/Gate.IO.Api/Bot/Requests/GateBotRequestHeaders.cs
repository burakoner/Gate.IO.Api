namespace Gate.IO.Api.Bot;

/// <summary>
/// Optional Bot request headers
/// </summary>
public record GateBotRequestHeaders
{
    /// <summary>
    /// Call source identifier
    /// </summary>
    [JsonProperty("X-Gate-Service-Id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string ServiceId { get; set; }

    /// <summary>
    /// Language context, for example en-US
    /// </summary>
    [JsonProperty("X-Gate-AppLang", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string AppLanguage { get; set; }

    /// <summary>
    /// Request link ID
    /// </summary>
    [JsonProperty("X-Request-Id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string RequestId { get; set; }

    /// <summary>
    /// Trace header
    /// </summary>
    [JsonProperty("X-Trace-Id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string TraceId { get; set; }
}

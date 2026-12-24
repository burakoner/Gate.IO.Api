namespace Gate.IO.Api.Futures;

/// <summary>
/// GateFuturesOrderCancel
/// </summary>
public record GateFuturesOrderCancel
{
    /// <summary>
    /// Futures order ID
    /// </summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long OrderId { get; set; }

    /// <summary>
    /// User ID
    /// </summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long UserId { get; set; }

    /// <summary>
    /// Succeeded
    /// </summary>
    [JsonProperty("succeeded")]
    public bool Succeeded { get; set; }

    /// <summary>
    /// Error description when cancellation fails, empty if successful
    /// </summary>
    [JsonProperty("message")]
    public string Message { get; set; }

    /// <summary>Contract on successful cancellation. May be empty or absent on failure.</summary>
    [JsonProperty("contract")]
    public string Contract { get; set; }
}

namespace Gate.IO.Api.Futures;

// All seven trail operations share the same envelope. Read the business code before
// decoding data, since a rejected operation can return a partial or unrelated payload.
internal record GateFuturesTrailResponse
{
    [JsonProperty("code")]
    public JToken Code { get; set; }

    [JsonProperty("message")]
    public string Message { get; set; }

    [JsonProperty("data")]
    public JToken Data { get; set; }

    [JsonProperty("timestamp"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? TimestampMilliseconds { get; set; }
}

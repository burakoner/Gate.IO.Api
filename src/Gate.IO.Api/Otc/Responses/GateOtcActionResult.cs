namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC action result
/// </summary>
public record GateOtcActionResult
{
    /// <summary>
    /// Return code
    /// </summary>
    [JsonProperty("code")]
    public int Code { get; set; }

    /// <summary>
    /// Message
    /// </summary>
    [JsonProperty("message")]
    public string Message { get; set; }

    /// <summary>
    /// Legacy DateTime view, explicitly retained for compatibility. OtcActionResponse does not state a unit.
    /// The shared converter infers units and treats 0/-1 as default; both order creation routes use Unix seconds.
    /// Saved result JSON follows this legacy converter, not an exact reproduction of the server's integer.
    /// </summary>
    [JsonProperty("timestamp")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Order creation data, when returned by Gate. On a merchant mismatch a failed call may retain
    /// the returned identity for reconciliation only. Check the call's Success before using it.
    /// </summary>
    [JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
    public GateOtcOrderCreationData Data { get; set; }
}

/// <summary>Optional platform acknowledgement, not proof of settlement.</summary>
public record GateOtcOrderCreationData
{
    /// <summary>Platform order ID.</summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long OrderId { get; set; }

    /// <summary>Merchant reference if supplied.</summary>
    [JsonProperty("merchant_order_id")]
    public string MerchantOrderId { get; set; }

    /// <summary>Order status.</summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>Conversion order reference.</summary>
    [JsonProperty("client_order_id")]
    public string ClientOrderId { get; set; }
}

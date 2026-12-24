namespace Gate.IO.Api.Earn;

/// <summary>Stock subscription only. Funding selections are for buy-low (put) products only.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateEarnStockDualRequestConverter))]
public sealed record GateEarnStockDualOrderRequest
{
    /// <summary>Stock plan identifier, transmitted as a string.</summary>
    [JsonProperty("plan_id", Required = Required.Always), JsonConverter(typeof(GateEarnDualIdStringConverter))]
    public long PlanId { get; set; }

    /// <summary>Positive subscription amount in the plan investment currency.</summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }

    /// <summary>Optional t- identifier with at most 28 ASCII suffix bytes.</summary>
    [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string Text { get; set; }

    /// <summary>Explicit spot funding selection. Null omits the instruction.</summary>
    [JsonProperty("hit_spot", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualSwitchConverter))]
    public bool? HitSpot { get; set; }

    /// <summary>Explicit stock funding selection. Null omits the instruction.</summary>
    [JsonProperty("hit_stock", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualSwitchConverter))]
    public bool? HitStock { get; set; }

    /// <summary>Explicit Simple Earn funding selection. Null omits the instruction.</summary>
    [JsonProperty("hit_simple", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualSwitchConverter))]
    public bool? HitSimple { get; set; }
}

/// <summary>Redeem a specific stock order using its matching preview token.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateEarnStockDualRequestConverter))]
public sealed record GateEarnStockDualRefundRequest
{
    /// <summary>Order ID, sent as a string.</summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateEarnDualIdStringConverter))]
    public long OrderId { get; set; }

    /// <summary>Unmodified req_id from the stock redemption preview.</summary>
    [JsonProperty("req_id", Required = Required.Always), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string RequestId { get; set; }
}

/// <summary>Explicit order-scoped reinvestment instruction. Missing status must not disable reinvestment.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateEarnStockDualRequestConverter))]
public sealed record GateEarnStockDualReinvestUpdateRequest
{
    /// <summary>Order ID, sent as an integer.</summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long OrderId { get; set; }

    /// <summary>Explicitly enable (1) or disable (0). Null is invalid.</summary>
    [JsonProperty("status", Required = Required.Always), JsonConverter(typeof(GateEarnDualSwitchConverter))]
    public bool? Enabled { get; set; }

    /// <summary>Seconds; omission leaves the documented one-day default to Gate.</summary>
    [JsonProperty("effective_time_duration", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? EffectiveTimeDuration { get; set; }
}

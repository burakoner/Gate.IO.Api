namespace Gate.IO.Api.Otc;

/// <summary>Online stablecoin detail. Only this endpoint scales amounts and rates by 10^8.</summary>
public record GateOtcStableCoinOrderDetail
{
    /// <summary>Platform order ID.</summary>
    [JsonProperty("id", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long Id { get; set; }

    /// <summary>User ID.</summary>
    [JsonProperty("uid"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Transaction reference.</summary>
    [JsonProperty("trade_no", Required = Required.Always)]
    public string TradeNumber { get; set; }

    /// <summary>Order origin.</summary>
    [JsonProperty("source")]
    public string Source { get; set; }

    /// <summary>Payment currency.</summary>
    [JsonProperty("pay_coin", Required = Required.Always)]
    public string PayCoin { get; set; }

    /// <summary>Received currency.</summary>
    [JsonProperty("get_coin", Required = Required.Always)]
    public string GetCoin { get; set; }

    /// <summary>Raw pay_amount scaled by 10^8.</summary>
    [JsonProperty("pay_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PayAmountScaled { get; set; }

    /// <summary>Raw get_amount scaled by 10^8.</summary>
    [JsonProperty("get_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal GetAmountScaled { get; set; }

    /// <summary>Raw actual_get_amount scaled by 10^8.</summary>
    [JsonProperty("actual_get_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ActualGetAmountScaled { get; set; }

    /// <summary>Raw rate scaled by 10^8.</summary>
    [JsonProperty("rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal RateScaled { get; set; }

    /// <summary>Order status.</summary>
    [JsonProperty("status", Required = Required.Always)]
    public string Status { get; set; }

    /// <summary>Raw transfer status.</summary>
    [JsonProperty("transfer_status")]
    public string TransferStatus { get; set; }

    /// <summary>Conversion reference.</summary>
    [JsonProperty("client_order_id")]
    public string ClientOrderId { get; set; }

    /// <summary>Payment time as supplied by Gate.</summary>
    [JsonProperty("paid_time")]
    public string PaidTime { get; set; }

    /// <summary>Creation time as supplied by Gate.</summary>
    [JsonProperty("create_time", Required = Required.Always)]
    public string CreateTime { get; set; }

    /// <summary>Last update time as supplied by Gate.</summary>
    [JsonProperty("update_time")]
    public string UpdateTime { get; set; }

    /// <summary>Online order type.</summary>
    [JsonProperty("order_type", Required = Required.Always)]
    public string OrderType { get; set; }

    /// <summary>Order type label.</summary>
    [JsonProperty("order_type_text", Required = Required.Always)]
    public string OrderTypeText { get; set; }

    /// <summary>Merchant reference.</summary>
    [JsonProperty("merchant_order_id")]
    public string MerchantOrderId { get; set; }

    /// <summary>Payment amount in ordinary units.</summary>
    [JsonIgnore]
    public decimal PayAmount => PayAmountScaled / 100_000_000m;

    /// <summary>Received amount in ordinary units.</summary>
    [JsonIgnore]
    public decimal GetAmount => GetAmountScaled / 100_000_000m;

    /// <summary>Actual delivered amount when available in ordinary units.</summary>
    [JsonIgnore]
    public decimal? ActualGetAmount => ActualGetAmountScaled / 100_000_000m;

    /// <summary>Exchange rate in ordinary units.</summary>
    [JsonIgnore]
    public decimal Rate => RateScaled / 100_000_000m;
}

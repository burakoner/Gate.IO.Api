namespace Gate.IO.Api.Earn;

/// <summary>Redemption preview only. No order is redeemed by reading this response.</summary>
public record GateEarnStockDualRefundPreview
{
    /// <summary>Order creation timestamp.</summary>
    [JsonProperty("create_timest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? CreateTime { get; set; }

    /// <summary>Order delivery timestamp.</summary>
    [JsonProperty("delivery_timest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? DeliveryTime { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("exercise_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExercisePrice { get; set; }

    /// <summary>Investment amount.</summary>
    [JsonProperty("invest_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestAmount { get; set; }

    /// <summary>Investment Token.</summary>
    [JsonProperty("invest_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string InvestCurrency { get; set; }

    /// <summary>Order name identifier.</summary>
    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string Name { get; set; }

    /// <summary>Order ID.</summary>
    [JsonProperty("order_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? OrderId { get; set; }

    /// <summary>Opaque token for this order only. Do not log or replace.</summary>
    [JsonProperty("req_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string RequestId { get; set; }

    /// <summary>Refund fee.</summary>
    [JsonProperty("refund_service_charge", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? RefundServiceCharge { get; set; }

    /// <summary>Settlement price.</summary>
    [JsonProperty("settle_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlePrice { get; set; }

    /// <summary>Settlement amount.</summary>
    [JsonProperty("settlement_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlementAmount { get; set; }

    /// <summary>Settlement currency.</summary>
    [JsonProperty("settlement_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string SettlementCurrency { get; set; }

    /// <summary>Settlement interest.</summary>
    [JsonProperty("settlement_interest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlementInterest { get; set; }

    /// <summary>Settlement principal. Gate spells this field settlement_principle.</summary>
    [JsonProperty("settlement_principle", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlementPrincipal { get; set; }

    /// <summary>Put (buy low) or call (sell high).</summary>
    [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTypeConverter))]
    public GateEarnDualOptionType? Type { get; set; }

    /// <summary>Redemption time.</summary>
    [JsonProperty("money_back_timest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? MoneyBackTime { get; set; }
}

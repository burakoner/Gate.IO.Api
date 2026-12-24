namespace Gate.IO.Api.Earn;

/// <summary>Stock dual order. Unreported settlement details stay null.</summary>
public record GateEarnStockDualOrder
{
    /// <summary>Order ID.</summary>
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? Id { get; set; }

    /// <summary>Product ID.</summary>
    [JsonProperty("plan_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? PlanId { get; set; }

    /// <summary>Investment Quantity.</summary>
    [JsonProperty("invest_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestAmount { get; set; }

    /// <summary>Settlement Quantity.</summary>
    [JsonProperty("settlement_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlementAmount { get; set; }

    /// <summary>Created time.</summary>
    [JsonProperty("create_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? CreateTime { get; set; }

    /// <summary>Completed Time.</summary>
    [JsonProperty("complete_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? CompleteTime { get; set; }

    /// <summary>Reported order state. Placement does not guarantee settlement.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string Status { get; set; }

    /// <summary>Investment Token.</summary>
    [JsonProperty("invest_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string InvestCurrency { get; set; }

    /// <summary>Strike Token.</summary>
    [JsonProperty("exercise_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string ExerciseCurrency { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("exercise_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExercisePrice { get; set; }

    /// <summary>Settlement price.</summary>
    [JsonProperty("settlement_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? SettlementPrice { get; set; }

    /// <summary>Settlement currency.</summary>
    [JsonProperty("settlement_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string SettlementCurrency { get; set; }

    /// <summary>Annual Yield.</summary>
    [JsonProperty("apy_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ApyDisplay { get; set; }

    /// <summary>Settlement Annual Yield.</summary>
    [JsonProperty("apy_settlement", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ApySettlement { get; set; }

    /// <summary>Settlement time.</summary>
    [JsonProperty("delivery_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? DeliveryTime { get; set; }

    /// <summary>Custom order information.</summary>
    [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string Text { get; set; }
}

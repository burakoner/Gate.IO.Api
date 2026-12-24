namespace Gate.IO.Api.Earn;

/// <summary>Public stock dual plan. Unreported prices, times and status remain null.</summary>
public record GateEarnStockDualPlan
{
    /// <summary>Product ID.</summary>
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? Id { get; set; }

    /// <summary>Product Name.</summary>
    [JsonProperty("instrument_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string InstrumentName { get; set; }

    /// <summary>Put (buy low) or call (sell high).</summary>
    [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTypeConverter))]
    public GateEarnDualOptionType? Type { get; set; }

    /// <summary>Investment Token.</summary>
    [JsonProperty("invest_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string InvestCurrency { get; set; }

    /// <summary>Strike Token.</summary>
    [JsonProperty("exercise_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string ExerciseCurrency { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("exercise_price", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? ExercisePrice { get; set; }

    /// <summary>Settlement time.</summary>
    [JsonProperty("delivery_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? DeliveryTime { get; set; }

    /// <summary>Annual Yield.</summary>
    [JsonProperty("apy_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ApyDisplay { get; set; }

    /// <summary>Minimum investment amount.</summary>
    [JsonProperty("min_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MinAmount { get; set; }

    /// <summary>Start Time.</summary>
    [JsonProperty("start_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? StartTime { get; set; }

    /// <summary>End time.</summary>
    [JsonProperty("end_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? EndTime { get; set; }

    /// <summary>Current plan status.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTypeConverter))]
    public GateEarnDualPlanStatus? Status { get; set; }
}

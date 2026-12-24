namespace Gate.IO.Api.Earn;

/// <summary>Public stock dual recommendation; missing limits are not zero.</summary>
public record GateEarnStockDualRecommendation
{
    /// <summary>Product ID.</summary>
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? Id { get; set; }

    /// <summary>Strategy category.</summary>
    [JsonProperty("category", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public int? Category { get; set; }

    /// <summary>Put (buy low) or call (sell high).</summary>
    [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTypeConverter))]
    public GateEarnDualOptionType? Type { get; set; }

    /// <summary>Investment Token.</summary>
    [JsonProperty("invest_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string InvestCurrency { get; set; }

    /// <summary>Strike Token.</summary>
    [JsonProperty("exercise_currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public string ExerciseCurrency { get; set; }

    /// <summary>Annual Yield.</summary>
    [JsonProperty("apy_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ApyDisplay { get; set; }

    /// <summary>Strike price.</summary>
    [JsonProperty("exercise_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ExercisePrice { get; set; }

    /// <summary>Settlement time.</summary>
    [JsonProperty("delivery_timest", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualTimeConverter))]
    public DateTime? DeliveryTime { get; set; }

    /// <summary>Minimum investment amount.</summary>
    [JsonProperty("min_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MinAmount { get; set; }

    /// <summary>Maximum investment amount.</summary>
    [JsonProperty("max_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaxAmount { get; set; }

    /// <summary>Minimum Units.</summary>
    [JsonProperty("min_copies", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? MinCopies { get; set; }

    /// <summary>Maximum Units.</summary>
    [JsonProperty("max_copies", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? MaxCopies { get; set; }

    /// <summary>Lock-up days.</summary>
    [JsonProperty("invest_days", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateEarnDualValueConverter))]
    public long? InvestDays { get; set; }

    /// <summary>Lock-up hours.</summary>
    [JsonProperty("invest_hours", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InvestHours { get; set; }
}

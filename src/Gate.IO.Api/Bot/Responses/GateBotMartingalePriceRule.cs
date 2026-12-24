namespace Gate.IO.Api.Bot;

/// <summary>Reported stop rule, not evidence of execution or effective protection.</summary>
public record GateBotMartingalePriceRule
{
    /// <summary>Price.</summary>
    [JsonProperty("price"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>Original basis, including unknown or a future numeric string.</summary>
    [JsonProperty("price_type"), JsonConverter(typeof(GateBotStringConverter))]
    public string PriceType { get; set; }

    /// <summary>Whether the comparison is greater than or equal.</summary>
    [JsonProperty("is_gte"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IsGreaterThanOrEqual { get; set; }
}

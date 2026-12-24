namespace Gate.IO.Api.Bot;

/// <summary>One limit exit for the whole smart position, with no automatic market fallback.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotStopOptions
{
    /// <summary>One product-supported price expression, passed through as supplied.</summary>
    [JsonProperty("price", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string Price { get; set; }

    /// <summary>Positive validity in seconds. Expiry cancels and returns assets.</summary>
    [JsonProperty("expiration", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long Expiration { get; set; }

    /// <summary>Optional slippage ratio from 0.001 through 0.05, up to six decimals.</summary>
    [JsonProperty("slip", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Slip { get; set; }
}

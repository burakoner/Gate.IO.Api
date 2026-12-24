namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx order update. Supply at least one positive value. Null or zero keeps the corresponding value unchanged.
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateCrossExOrderUpdateRequest
{
    /// <summary>
    /// Modified quantity
    /// </summary>
    [JsonProperty("qty", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Modified price
    /// </summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }
}

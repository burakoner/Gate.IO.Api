namespace Gate.IO.Api.CrossEx;

/// <summary>Prediction order. Supply the complete symbol and verify current size, lot, tick and minimum value rules.</summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateCrossExPredictionOrderRequest
{
    /// <summary>Market symbol.</summary>
    [JsonProperty("symbol", Required = Required.Always), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Market outcome.</summary>
    [JsonProperty("outcome", Required = Required.Always), JsonConverter(typeof(GateCrossExInstructionEnumConverter))]
    public GateCrossExPredictionOutcome Outcome { get; set; }

    /// <summary>Buy or sell.</summary>
    [JsonProperty("side", Required = Required.Always), JsonConverter(typeof(GateCrossExInstructionEnumConverter))]
    public GateCrossExOrderSide Side { get; set; }

    /// <summary>Omission uses the venue LIMIT default.</summary>
    [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateCrossExInstructionEnumConverter))]
    public GateCrossExOrderType? Type { get; set; }

    /// <summary>GTC or POC for limits, IOC or FOK for market orders.</summary>
    [JsonProperty("time_in_force", Required = Required.Always), JsonConverter(typeof(GateCrossExInstructionEnumConverter))]
    public GateCrossExTimeInForce TimeInForce { get; set; }

    /// <summary>Share quantity for limit orders and market sells.</summary>
    [JsonProperty("qty", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>USDC for market buys only. Gate truncates to one decimal place.</summary>
    [JsonProperty("quote_qty", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? QuoteQuantity { get; set; }

    /// <summary>Limit price per share between zero and one, exclusive.</summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Price { get; set; }

    /// <summary>Optional client reference.</summary>
    [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Text { get; set; }
}

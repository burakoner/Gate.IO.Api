namespace Gate.IO.Api.Swap;

/// <summary>Trade direction for the requested asset.</summary>
public enum GateSwapSide
{
    /// <summary>Sell the named asset.</summary>
    Sell = 1,
    /// <summary>Buy the named asset.</summary>
    Buy = 2,
}

internal record GateSwapCurrencyPairList
{
    [JsonProperty("currency_pair", Required = Required.Always)]
    public List<GateSwapCurrencyPair> Pairs { get; set; }
}

/// <summary>Directional Flash Swap V1 market and its amount limits.</summary>
public record GateSwapCurrencyPair
{
    /// <summary>Market.</summary>
    [JsonProperty("market", Required = Required.Always)]
    public string Market { get; set; }

    /// <summary>Sell asset.</summary>
    [JsonProperty("sell_asset", Required = Required.Always)]
    public string SellAsset { get; set; }

    /// <summary>Sell minimum amount.</summary>
    [JsonProperty("sell_min_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal SellMinimumAmount { get; set; }

    /// <summary>Sell maximum amount.</summary>
    [JsonProperty("sell_max_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal SellMaximumAmount { get; set; }

    /// <summary>Buy asset.</summary>
    [JsonProperty("buy_asset", Required = Required.Always)]
    public string BuyAsset { get; set; }

    /// <summary>Buy minimum amount.</summary>
    [JsonProperty("buy_min_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal BuyMinimumAmount { get; set; }

    /// <summary>Buy maximum amount.</summary>
    [JsonProperty("buy_max_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal BuyMaximumAmount { get; set; }
}

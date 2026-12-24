namespace Gate.IO.Api.TradFi;

/// <summary>
/// TradFi order update result
/// </summary>
public record GateTradFiOrderUpdateResult
{
    /// <summary>
    /// Gets or sets the Order ID.
    /// </summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long OrderId { get; set; }

    /// <summary>
    /// Gets or sets the Symbol.
    /// </summary>
    [JsonProperty("symbol", Required = Required.Always)]
    public string Symbol { get; set; }

    /// <summary>
    /// Gets or sets the State.
    /// </summary>
    [JsonProperty("state", Required = Required.Always)]
    public int State { get; set; }

    /// <summary>
    /// Gets or sets the Volume.
    /// </summary>
    [JsonProperty("volume", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Volume { get; set; }

    /// <summary>
    /// Gets or sets the Price.
    /// </summary>
    [JsonProperty("price", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the Take Profit Price.
    /// </summary>
    [JsonProperty("price_tp", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TakeProfitPrice { get; set; }

    /// <summary>
    /// Gets or sets the Stop Loss Price.
    /// </summary>
    [JsonProperty("price_sl", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal StopLossPrice { get; set; }
}

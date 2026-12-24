namespace Gate.IO.Api.Otc;

/// <summary>
/// OTC fiat order
/// </summary>
public record GateOtcFiatOrder
{
    /// <summary>
    /// Current time
    /// </summary>
    [JsonProperty("time")]
    public DateTime? Time { get; set; }

    /// <summary>
    /// Current timestamp
    /// </summary>
    [JsonProperty("timestamp")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? Timestamp { get; set; }

    /// <summary>
    /// Order ID
    /// </summary>
    [JsonProperty("order_id")]
    public string OrderId { get; set; }

    /// <summary>
    /// Trade number
    /// </summary>
    [JsonProperty("trade_no")]
    public string TradeNumber { get; set; }

    /// <summary>
    /// BUY or SELL
    /// </summary>
    [JsonProperty("type")]
    [JsonConverter(typeof(MapConverter))]
    public GateOtcOrderType Type { get; set; }

    /// <summary>
    /// Order status
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>
    /// Fiat currency
    /// </summary>
    [JsonProperty("fiat_currency")]
    public string FiatCurrency { get; set; }

    /// <summary>
    /// Fiat currency information
    /// </summary>
    [JsonProperty("fiat_currency_info")]
    public GateOtcCurrencyInfo FiatCurrencyInfo { get; set; }

    /// <summary>
    /// Fiat amount
    /// </summary>
    [JsonProperty("fiat_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal FiatAmount { get; set; }

    /// <summary>
    /// Cryptocurrency
    /// </summary>
    [JsonProperty("crypto_currency")]
    public string CryptoCurrency { get; set; }

    /// <summary>
    /// Cryptocurrency information
    /// </summary>
    [JsonProperty("crypto_currency_info")]
    public GateOtcCurrencyInfo CryptoCurrencyInfo { get; set; }

    /// <summary>
    /// Cryptocurrency amount
    /// </summary>
    [JsonProperty("crypto_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal CryptoAmount { get; set; }

    /// <summary>
    /// Exchange rate
    /// </summary>
    [JsonProperty("rate"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Rate { get; set; }

    /// <summary>
    /// Promotion code
    /// </summary>
    [JsonProperty("promotion_code")]
    public string PromotionCode { get; set; }
}

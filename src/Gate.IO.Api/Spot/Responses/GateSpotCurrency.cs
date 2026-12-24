namespace Gate.IO.Api.Spot;

/// <summary>
/// Currency
/// </summary>
public record GateSpotCurrency
{
    /// <summary>
    /// Currency symbol
    /// </summary>
    [JsonProperty("currency")]
    public string Symbol { get; set; }

    /// <summary>
    /// Currency name
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; }

    /// <summary>
    /// Whether currency is de-listed
    /// </summary>
    [JsonProperty("delisted")]
    public bool Delisted { get; set; }

    /// <summary>
    /// Whether currency&#39;s withdrawal is disabled
    /// </summary>
    [Obsolete]
    [JsonProperty("withdraw_disabled")]
    public bool WithdrawDisabled { get; set; }

    /// <summary>
    /// Whether currency&#39;s withdrawal is delayed
    /// </summary>
    [Obsolete]
    [JsonProperty("withdraw_delayed")]
    public bool WithdrawDelayed { get; set; }

    /// <summary>
    /// Whether currency&#39;s deposit is disabled
    /// </summary>
    [Obsolete]
    [JsonProperty("deposit_disabled")]
    public bool DepositDisabled { get; set; }

    /// <summary>
    /// Whether currency&#39;s trading is disabled
    /// </summary>
    [JsonProperty("trade_disabled")]
    public bool TradeDisabled { get; set; }

    /// <summary>
    /// Fixed fee rate. Only for fixed rate currencies, not valid for normal currencies
    /// </summary>
    [JsonProperty("fixed_rate")]
    public decimal? FixedFeeRate { get; set; }

    /// <summary>
    /// Chain of currency
    /// </summary>
    [JsonProperty("chain")]
    public string Chain { get; set; }

    /// <summary>
    /// Is it a privacy currency?
    /// </summary>
    [JsonProperty("is_private")]
    public bool? IsPrivacyCurrency { get; set; }

    /// <summary>
    /// All links corresponding to coins
    /// </summary>
    [JsonProperty("chains")]
    public List<GateSpotCurrencyChain> Chains { get; set; }

    /// <summary>
    /// Total supply
    /// </summary>
    [JsonProperty("total_supply"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? TotalSupply { get; set; }

    /// <summary>
    /// Market cap
    /// </summary>
    [JsonProperty("market_cap"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? MarketCap { get; set; }

    /// <summary>
    /// Currency categories
    /// </summary>
    [JsonProperty("category")]
    public List<string> Category { get; set; }

    /// <summary>Optional metadata for a tokenized security.</summary>
    [JsonProperty("tokenized_security_info")]
    public GateSpotTokenizedSecurityInfo TokenizedSecurityInfo { get; set; }
}

/// <summary>Stock and token identifiers are distinct.</summary>
public record GateSpotTokenizedSecurityInfo
{
    /// <summary>Underlying stock symbol.</summary>
    [JsonProperty("underlying")]
    public string Underlying { get; set; }

    /// <summary>Latest split multiplier, when a split occurred.</summary>
    [JsonProperty("current_multiplier"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? CurrentMultiplier { get; set; }

    /// <summary>Underlying security ISIN.</summary>
    [JsonProperty("isin")]
    public string Isin { get; set; }

    /// <summary>Stock token ISIN.</summary>
    [JsonProperty("token_isin")]
    public string TokenIsin { get; set; }
}

/// <summary>
/// GateSpotCurrencyChain
/// </summary>
public record GateSpotCurrencyChain
{
    /// <summary>
    /// Chain name
    /// </summary>
    [JsonProperty("name")]
    public string Name { get; set; }

    /// <summary>
    /// token address
    /// </summary>
    [JsonProperty("addr")]
    public string Address { get; set; }

    /// <summary>
    /// Whether currency&#39;s withdrawal is disabled
    /// </summary>
    [JsonProperty("withdraw_disabled")]
    public bool WithdrawDisabled { get; set; }

    /// <summary>
    /// Whether currency&#39;s withdrawal is delayed
    /// </summary>
    [JsonProperty("withdraw_delayed")]
    public bool WithdrawDelayed { get; set; }

    /// <summary>
    /// Whether currency&#39;s deposit is disabled
    /// </summary>
    [JsonProperty("deposit_disabled")]
    public bool DepositDisabled { get; set; }
}

namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx account book record
/// </summary>
public record GateCrossExAccountBookRecord
{
    /// <summary>
    /// Gets or sets the ID.
    /// </summary>
    [JsonProperty("id", Required = Required.Always)]
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the User ID.
    /// </summary>
    [JsonProperty("user_id", Required = Required.Always)]
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the business ID. For TRANSACTION and TRADING_FEE it is an order ID; for LIQUIDATION_FEE it is a liquidation order ID;
    /// for FUNDING_FEE it identifies the position and funding-fee settlement time. Other entry types use a system-generated processing ID.
    /// </summary>
    [JsonProperty("business_id", Required = Required.Always)]
    public string BusinessId { get; set; }

    /// <summary>
    /// Includes SECURITY_DIVIDEND and SECURITY_CORPORATE_ACTION.
    /// </summary>
    [JsonProperty("statement_type", Required = Required.Always)]
    public string StatementType { get; set; }

    /// <summary>
    /// Gets or sets the Exchange Type.
    /// </summary>
    [JsonProperty("exchange_type", Required = Required.Always)]
    public string ExchangeType { get; set; }

    /// <summary>
    /// Gets or sets the Coin.
    /// </summary>
    [JsonProperty("coin", Required = Required.Always)]
    public string Coin { get; set; }

    /// <summary>
    /// Gets or sets the trading pair.
    /// </summary>
    [JsonProperty("symbol")]
    public string Symbol { get; set; }

    /// <summary>
    /// Gets or sets the Change.
    /// </summary>
    [JsonProperty("change", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Change { get; set; }

    /// <summary>
    /// Gets or sets the Balance.
    /// </summary>
    [JsonProperty("balance", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Balance { get; set; }

    /// <summary>
    /// Gets or sets the Create Time.
    /// </summary>
    [JsonProperty("create_time", Required = Required.Always)]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? CreateTime { get; set; }
}

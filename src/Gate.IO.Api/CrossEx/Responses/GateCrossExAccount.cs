namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx account
/// </summary>
public record GateCrossExAccount
{
    /// <summary>
    /// Gets or sets the User ID.
    /// </summary>
    [JsonProperty("user_id", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>
    /// Gets or sets the Available Margin.
    /// </summary>
    [JsonProperty("available_margin", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? AvailableMargin { get; set; }

    /// <summary>
    /// Gets or sets the Margin Balance.
    /// </summary>
    [JsonProperty("margin_balance", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MarginBalance { get; set; }

    /// <summary>
    /// Gets or sets the Initial Margin.
    /// </summary>
    [JsonProperty("initial_margin", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InitialMargin { get; set; }

    /// <summary>
    /// Gets or sets the Maintenance Margin.
    /// </summary>
    [JsonProperty("maintenance_margin", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaintenanceMargin { get; set; }

    /// <summary>
    /// Gets or sets the Initial Margin Rate.
    /// </summary>
    [JsonProperty("initial_margin_rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? InitialMarginRate { get; set; }

    /// <summary>
    /// Gets or sets the Maintenance Margin Rate.
    /// </summary>
    [JsonProperty("maintenance_margin_rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaintenanceMarginRate { get; set; }

    /// <summary>
    /// Gets or sets the Position Mode.
    /// </summary>
    [JsonProperty("position_mode", Required = Required.Always)]
    public string PositionMode { get; set; }

    /// <summary>
    /// Gets or sets the Account Limit.
    /// </summary>
    [JsonProperty("account_limit"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? AccountLimit { get; set; }

    /// <summary>
    /// Gets or sets the Create Time.
    /// </summary>
    [JsonProperty("create_time", Required = Required.Always)]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? CreateTime { get; set; }

    /// <summary>
    /// Gets or sets the Update Time.
    /// </summary>
    [JsonProperty("update_time", Required = Required.Always)]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? UpdateTime { get; set; }

    /// <summary>
    /// Gets or sets the Account Mode.
    /// </summary>
    [JsonProperty("account_mode")]
    public string AccountMode { get; set; }

    /// <summary>
    /// Gets or sets the Exchange Type.
    /// </summary>
    [JsonProperty("exchange_type")]
    public string ExchangeType { get; set; }

    /// <summary>
    /// Gets or sets the Assets.
    /// </summary>
    [JsonProperty("assets", Required = Required.Always)]
    public List<GateCrossExAccountAsset> Assets { get; set; } = [];
}

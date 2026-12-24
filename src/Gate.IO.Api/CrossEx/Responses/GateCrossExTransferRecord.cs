namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx transfer record
/// </summary>
public record GateCrossExTransferRecord
{
    /// <summary>
    /// Gets or sets the ID.
    /// </summary>
    [JsonProperty("id", Required = Required.Always)]
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the Text.
    /// </summary>
    [JsonProperty("text", Required = Required.Always)]
    public string Text { get; set; }

    /// <summary>
    /// Gets or sets the From Account Type.
    /// </summary>
    [JsonProperty("from_account_type", Required = Required.Always)]
    public string FromAccountType { get; set; }

    /// <summary>
    /// Gets or sets the To Account Type.
    /// </summary>
    [JsonProperty("to_account_type", Required = Required.Always)]
    public string ToAccountType { get; set; }

    /// <summary>
    /// Gets or sets the Coin.
    /// </summary>
    [JsonProperty("coin", Required = Required.Always)]
    public string Coin { get; set; }

    /// <summary>
    /// Gets or sets the Amount.
    /// </summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }

    /// <summary>
    /// Amount received, or null when not yet reported.
    /// </summary>
    [JsonProperty("actual_receive"), JsonConverter(typeof(GateCrossExTransferReceiptConverter))]
    public decimal? ActualReceive { get; set; }

    /// <summary>
    /// Gets or sets the Status.
    /// </summary>
    [JsonProperty("status", Required = Required.Always)]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the Fail Reason.
    /// </summary>
    [JsonProperty("fail_reason")]
    public string FailReason { get; set; }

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
}

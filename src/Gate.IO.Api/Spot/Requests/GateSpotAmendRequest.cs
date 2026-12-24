namespace Gate.IO.Api.Spot;

/// <summary>
/// Spot Amend Order Request
/// </summary>
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateSpotAmendRequest
{
    /// <summary>
    /// Currency pair
    /// </summary>
    [JsonProperty("currency_pair", NullValueHandling = NullValueHandling.Ignore)]
    public string Symbol { get; set; }

    /// <summary>
    /// Positive exchange order ID. Specify this or ClientOrderId, never both.
    /// </summary>
    [JsonIgnore]
    public long? OrderId { get; set; }

    /// <summary>
    /// Custom t- order ID. Saved amendments restore this separately from numeric IDs.
    /// </summary>
    [JsonIgnore]
    public string ClientOrderId { get; set; }

    internal static bool IsClientOrderId(string value) => Regex.IsMatch(value, @"\At-[A-Za-z0-9_.-]{0,28}\z");

    [JsonProperty("order_id", NullValueHandling = NullValueHandling.Ignore, Required = Required.DisallowNull)]
    [JsonConverter(typeof(GateStrictValueConverter))]
    private string OrderIdValue
    {
        get
        {
            // Do not turn two targets or a numeric client ID into a valid saved exchange ID.
            var hasClientId = !string.IsNullOrEmpty(ClientOrderId);
            if (OrderId <= 0 || (hasClientId && (OrderId.HasValue || !IsClientOrderId(ClientOrderId))))
                throw new JsonSerializationException("Invalid or ambiguous Spot amendment target");
            return hasClientId ? ClientOrderId : OrderId?.ToString(CultureInfo.InvariantCulture);
        }
        set
        {
            if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
                && value.IndexOf('\0') < 0)
                OrderId = id;
            else if (IsClientOrderId(value))
                ClientOrderId = value;
            else
                throw new JsonSerializationException("Expected a positive Spot order ID or valid t- client ID");
        }
    }

    /// <summary>
    /// Amount
    /// </summary>
    [JsonProperty("amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Amount { get; set; }

    /// <summary>
    /// Price
    /// </summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Price { get; set; }

    /// <summary>
    /// Amend Text
    /// </summary>
    [JsonProperty("amend_text", NullValueHandling = NullValueHandling.Ignore)]
    public string AmendText { get; set; }

    /// <summary>
    /// Account Type
    /// </summary>
    [JsonConverter(typeof(MapConverter))]
    [JsonProperty("account", NullValueHandling = NullValueHandling.Ignore)]
    public GateSpotAccountType? Account { get; set; }

    /// <summary>
    /// Action Mode
    /// </summary>
    [JsonConverter(typeof(MapConverter))]
    [JsonProperty("action_mode", NullValueHandling = NullValueHandling.Ignore)]
    public GateSpotActionMode? ActionMode { get; set; }

    /// <summary>
    /// Take-profit settings for a limit order. For buy orders, the trigger price must be greater than the order price; for sell orders, it must be lower. Use an empty object to cancel take profit; use null to leave it unchanged.
    /// </summary>
    [JsonProperty("stop_profit", NullValueHandling = NullValueHandling.Ignore)]
    public GateSpotOrderTpsl StopProfit { get; set; }

    /// <summary>
    /// Stop-loss settings for a limit order. For buy orders, the trigger price must be lower than the order price; for sell orders, it must be greater. Use an empty object to cancel stop loss; use null to leave it unchanged.
    /// </summary>
    [JsonProperty("stop_loss", NullValueHandling = NullValueHandling.Ignore)]
    public GateSpotOrderTpsl StopLoss { get; set; }
}

namespace Gate.IO.Api.StockOptions;

/// <summary>Buy or sell a stock option. Limit orders allow day or GTC.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateStockOptionOrderRequest
{
    /// <summary>Full contract symbol, not the underlying.</summary>
    [JsonProperty("symbol", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>1 sell, 2 buy.</summary>
    [JsonProperty("side", Required = Required.Always), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderSide>))]
    public GateStockOptionOrderSide Side { get; set; }

    /// <summary>Select limit or market explicitly.</summary>
    [JsonProperty("order_type", Required = Required.Always), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderType>))]
    public GateStockOptionOrderType OrderType { get; set; }

    /// <summary>Market orders require day.</summary>
    [JsonProperty("time_in_force", Required = Required.Always), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionTimeInForce>))]
    public GateStockOptionTimeInForce TimeInForce { get; set; }

    /// <summary>Required for limit orders; omit for market orders.</summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal? Price { get; set; }

    /// <summary>Positive contract quantity as a decimal string.</summary>
    [JsonProperty("quantity", Required = Required.Always), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal Quantity { get; set; }

    /// <summary>Optional client identifier; omitted when blank.</summary>
    [JsonProperty("client_order_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ClientOrderId { get; set; }
}

/// <summary>Submit a day closing order. Gate derives the closing side.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateStockOptionClosePositionRequest
{
    /// <summary>Full contract symbol, not the underlying.</summary>
    [JsonProperty("symbol", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Positive contract quantity as a decimal string.</summary>
    [JsonProperty("quantity", Required = Required.Always), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal Quantity { get; set; }

    /// <summary>Select limit or market explicitly.</summary>
    [JsonProperty("order_type", Required = Required.Always), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderType>))]
    public GateStockOptionOrderType OrderType { get; set; }

    /// <summary>Required for limit orders; omit for market orders.</summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal? Price { get; set; }

    /// <summary>Optional client identifier; omitted when blank.</summary>
    [JsonProperty("client_order_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ClientOrderId { get; set; }
}

/// <summary>Amend a limit order.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateStockOptionOrderUpdateRequest
{
    /// <summary>New positive limit price.</summary>
    [JsonProperty("price", Required = Required.Always), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal Price { get; set; }

    /// <summary>New total, including previously filled quantity.</summary>
    [JsonProperty("quantity", Required = Required.Always), JsonConverter(typeof(GateInstructionAmountConverter))]
    public decimal Quantity { get; set; }
}

/// <summary>Restrict cancellation by at least one of the supplied filters.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateStockOptionCancelOrdersRequest
{
    /// <summary>One underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>Full contract symbol, not the underlying.</summary>
    [JsonProperty("symbol", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Omit for both sides.</summary>
    [JsonProperty("side", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderSide>))]
    public GateStockOptionOrderSide? Side { get; set; }
}

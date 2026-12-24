namespace Gate.IO.Api.StockOptions;

/// <summary>Current order. See details or history for fee and execution information.</summary>
public record GateStockOptionOrder
{
    /// <summary>Order ID.</summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateStockOptionIdConverter))]
    public long OrderId { get; set; }

    /// <summary>Full option contract symbol.</summary>
    [JsonProperty("symbol", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Symbol { get; set; }

    /// <summary>Option contract name for display.</summary>
    [JsonProperty("symbol_display", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string SymbolDisplay { get; set; }

    /// <summary>Option underlying symbol.</summary>
    [JsonProperty("underlying", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Underlying { get; set; }

    /// <summary>1 sell, 2 buy.</summary>
    [JsonProperty("side", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderSide>))]
    public GateStockOptionOrderSide? Side { get; set; }

    /// <summary>Market or limit.</summary>
    [JsonProperty("order_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderType>))]
    public GateStockOptionOrderType? OrderType { get; set; }

    /// <summary>Order state reported by Gate.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionOrderStatus>))]
    public GateStockOptionOrderStatus? Status { get; set; }

    /// <summary>Human-readable order status description in the requested language.</summary>
    [JsonProperty("status_desc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string StatusDescription { get; set; }

    /// <summary>Day or good until canceled.</summary>
    [JsonProperty("time_in_force", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionEnumConverter<GateStockOptionTimeInForce>))]
    public GateStockOptionTimeInForce? TimeInForce { get; set; }

    /// <summary>Order quantity.</summary>
    [JsonProperty("quantity", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Quantity { get; set; }

    /// <summary>Filled quantity.</summary>
    [JsonProperty("filled_quantity", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? FilledQuantity { get; set; }

    /// <summary>Price in quote currency.</summary>
    [JsonProperty("price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Price { get; set; }

    /// <summary>Order creation time (UTC).</summary>
    [JsonProperty("time_setup", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime? CreateTime { get; set; }
}

/// <summary>Current or finished order, including execution details.</summary>
public record GateStockOptionOrderDetail : GateStockOptionOrder
{
    /// <summary>Average fill price.</summary>
    [JsonProperty("avg_fill_price", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? AverageFillPrice { get; set; }

    /// <summary>Trading fee.</summary>
    [JsonProperty("fee", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStockOptionOptionalAmountConverter))]
    public decimal? Fee { get; set; }

    /// <summary>Order completion time (UTC).</summary>
    [JsonProperty("time_done", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime? FinishTime { get; set; }
}

/// <summary>Closing order identifier. Not proof of execution.</summary>
public record GateStockOptionCloseResult
{
    /// <summary>Order ID.</summary>
    [JsonProperty("order_id", Required = Required.Always), JsonConverter(typeof(GateStockOptionIdConverter))]
    public long OrderId { get; set; }
}

/// <summary>Order ID returned by placement, amendment or cancellation.</summary>
public record GateStockOptionOrderResult
{
    /// <summary>Order ID.</summary>
    [JsonProperty("id", Required = Required.Always), JsonConverter(typeof(GateStockOptionIdConverter))]
    public long Id { get; set; }
}

/// <summary>Bulk cancellation request acknowledgement, not final order status.</summary>
public record GateStockOptionCancelResult
{
    /// <summary>Whether the cancellation request succeeded.</summary>
    [JsonProperty("success", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? Success { get; set; }
}

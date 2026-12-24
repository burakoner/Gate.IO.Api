namespace Gate.IO.Api.Futures;

/// <summary>
/// Full or partial order details shared by Futures/Delivery REST and WebSocket consumers.
/// ACK/RESULT may omit fields; transport success or absent/default values do not prove a fill or cancellation.
/// </summary>
public record GateFuturesOrder
{
    /// <summary>
    /// Futures order ID
    /// </summary>
    [JsonProperty("id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long OrderId { get; set; }

    /// <summary>
    /// User ID
    /// </summary>
    [JsonProperty("user"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long UserId { get; set; }
    
    /// <summary>
    /// Creation time of order
    /// </summary>
    [JsonProperty("create_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// Creation timestamp in milliseconds returned by futures WebSocket order updates.
    /// </summary>
    [JsonProperty("create_time_ms")]
    public long? CreateTimeInMilliseconds { get; set; }

    /// <summary>
    /// Order update time
    /// </summary>
    [JsonProperty("update_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? UpdateTime { get; set; }

    /// <summary>
    /// Order finished time. Not returned if order is open
    /// </summary>
    [JsonProperty("finish_time")]
    [JsonConverter(typeof(DateTimeConverter))]
    public DateTime? FinishTime { get; set; }

    /// <summary>
    /// Finish timestamp in milliseconds returned by futures WebSocket order updates.
    /// </summary>
    [JsonProperty("finish_time_ms")]
    public long? FinishTimeInMilliseconds { get; set; }
    
    /// <summary>
    /// How the order was finished.  - filled: all filled - cancelled: manually cancelled - liquidated: cancelled because of liquidation - ioc: time in force is &#x60;IOC&#x60;, finish immediately - auto_deleveraged: finished by ADL - reduce_only: cancelled because of increasing position while &#x60;reduce-only&#x60; set- position_closed: cancelled because of position close 
    /// </summary>
    [JsonProperty("finish_as"), JsonConverter(typeof(MapConverter))]
    public GateFuturesOrderFinishAs? FinishAs { get; set; }
    
    /// <summary>
    /// Order status - &#x60;open&#x60;: waiting to be traded - &#x60;finished&#x60;: finished
    /// </summary>
    [JsonProperty("status"), JsonConverter(typeof(MapConverter))]
    public GateFuturesOrderStatus Status { get; set; }

    /// <summary>
    /// Futures contract
    /// </summary>
    [JsonProperty("contract")]
    public string Contract { get; set; }

    /// <summary>
    /// Order size. Specify positive number to make a bid, and negative number to ask
    /// </summary>
    [JsonProperty("size")]
    public decimal Size { get; set; }

    /// <summary>
    /// Display size for iceberg order. 0 for non-iceberg. Note that you will have to pay the taker fee for the hidden size
    /// </summary>
    [JsonProperty("iceberg")]
    public decimal Iceberg { get; set; }

        /// <summary>
    /// Order price. 0 for market order with &#x60;tif&#x60; set as &#x60;ioc&#x60;
    /// </summary>
    [JsonProperty("price")]
    public decimal? Price { get; set; }
    
    /// <summary>
    /// Set as true to close the position, with size set to 0
    /// </summary>
    [JsonProperty("close")]
    public bool Close { get; set; }

    /// <summary>
    /// Is the order to close position
    /// </summary>
    [JsonProperty("is_close")]
    public bool IsClose { get; set; }

    /// <summary>Requested reduce-only flag, when echoed separately from is_reduce_only.</summary>
    [JsonProperty("reduce_only")]
    public bool? ReduceOnly { get; set; }
    
    /// <summary>
    /// Is the order reduce-only
    /// </summary>
    [JsonProperty("is_reduce_only")]
    public bool IsReduceOnly { get; set; }
    
    /// <summary>
    /// Is the order for liquidation
    /// </summary>
    [JsonProperty("is_liq")]
    public bool IsLiquidation { get; set; }
    
    /// <summary>
    /// Time in force - gtc: GoodTillCancelled - ioc: ImmediateOrCancelled, taker only - poc: PendingOrCancelled, makes a post-only order that always enjoys a maker fee - fok: FillOrKill, fill either completely or none
    /// </summary>
    [JsonProperty("tif"), JsonConverter(typeof(MapConverter))]
    public GateFuturesTimeInForce TimeInForce { get; set; }

    /// <summary>
    /// Size left to be traded
    /// </summary>
    [JsonProperty("left")]
    public decimal Left { get; set; }

    /// <summary>
    /// Fill price of the order
    /// </summary>
    [JsonProperty("fill_price")]
    public decimal? FillPrice { get; set; }
    
    /// <summary>
    /// User defined information. If not empty, must follow the rules below:  
    /// 1. prefixed with t-
    /// 2. no longer than 28 bytes without t- prefix
    /// 3. can only include 0-9, A-Z, a-z, underscore(_), hyphen(-) or dot(.)
    /// </summary>
    [JsonProperty("text")]
    public string ClientOrderId { get; set; }

    /// <summary>
    /// Taker fee
    /// </summary>
    [JsonProperty("tkfr")]
    public decimal TakerFee { get; set; }

    /// <summary>
    /// Maker fee
    /// </summary>
    [JsonProperty("mkfr")]
    public decimal MakerFee { get; set; }

    /// <summary>
    /// Reference user ID
    /// </summary>
    [JsonProperty("refu"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long ReferenceUserId { get; set; }

    /// <summary>
    /// Set side to close dual-mode position. close_long closes the long side; while close_short the short one. Note size also needs to be set to 0
    /// </summary>
    [JsonProperty("auto_size"), JsonConverter(typeof(MapConverter))]
    public GateFuturesOrderAutoSize? AutoSize { get; set; }

    /// <summary>
    /// Orders between users in the same stp_id group are not allowed to be self-traded
    /// 1. If the stp_id of two orders being matched is non-zero and equal, they will not be executed. Instead, the corresponding strategy will be executed based on the stp_act of the taker.
    /// 2. stp_id returns 0 by default for orders that have not been set for STP group
    /// </summary>
    [JsonProperty("stp_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? SelfTradeActionId { get; set; }

    /// <summary>
    /// Self-Trading Prevention Action. Users can use this field to set self-trade prevetion strategies
    /// 
    /// 1. After users join the STP Group, he can pass stp_act to limit the user's self-trade prevetion strategy. If stp_act is not passed, the default is cn strategy。
    /// 2. When the user does not join the STP group, an error will be returned when passing the stp_act parameter。
    /// 3. If the user did not use 'stp_act' when placing the order, 'stp_act' will return '-'
    /// 
    /// - cn: Cancel newest, Cancel new orders and keep old ones
    /// - co: Cancel oldest, Cancel old orders and keep new ones
    /// - cb: Cancel both, Both old and new orders will be cancelled
    /// </summary>
    [JsonProperty("stp_act"), JsonConverter(typeof(MapConverter))]
    public GateFuturesSelfTradeAction? SelfTradeAction { get; set; }

    /// <summary>
    /// The custom data that the user remarked when amending the order
    /// </summary>
    [JsonProperty("amend_text")]
    public string AmendText { get; set; }

    /// <summary>
    /// Additional information
    /// </summary>
    [JsonProperty("biz_info")]
    public string BusinessInfo { get; set; }

    /// <summary>
    /// Order value
    /// </summary>
    [JsonProperty("order_value")]
    public decimal? OrderValue { get; set; }

    /// <summary>
    /// Trade value
    /// </summary>
    [JsonProperty("trade_value")]
    public decimal? TradeValue { get; set; }

    /// <summary>
    /// The maximum slippage allowed for market orders, based on the latest market price
    /// </summary>
    [JsonProperty("market_order_slip_ratio")]
    public decimal? MarketOrderSlipRatio { get; set; }

    /// <summary>
    /// Update ID returned by futures WebSocket order notifications.
    /// </summary>
    [JsonProperty("update_id")]
    public long? UpdateId { get; set; }

    /// <summary>
    /// Stop-profit trigger price returned by futures WebSocket order notifications.
    /// </summary>
    [JsonProperty("stop_profit_price"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? StopProfitPrice { get; set; }

    /// <summary>
    /// Stop-loss trigger price returned by futures WebSocket order notifications.
    /// </summary>
    [JsonProperty("stop_loss_price"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? StopLossPrice { get; set; }

    /// <summary>
    /// Position margin mode
    /// </summary>
    [JsonProperty("pos_margin_mode"), JsonConverter(typeof(MapConverter))]
    public GateFuturesPositionMarginMode? PositionMarginMode { get; set; }

    /// <summary>
    /// Mode used to control how much order data is returned.
    /// </summary>
    [JsonProperty("action_mode"), JsonConverter(typeof(MapConverter))]
    public GateFuturesActionMode? ActionMode { get; set; }

    /// <summary>
    /// Take-profit trigger price.
    /// </summary>
    [JsonProperty("tpsl_tp_trigger_price"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? TakeProfitTriggerPrice { get; set; }

    /// <summary>
    /// Stop-loss trigger price.
    /// </summary>
    [JsonProperty("tpsl_sl_trigger_price"), JsonConverter(typeof(GateDecimalConverter))]
    public decimal? StopLossTriggerPrice { get; set; }

    /// <summary>
    /// Take-profit BBO price type.
    /// </summary>
    [JsonProperty("tpsl_tp_bbo_type")]
    public string TakeProfitBboType { get; set; }

    /// <summary>
    /// Stop-loss BBO price type.
    /// </summary>
    [JsonProperty("tpsl_sl_bbo_type")]
    public string StopLossBboType { get; set; }
}

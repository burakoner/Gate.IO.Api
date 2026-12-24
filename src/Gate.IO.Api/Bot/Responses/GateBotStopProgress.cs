namespace Gate.IO.Api.Bot;

/// <summary>Independent observations. Missing fields are unverified, not false.</summary>
public record GateBotStopProgress
{
    /// <summary>Trading Finished.</summary>
    [JsonProperty("trading_finished"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? TradingFinished { get; set; }

    /// <summary>Funds Returned.</summary>
    [JsonProperty("funds_returned"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? FundsReturned { get; set; }

    /// <summary>Final refund, excluding principal reductions.</summary>
    [JsonProperty("refund_amount"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? RefundAmount { get; set; }

    /// <summary>Refund Currency.</summary>
    [JsonProperty("refund_currency")]
    public string RefundCurrency { get; set; }

    /// <summary>Never inferred from strategy status or balance.</summary>
    [JsonProperty("account_released"), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? AccountReleased { get; set; }
}

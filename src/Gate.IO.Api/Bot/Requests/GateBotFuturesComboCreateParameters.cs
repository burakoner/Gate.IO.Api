namespace Gate.IO.Api.Bot;

/// <summary>Set exactly one of Period and Threshold.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotFuturesComboCreateParameters
{
    /// <summary>Total initial investment.</summary>
    [JsonProperty("begin_money_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal BeginMoneyAmount { get; set; }

    /// <summary>USDT only.</summary>
    [JsonProperty("begin_money_currency", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string BeginMoneyCurrency { get; set; }

    /// <summary>Two to ten members.</summary>
    [JsonProperty("asset_info", Required = Required.Always)]
    public List<GateBotFuturesComboAsset> AssetInfo { get; set; }

    /// <summary>Portfolio leverage, 1 to 100.</summary>
    [JsonProperty("leverage", Required = Required.Always), JsonConverter(typeof(GateBotIntConverter))]
    public int Leverage { get; set; }

    /// <summary>Supported futures-combo rebalance interval.</summary>
    [JsonProperty("period", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string Period { get; set; }

    /// <summary>Rebalance ratio, 0.01 through 0.50.</summary>
    [JsonProperty("threshold", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Threshold { get; set; }

    /// <summary>Optional product take-profit.</summary>
    [JsonProperty("stop_profit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopProfit { get; set; }

    /// <summary>Optional product stop-loss.</summary>
    [JsonProperty("stop_loss", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLoss { get; set; }
}

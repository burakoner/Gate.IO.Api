namespace Gate.IO.Api.Bot;

/// <summary>Set exactly one of Period and Threshold.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotSmartPositionCreateParameters
{
    /// <summary>Total initial investment.</summary>
    [JsonProperty("begin_money_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal BeginMoneyAmount { get; set; }

    /// <summary>USDT only.</summary>
    [JsonProperty("begin_money_currency", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string BeginMoneyCurrency { get; set; }

    /// <summary>Two to ten members.</summary>
    [JsonProperty("asset_info", Required = Required.Always)]
    public List<GateBotSmartPositionAsset> AssetInfo { get; set; }

    /// <summary>Product interval from 1m to 28d.</summary>
    [JsonProperty("period", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotStringConverter))]
    public string Period { get; set; }

    /// <summary>Positive ratio below one, at most four decimal places.</summary>
    [JsonProperty("threshold", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Threshold { get; set; }

    /// <summary>Optional 0 or 1. Omission leaves the product default unchanged.</summary>
    [JsonProperty("close_flag", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateBotIntConverter))]
    public int? CloseFlag { get; set; }

    /// <summary>Optional base-asset instruction.</summary>
    [JsonProperty("is_use_base", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? IsUseBase { get; set; }

    /// <summary>Optional product take-profit.</summary>
    [JsonProperty("stop_profit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopProfit { get; set; }

    /// <summary>Optional product stop-loss.</summary>
    [JsonProperty("stop_loss", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? StopLoss { get; set; }
}

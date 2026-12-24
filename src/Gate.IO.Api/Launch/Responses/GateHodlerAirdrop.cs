namespace Gate.IO.Api.Launch;

/// <summary>HODLer Airdrop project.</summary>
public record GateHodlerAirdropProject
{
    /// <summary>Product ID, returned as decimal text.</summary>
    [JsonProperty("hodler_id", Required = Required.Always), JsonConverter(typeof(GateLaunchTextIntegerConverter))]
    public long HodlerId { get; set; }

    /// <summary>Project name.</summary>
    [JsonProperty("name", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Name { get; set; }

    /// <summary>Airdrop currency.</summary>
    [JsonProperty("asset", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Asset { get; set; }

    /// <summary>UNDERWAY, PREHEAT or FINISH.</summary>
    [JsonProperty("status", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Status { get; set; }

    /// <summary>Total airdrop amount.</summary>
    [JsonProperty("total_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TotalAmount { get; set; }

    /// <summary>Start time in UTC.</summary>
    [JsonProperty("open_timest", Required = Required.Always), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime OpenTime { get; set; }

    /// <summary>End time in UTC.</summary>
    [JsonProperty("close_timest", Required = Required.Always), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime CloseTime { get; set; }

    /// <summary>Reward per GT. Null if still calculating.</summary>
    [JsonProperty("per_gt_reward_token", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchPendingAmountConverter))]
    public decimal? RewardPerGt { get; set; }

    /// <summary>Participant count.</summary>
    [JsonProperty("user_count", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchTextIntegerConverter))]
    public long? UserCount { get; set; }

    /// <summary>Personal GT limit.</summary>
    [JsonProperty("max_queue_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? MaxQueueAmount { get; set; }
}

/// <summary>Participation acknowledgement, not evidence of distribution.</summary>
public record GateHodlerAirdropOrderResult
{
    /// <summary>Airdrop currencies.</summary>
    [JsonProperty("interest_coin", Required = Required.Always, ItemConverterType = typeof(GateStrictValueConverter))]
    public List<string> InterestCoins { get; set; }
}

/// <summary>Participation record, with pending amounts kept separate from zero.</summary>
public record GateHodlerAirdropOrderRecord
{
    /// <summary>Product ID, returned as decimal text.</summary>
    [JsonProperty("hodler_id", Required = Required.Always), JsonConverter(typeof(GateLaunchTextIntegerConverter))]
    public long HodlerId { get; set; }

    /// <summary>Airdrop currency.</summary>
    [JsonProperty("asset", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Asset { get; set; }

    /// <summary>Effective average GT holding.</summary>
    [JsonProperty("user_gt_avg_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserGtAverageAmount { get; set; }

    /// <summary>Base distribution. Empty when pending.</summary>
    [JsonProperty("receive_amount_base", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchPendingAmountConverter))]
    public decimal? ReceiveAmountBase { get; set; }

    /// <summary>Additional distribution. Empty when pending.</summary>
    [JsonProperty("receive_amount_ext", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchPendingAmountConverter))]
    public decimal? ReceiveAmountExt { get; set; }

    /// <summary>End time in UTC.</summary>
    [JsonProperty("close_timest", Required = Required.Always), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime CloseTime { get; set; }
}

/// <summary>HODLer Airdrop distribution.</summary>
public record GateHodlerAirdropRecord
{
    /// <summary>Product ID, returned as decimal text.</summary>
    [JsonProperty("hodler_id", Required = Required.Always), JsonConverter(typeof(GateLaunchTextIntegerConverter))]
    public long HodlerId { get; set; }

    /// <summary>Airdrop currency.</summary>
    [JsonProperty("asset", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Asset { get; set; }

    /// <summary>Base distribution. Empty when pending.</summary>
    [JsonProperty("receive_amount_base", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchPendingAmountConverter))]
    public decimal? ReceiveAmountBase { get; set; }

    /// <summary>Additional distribution. Empty when pending.</summary>
    [JsonProperty("receive_amount_ext", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchPendingAmountConverter))]
    public decimal? ReceiveAmountExt { get; set; }

    /// <summary>UTC, or null if not distributed.</summary>
    [JsonIgnore]
    public DateTime? DeliveryTime { get; set; }

    // Gate requires the key even when the value is an empty string.
    [JsonProperty("delivery_timest", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    private string DeliveryTimeText
    {
        get => DeliveryTime.HasValue ? GateLaunchUtcTextConverter.FormatUtc(DeliveryTime.Value) : "";
        set => DeliveryTime = value == "" ? null : GateLaunchUtcTextConverter.ParseUtc(value);
    }

    /// <summary>0 not exchanged; 1 exchanged for GT.</summary>
    [JsonProperty("exchange", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Exchange { get; set; }
}

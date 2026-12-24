namespace Gate.IO.Api.Launch;

/// <summary>CandyDrop activity, without assumed eligibility.</summary>
public record GateCandyDropActivity
{
    /// <summary>Activity ID.</summary>
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public long? Id { get; set; }

    /// <summary>Project currency.</summary>
    [JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>Total reward pool.</summary>
    [JsonProperty("total_rewards", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TotalRewards { get; set; }

    /// <summary>UTC start.</summary>
    [JsonProperty("start_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? StartTime { get; set; }

    /// <summary>UTC end.</summary>
    [JsonProperty("end_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? EndTime { get; set; }

    /// <summary>Task types.</summary>
    [JsonProperty("rule_name", NullValueHandling = NullValueHandling.Ignore, ItemConverterType = typeof(GateStrictValueConverter))]
    public List<string> RuleNames { get; set; }

    /// <summary>Participant count.</summary>
    [JsonProperty("participants", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public long? Participants { get; set; }

    /// <summary>Maximum reward per user.</summary>
    [JsonProperty("user_max_rewards", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? UserMaxRewards { get; set; }
}

/// <summary>Public CandyDrop rules.</summary>
public record GateCandyDropActivityRules
{
    /// <summary>Project currency.</summary>
    [JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>Total reward pool.</summary>
    [JsonProperty("total_rewards", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TotalRewards { get; set; }

    /// <summary>UTC start.</summary>
    [JsonProperty("start_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? StartTime { get; set; }

    /// <summary>UTC end.</summary>
    [JsonProperty("end_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? EndTime { get; set; }

    /// <summary>Prize pools.</summary>
    [JsonProperty("prize_pools", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateCandyDropPrizePool> PrizePools { get; set; }
}

/// <summary>CandyDrop pool terms.</summary>
public record GateCandyDropPrizePool
{
    /// <summary>Prize pool type.</summary>
    [JsonProperty("prize_pool_type", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public int? PrizePoolType { get; set; }

    /// <summary>Total prize amount.</summary>
    [JsonProperty("prize_all", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PrizeAll { get; set; }

    /// <summary>Maximum per participant.</summary>
    [JsonProperty("prize_limit", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? PrizeLimit { get; set; }

    /// <summary>Available tasks.</summary>
    [JsonProperty("tasks", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateCandyDropTask> Tasks { get; set; }
}

/// <summary>Task terms.</summary>
public record GateCandyDropTask
{
    /// <summary>Task name.</summary>
    [JsonProperty("task_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TaskName { get; set; }

    /// <summary>Task subtitle.</summary>
    [JsonProperty("task_desc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TaskDescription { get; set; }

    /// <summary>Exclusive task label or dash.</summary>
    [JsonProperty("exclusive_label", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string ExclusiveLabel { get; set; }
}

/// <summary>Signed progress for a registered activity.</summary>
public record GateCandyDropTaskProgress
{
    /// <summary>Project currency.</summary>
    [JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>Total reward pool.</summary>
    [JsonProperty("total_rewards", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? TotalRewards { get; set; }

    /// <summary>UTC start.</summary>
    [JsonProperty("start_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? StartTime { get; set; }

    /// <summary>UTC end.</summary>
    [JsonProperty("end_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? EndTime { get; set; }

    /// <summary>Progress per assigned task.</summary>
    [JsonProperty("tasks", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateCandyDropTaskProgressItem> Tasks { get; set; }
}

/// <summary>Task completion data.</summary>
public record GateCandyDropTaskProgressItem
{
    /// <summary>Task name.</summary>
    [JsonProperty("task_name", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TaskName { get; set; }

    /// <summary>Task subtitle.</summary>
    [JsonProperty("task_desc", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string TaskDescription { get; set; }

    /// <summary>Task-specific progress text; no common unit.</summary>
    [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Value { get; set; }
}

/// <summary>CandyDrop registration and draw status.</summary>
public record GateCandyDropParticipationRecord
{
    /// <summary>Activity ID.</summary>
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public long? Id { get; set; }

    /// <summary>Project currency.</summary>
    [JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>ongoing, awaiting_draw, won or not_win.</summary>
    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Status { get; set; }

    /// <summary>UTC registration time.</summary>
    [JsonProperty("register_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? RegisterTime { get; set; }
}

/// <summary>Distribution record; no automatic conversion is requested.</summary>
public record GateCandyDropAirdropRecord
{
    /// <summary>Project currency.</summary>
    [JsonProperty("currency", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>UTC distribution time.</summary>
    [JsonProperty("airdrop_time", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateLaunchUtcTextConverter))]
    public DateTime? AirdropTime { get; set; }

    /// <summary>Distributed rewards.</summary>
    [JsonProperty("rewards", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Rewards { get; set; }

    /// <summary>Amount converted automatically.</summary>
    [JsonProperty("convert_amount", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? ConvertAmount { get; set; }
}

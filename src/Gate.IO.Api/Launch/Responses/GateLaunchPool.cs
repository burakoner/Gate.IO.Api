namespace Gate.IO.Api.Launch;

/// <summary>LaunchPool project and available staking pools.</summary>
public record GateLaunchPoolProject
{
    /// <summary>Project ID.</summary>
    [JsonProperty("pid", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public long ProjectId { get; set; }

    /// <summary>Project name.</summary>
    [JsonProperty("name", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string Name { get; set; }

    /// <summary>Total rewards.</summary>
    [JsonProperty("total_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TotalAmount { get; set; }

    /// <summary>UTC start.</summary>
    [JsonProperty("start_timest", Required = Required.Always), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime StartTime { get; set; }

    /// <summary>UTC end.</summary>
    [JsonProperty("end_timest", Required = Required.Always), JsonConverter(typeof(GateUnixSecondsConverter))]
    public DateTime EndTime { get; set; }

    /// <summary>Staking period in days.</summary>
    [JsonProperty("days", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public int Days { get; set; }

    /// <summary>1 ongoing, 2 warming up, 3 ended.</summary>
    [JsonProperty("project_state", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public int ProjectState { get; set; }

    /// <summary>Pools grouped by staking currency.</summary>
    [JsonProperty("reward_pools", Required = Required.Always)]
    public List<GateLaunchPoolRewardPool> RewardPools { get; set; }
}

/// <summary>A staking currency and its current limits.</summary>
public record GateLaunchPoolRewardPool
{
    /// <summary>Reward pool ID.</summary>
    [JsonProperty("rid", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public long RewardPoolId { get; set; }

    /// <summary>Staking currency.</summary>
    [JsonProperty("coin", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string Coin { get; set; }

    /// <summary>Estimated APR, not a guaranteed yield.</summary>
    [JsonProperty("rate_year", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal RateYear { get; set; }

    /// <summary>Total staked amount.</summary>
    [JsonProperty("already_buy_total_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal TotalStakedAmount { get; set; }

    /// <summary>Individual maximum stake.</summary>
    [JsonProperty("personal_max_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PersonalMaxAmount { get; set; }

    /// <summary>Individual minimum stake.</summary>
    [JsonProperty("personal_min_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal PersonalMinAmount { get; set; }

    /// <summary>Participation requirements.</summary>
    [JsonProperty("transaction_config", NullValueHandling = NullValueHandling.Ignore)]
    public List<GateLaunchPoolRequirement> TransactionConfig { get; set; }
}

/// <summary>Trading amount and pledge limit reported by Gate.</summary>
public record GateLaunchPoolRequirement
{
    /// <summary>Trading amount requirement.</summary>
    [JsonProperty("transaction_amount", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? TransactionAmount { get; set; }

    /// <summary>Pledge limit.</summary>
    [JsonProperty("mortgage_limit", NullValueHandling = NullValueHandling.Ignore)]
    public decimal? MortgageLimit { get; set; }
}

/// <summary>A recorded stake, not a reward payment.</summary>
public record GateLaunchPoolOrderResult
{
    /// <summary>Order ID.</summary>
    [JsonProperty("flow_id", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public long FlowId { get; set; }
}

/// <summary>Stake or redemption record.</summary>
public record GateLaunchPoolPledgeRecord
{
    /// <summary>Creation date as returned; no time zone specified.</summary>
    [JsonProperty("create_timest", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string CreateTime { get; set; }

    /// <summary>Reward currency.</summary>
    [JsonProperty("reward_coin", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string RewardCoin { get; set; }

    /// <summary>Staking currency.</summary>
    [JsonProperty("coin", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string Coin { get; set; }

    /// <summary>1 stake, 2 redeem.</summary>
    [JsonProperty("type", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public int Type { get; set; }

    /// <summary>Operation amount.</summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }

    /// <summary>Record ID.</summary>
    [JsonProperty("id", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public long Id { get; set; }
}

/// <summary>LaunchPool reward distribution.</summary>
public record GateLaunchPoolRewardRecord
{
    /// <summary>Reward date as returned.</summary>
    [JsonProperty("reward_timest", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string RewardTime { get; set; }

    /// <summary>Reward currency.</summary>
    [JsonProperty("coin", Required = Required.Always), JsonConverter(typeof(GateLaunchValueConverter))]
    public string Coin { get; set; }

    /// <summary>Active stake.</summary>
    [JsonProperty("valid_mortgage_amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal ValidMortgageAmount { get; set; }

    /// <summary>Base reward.</summary>
    [JsonProperty("amount_base", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal AmountBase { get; set; }

    /// <summary>Bonus reward.</summary>
    [JsonProperty("amount_ext", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal AmountExt { get; set; }
}

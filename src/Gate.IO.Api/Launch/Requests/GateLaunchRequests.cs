namespace Gate.IO.Api.Launch;

/// <summary>Stake an explicit amount in one LaunchPool pool.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateLaunchPoolOrderRequest
{
    /// <summary>Project ID.</summary>
    [JsonProperty("pid", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long ProjectId { get; set; }

    /// <summary>Reward pool ID.</summary>
    [JsonProperty("rid", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long RewardPoolId { get; set; }

    /// <summary>Explicit amount in the pool currency.</summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }
}

/// <summary>Redeem an explicit stake amount.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateLaunchPoolRedeemRequest
{
    /// <summary>Project ID.</summary>
    [JsonProperty("pid", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long ProjectId { get; set; }

    /// <summary>Reward pool ID.</summary>
    [JsonProperty("rid", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long RewardPoolId { get; set; }

    /// <summary>Explicit amount in the pool currency.</summary>
    [JsonProperty("amount", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Amount { get; set; }
}

/// <summary>Join one HODLer Airdrop event.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateHodlerAirdropOrderRequest
{
    /// <summary>Activity ID.</summary>
    [JsonProperty("hodler_id", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public long HodlerId { get; set; }
}

/// <summary>Register for an event by currency and optional activity ID.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public sealed record GateCandyDropRegisterRequest
{
    /// <summary>Required project currency.</summary>
    [JsonProperty("currency", Required = Required.Always), JsonConverter(typeof(GateStrictValueConverter))]
    public string Currency { get; set; }

    /// <summary>Optional additional identifier.</summary>
    [JsonProperty("activity_id", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateStrictValueConverter))]
    public long? ActivityId { get; set; }
}

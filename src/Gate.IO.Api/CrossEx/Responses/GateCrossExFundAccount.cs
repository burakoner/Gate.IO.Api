namespace Gate.IO.Api.CrossEx;

/// <summary>Prediction market fund account.</summary>
public record GateCrossExFundAccount
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Reported balances.</summary>
    [JsonProperty("assets")]
    public List<GateCrossExFundAsset> Assets { get; set; }

    /// <summary>Create time in Unix milliseconds.</summary>
    [JsonProperty("create_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? CreateTime { get; set; }

    /// <summary>Update time in Unix milliseconds.</summary>
    [JsonProperty("update_time"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UpdateTime { get; set; }
}

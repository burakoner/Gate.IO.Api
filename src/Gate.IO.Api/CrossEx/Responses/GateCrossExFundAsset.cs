namespace Gate.IO.Api.CrossEx;

/// <summary>Balance in the prediction market account.</summary>
public record GateCrossExFundAsset
{
    /// <summary>User ID.</summary>
    [JsonProperty("user_id"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? UserId { get; set; }

    /// <summary>Coin.</summary>
    [JsonProperty("coin"), JsonConverter(typeof(GateCrossExActionValueConverter))]
    public string Coin { get; set; }

    /// <summary>Available balance.</summary>
    [JsonProperty("available_balance"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? AvailableBalance { get; set; }

    /// <summary>Balance.</summary>
    [JsonProperty("balance"), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal? Balance { get; set; }
}

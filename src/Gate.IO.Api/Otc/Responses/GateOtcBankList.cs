namespace Gate.IO.Api.Otc;

/// <summary>Matching bank cards and any quota information returned by Gate.</summary>
public record GateOtcBankList
{
    /// <summary>Matching bank cards.</summary>
    [JsonProperty("lists", Required = Required.Always)]
    public List<GateOtcBankAccount> Lists { get; set; } = [];

    /// <summary>Bank quota of the original account owner.</summary>
    [JsonProperty("quota")]
    public GateOtcBankQuota Quota { get; set; }

    /// <summary>Current matching bank count.</summary>
    [JsonProperty("total_count")]
    public int? TotalCount { get; set; }
}

/// <summary>Server-defined bank capacity and usage.</summary>
public record GateOtcBankQuota
{
    /// <summary>Owner uid.</summary>
    [JsonProperty("owner_uid"), JsonConverter(typeof(GateFuturesOrderIdConverter))]
    public long? OwnerUserId { get; set; }

    /// <summary>Total limit.</summary>
    [JsonProperty("total_limit")]
    public int? TotalLimit { get; set; }

    /// <summary>Total occupied count.</summary>
    [JsonProperty("total_occupied_count")]
    public int? TotalOccupiedCount { get; set; }

    /// <summary>Active limit.</summary>
    [JsonProperty("active_limit")]
    public int? ActiveLimit { get; set; }

    /// <summary>Active count.</summary>
    [JsonProperty("active_count")]
    public int? ActiveCount { get; set; }

    /// <summary>Total remaining.</summary>
    [JsonProperty("total_remaining")]
    public int? TotalRemaining { get; set; }

    /// <summary>Active remaining.</summary>
    [JsonProperty("active_remaining")]
    public int? ActiveRemaining { get; set; }
}

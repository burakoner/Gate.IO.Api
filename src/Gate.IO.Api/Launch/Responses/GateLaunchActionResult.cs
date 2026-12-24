namespace Gate.IO.Api.Launch;

/// <summary>Redemption or registration acknowledgement. The client requires explicit true.</summary>
public record GateLaunchActionResult
{
    /// <summary>Reported success, never inferred from HTTP status.</summary>
    [JsonProperty("success", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(GateInstructionBooleanConverter))]
    public bool? Success { get; set; }
}

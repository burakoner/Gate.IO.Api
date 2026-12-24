namespace Gate.IO.Api.Bot;

/// <summary>One portfolio member.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotSmartPositionAsset
{
    /// <summary>Asset symbol.</summary>
    [JsonProperty("asset", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string Asset { get; set; }

    /// <summary>Weight in hundredths. All members must sum to one.</summary>
    [JsonProperty("rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Rate { get; set; }
}

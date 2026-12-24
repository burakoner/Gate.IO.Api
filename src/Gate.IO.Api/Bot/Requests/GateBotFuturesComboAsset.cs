namespace Gate.IO.Api.Bot;

/// <summary>One portfolio member.</summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotFuturesComboAsset
{
    /// <summary>Contract market.</summary>
    [JsonProperty("market", Required = Required.Always), JsonConverter(typeof(GateBotStringConverter))]
    public string Market { get; set; }

    /// <summary>Explicit buy or sell.</summary>
    [JsonProperty("side", Required = Required.Always), JsonConverter(typeof(GateBotEnumConverter<GateBotFuturesComboSide>))]
    public GateBotFuturesComboSide Side { get; set; }

    /// <summary>Weight in hundredths. All members must sum to one.</summary>
    [JsonProperty("rate", Required = Required.Always), JsonConverter(typeof(GateFuturesOrderDecimalStringConverter))]
    public decimal Rate { get; set; }
}

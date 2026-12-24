namespace Gate.IO.Api.Bot;

/// <summary>
/// Futures grid creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
[JsonConverter(typeof(GateSavedInstructionConverter))]
public record GateBotFuturesGridCreateParameters : GateBotMarginGridCreateParameters
{
}

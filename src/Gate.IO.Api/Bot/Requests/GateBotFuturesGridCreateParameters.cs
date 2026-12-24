namespace Gate.IO.Api.Bot;

/// <summary>
/// Futures grid creation parameters
/// </summary>
[JsonObject(MissingMemberHandling = MissingMemberHandling.Error)]
public record GateBotFuturesGridCreateParameters : GateBotMarginGridCreateParameters
{
}

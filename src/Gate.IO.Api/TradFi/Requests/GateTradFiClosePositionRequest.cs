namespace Gate.IO.Api.TradFi;

/// <summary>
/// TradFi close-position request
/// </summary>
public record GateTradFiClosePositionRequest
{
    /// <summary>
    /// 1 = partial close, 2 = full close.
    /// </summary>
    public int CloseType { get; set; }
    /// <summary>
    /// Required for partial close. Gate ignores this volume for full close.
    /// </summary>
    public decimal? CloseVolume { get; set; }
}

namespace Gate.IO.Api.Bot;

/// <summary>Direction of a futures portfolio member.</summary>
public enum GateBotFuturesComboSide : byte
{
    /// <summary>buy</summary>
    [Map("buy")]
    Buy = 1,

    /// <summary>sell</summary>
    [Map("sell")]
    Sell = 2,
}

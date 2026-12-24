namespace Gate.IO.Api.Bot;

/// <summary>Trigger source for a fixed contract martingale stop.</summary>
public enum GateBotStopLossPriceType : byte
{
    /// <summary>last</summary>
    [Map("last")]
    Last = 1,

    /// <summary>index</summary>
    [Map("index")]
    Index = 2,

    /// <summary>mark</summary>
    [Map("mark")]
    Mark = 3,
}

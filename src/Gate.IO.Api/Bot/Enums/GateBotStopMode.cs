namespace Gate.IO.Api.Bot;

/// <summary>Explicit smart-position exit instruction.</summary>
public enum GateBotStopMode : byte
{
    /// <summary>market</summary>
    [Map("market")]
    Market = 1,

    /// <summary>limit</summary>
    [Map("limit")]
    Limit = 2,

    /// <summary>no_close</summary>
    [Map("no_close")]
    NoClose = 3,
}

namespace Gate.IO.Api.Launch;

/// <summary>LaunchPool project filter, distinct from a returned project state.</summary>
public enum GateLaunchPoolStatus
{
    /// <summary>All.</summary>
    All = 0,
    /// <summary>Ongoing.</summary>
    Ongoing = 1,
    /// <summary>Warming Up.</summary>
    WarmingUp = 2,
    /// <summary>Ended.</summary>
    Ended = 3,
    /// <summary>Ongoing And Warming Up.</summary>
    OngoingAndWarmingUp = 4,
}

/// <summary>Sort by maximum APR.</summary>
public enum GateLaunchPoolSort
{
    /// <summary>Descending.</summary>
    Descending = 1,
    /// <summary>Ascending.</summary>
    Ascending = 2,
}

/// <summary>Select stake or redemption records.</summary>
public enum GateLaunchPoolPledgeType
{
    /// <summary>Stake.</summary>
    Stake = 1,
    /// <summary>Redeem.</summary>
    Redeem = 2,
}

/// <summary>Public HODLer project filter. Active includes ongoing and preheating.</summary>
public enum GateHodlerAirdropStatus
{
    /// <summary>Active.</summary>
    [Map("ACTIVE")]
    Active = 1,
    /// <summary>Underway.</summary>
    [Map("UNDERWAY")]
    Underway = 2,
    /// <summary>Preheat.</summary>
    [Map("PREHEAT")]
    Preheat = 3,
    /// <summary>Finish.</summary>
    [Map("FINISH")]
    Finish = 4,
}

/// <summary>Public activity status.</summary>
public enum GateCandyDropActivityStatus
{
    /// <summary>Ongoing.</summary>
    [Map("ongoing")]
    Ongoing = 1,
    /// <summary>Upcoming.</summary>
    [Map("upcoming")]
    Upcoming = 2,
    /// <summary>Ended.</summary>
    [Map("ended")]
    Ended = 3,
}

/// <summary>Registration filter.</summary>
public enum GateCandyDropRegistrationStatus
{
    /// <summary>Registered.</summary>
    [Map("registered")]
    Registered = 1,
    /// <summary>Unregistered.</summary>
    [Map("unregistered")]
    Unregistered = 2,
}

/// <summary>User participation status.</summary>
public enum GateCandyDropParticipationStatus
{
    /// <summary>Ongoing.</summary>
    [Map("ongoing")]
    Ongoing = 1,
    /// <summary>Awaiting Draw.</summary>
    [Map("awaiting_draw")]
    AwaitingDraw = 2,
    /// <summary>Won.</summary>
    [Map("won")]
    Won = 3,
    /// <summary>Not Won.</summary>
    [Map("not_win")]
    NotWon = 4,
}

/// <summary>CandyDrop task category.</summary>
public enum GateCandyDropRule
{
    /// <summary>Spot.</summary>
    [Map("spot")]
    Spot = 1,
    /// <summary>Futures.</summary>
    [Map("futures")]
    Futures = 2,
    /// <summary>Deposit.</summary>
    [Map("deposit")]
    Deposit = 3,
    /// <summary>Invite.</summary>
    [Map("invite")]
    Invite = 4,
    /// <summary>Trading Bot.</summary>
    [Map("trading_bot")]
    TradingBot = 5,
    /// <summary>Simple Earn.</summary>
    [Map("simple_earn")]
    SimpleEarn = 6,
    /// <summary>First Deposit.</summary>
    [Map("first_deposit")]
    FirstDeposit = 7,
    /// <summary>Alpha.</summary>
    [Map("alpha")]
    Alpha = 8,
    /// <summary>Flash Swap.</summary>
    [Map("flash_swap")]
    FlashSwap = 9,
    /// <summary>Trad Fi.</summary>
    [Map("tradfi")]
    TradFi = 10,
    /// <summary>Etf.</summary>
    [Map("etf")]
    Etf = 11,
}

namespace Gate.IO.Api.StockOptions;

/// <summary>Option right.</summary>
public enum GateStockOptionType
{
    /// <summary>Call.</summary>
    [Map("call")]
    Call = 1,
    /// <summary>Put.</summary>
    [Map("put")]
    Put = 2,
    /// <summary>Both types, for chain queries only.</summary>
    [Map("all")]
    All = 3,
}

/// <summary>Explicit price instruction.</summary>
public enum GateStockOptionOrderType
{
    /// <summary>Limit.</summary>
    [Map("limit")]
    Limit = 1,
    /// <summary>Market.</summary>
    [Map("market")]
    Market = 2,
}

/// <summary>Day only for market and closing orders.</summary>
public enum GateStockOptionTimeInForce
{
    /// <summary>Day.</summary>
    [Map("day")]
    Day = 1,
    /// <summary>Good Till Canceled.</summary>
    [Map("gtc")]
    GoodTillCanceled = 2,
}

/// <summary>Position valuation price.</summary>
public enum GateStockOptionPnlPriceType
{
    /// <summary>Latest.</summary>
    [Map("latest")]
    Latest = 1,
    /// <summary>Mark.</summary>
    [Map("mark")]
    Mark = 2,
}

/// <summary>Gate stock option order side.</summary>
public enum GateStockOptionOrderSide
{
    /// <summary>Sell.</summary>
    Sell = 1,
    /// <summary>Buy.</summary>
    Buy = 2,
}

/// <summary>Order status, not the state of a cancellation request.</summary>
public enum GateStockOptionOrderStatus
{
    /// <summary>New.</summary>
    New = 1,
    /// <summary>Partially Filled.</summary>
    PartiallyFilled = 2,
    /// <summary>Filled.</summary>
    Filled = 3,
    /// <summary>Canceled.</summary>
    Canceled = 4,
    /// <summary>Rejected.</summary>
    Rejected = 5,
}

/// <summary>Contract trading permissions.</summary>
public enum GateStockOptionTradeMode
{
    /// <summary>Disabled.</summary>
    Disabled = 0,
    /// <summary>Buy And Sell.</summary>
    BuyAndSell = 4,
}

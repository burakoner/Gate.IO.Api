namespace Gate.IO.Api.CrossEx;

/// <summary>Outcome corresponding to yes_outcome or no_outcome in the market rules.</summary>
public enum GateCrossExPredictionOutcome
{
    /// <summary>The YES outcome.</summary>
    [Map("YES")]
    Yes = 1,
    /// <summary>The NO outcome.</summary>
    [Map("NO")]
    No = 2,
}

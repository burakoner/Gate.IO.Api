namespace Gate.IO.Api.CrossEx;

/// <summary>Transfer history status filter.</summary>
public enum GateCrossExTransferStatus
{
    /// <summary>In progress.</summary>
    [Map("PENDING")]
    Pending = 1,
    /// <summary>Completed.</summary>
    [Map("SUCCESS")]
    Success = 2,
    /// <summary>Failed.</summary>
    [Map("FAIL")]
    Fail = 3,
}

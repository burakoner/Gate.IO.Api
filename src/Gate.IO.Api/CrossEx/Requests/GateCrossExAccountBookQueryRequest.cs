namespace Gate.IO.Api.CrossEx;

/// <summary>
/// CrossEx trading or prediction fund account book query. Dates are sent as Unix milliseconds.
/// </summary>
public record GateCrossExAccountBookQueryRequest
{
    /// <summary>
    /// Page number. Prediction fund pages start at one.
    /// </summary>
    public int? Page { get; set; }

    /// <summary>
    /// Records per page. The trading account book allows at most 1000.
    /// </summary>
    public int? Limit { get; set; }

    /// <summary>
    /// Currency
    /// </summary>
    public string Coin { get; set; }

    /// <summary>
    /// Trading account entry type. Supported values are TRANSACTION, TRADING_FEE, FUNDING_FEE, LIQUIDATION_FEE, TRANSFER_IN,
    /// TRANSFER_OUT, BANKRUPT_COMPENSATION, AUTO_REPAY, INTEREST_ISOLATED, ACCOUNT_MODE_CHANGE, KRAKEN_CONVERSION,
    /// SECURITY_DIVIDEND, SECURITY_CORPORATE_ACTION, and OTHER.
    /// The prediction fund ledger documents only TRANSFER_IN, TRANSFER_OUT, TRANSACTION, TRADING_FEE and OTHER.
    /// </summary>
    public string StatementType { get; set; }

    /// <summary>
    /// Start time
    /// </summary>
    public DateTime? From { get; set; }

    /// <summary>
    /// End time
    /// </summary>
    public DateTime? To { get; set; }
}

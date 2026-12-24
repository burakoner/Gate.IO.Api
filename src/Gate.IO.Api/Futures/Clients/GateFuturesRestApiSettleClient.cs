using System.Diagnostics.Contracts;
using System.Threading;

namespace Gate.IO.Api.Futures;

/// <summary>
/// Gate.IO Futures Perpetual Settlement REST API Client
/// DateTime query filters normalize Local instants to UTC; Unspecified retains the legacy UTC interpretation.
/// Existing Unix-second overloads and second rounding are unchanged. Prefer explicit UTC inputs.
/// </summary>
public class GateFuturesRestApiSettleClient
{
    internal GateFuturesSettlement Settlement { get; }
    internal GateFuturesRestApiClient _ { get; }

    internal GateFuturesRestApiSettleClient(GateFuturesRestApiClient main, GateFuturesSettlement settle)
    {
        _ = main;
        Settlement = settle;
    }

    /// <summary>
    /// List all futures contracts
    /// </summary>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesContract>>> GetContractsAsync(int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetContractsAsync(Settlement, limit, offset, ct);

    /// <summary>List all contracts including delisted contracts. This does not change GetContractsAsync semantics.</summary>
    public Task<RestCallResult<List<GateFuturesContract>>> GetAllContractsAsync(int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetAllContractsAsync(Settlement, limit, offset, ct);

    /// <summary>
    /// Get a single contract
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesContract>> GetContractAsync(string contract, CancellationToken ct = default)
        => _.GetContractAsync(Settlement, contract, ct);

    /// <summary>
    /// List current market-level ADL risk states for all contracts in this settlement currency.
    /// Public GET /futures/{settle}/adl_risk_states has no query filters and requires no authentication.
    /// This is not the current user's position ADL ranking or ADL execution history.
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>The returned settlement currency and contract-to-state mapping, including calculation times in Unix milliseconds.</returns>
    public Task<RestCallResult<GateFuturesAdlRiskStates>> GetAdlRiskStatesAsync(CancellationToken ct = default)
        => _.GetAdlRiskStatesAsync(Settlement, ct);

    /// <summary>
    /// Futures order book
    /// Bids will be sorted by price from high to low, while asks sorted reversely
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Order depth. 0 means no aggregation is applied. default to 0</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="withId">Whether the order book update ID will be returned. This ID increases by 1 on every order book update</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrderBook>> GetOrderBookAsync(string contract, decimal interval = 0.0m, int limit = 10, bool withId = true, CancellationToken ct = default)
        => _.GetOrderBookAsync(Settlement, contract, interval, limit, withId, ct);

    /// <summary>Public RPI depth. Omit optional filters to use the exchange defaults.</summary>
    public Task<RestCallResult<GateFuturesOrderBook>> GetRpiOrderBookAsync(string contract, decimal? interval = null, int? limit = null, bool? withId = null, CancellationToken ct = default)
        => _.GetRpiOrderBookAsync(Settlement, contract, interval, limit, withId, ct);

    /// <summary>
    /// Futures trading history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="lastId">Specify the starting point for this list based on a previously retrieved id</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrade>>> GetTradesAsync(string contract, DateTime from, DateTime to, int limit = 100, int offset = 0, long? lastId = null, CancellationToken ct = default)
        => _.GetTradesAsync(Settlement, contract, from, to, limit, offset, lastId, ct);

    /// <summary>
    /// Futures trading history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="lastId">Specify the starting point for this list based on a previously retrieved id</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrade>>> GetTradesAsync(string contract, long? from = null, long? to = null, int limit = 100, int offset = 0, long? lastId = null, CancellationToken ct = default)
        => _.GetTradesAsync(Settlement, contract, from, to, limit, offset, lastId, ct);

    /// <summary>
    /// Futures trading history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrade>>> GetTradesAsync(GateFuturesTradeQueryRequest request, CancellationToken ct = default)
        => _.GetTradesAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, request.Offset ?? 0, request.LastId, ct, request.RequestMicroseconds);

    /// <summary>Get trading-price candlesticks (without a mark_ or index_ prefix).</summary>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, long? from = null, long? to = null, int limit = 100, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "", contract, interval, from, to, limit, ct);

    /// <summary>Get trading-price candlesticks with timezone and optional range filters.</summary>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetCandlesticksAsync(GateFuturesCandlestickQueryRequest request, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "", request.Contract, request.Interval, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, ct, request.Timezone);

    /// <summary>
    /// Get futures candlesticks
    /// Return specified contract candlesticks. If prefix contract with mark_, the contract's mark price candlesticks are returned; if prefix with index_, index price candlesticks will be returned.
    /// Maximum of 2000 points are returned in one query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points. Note that 1w means natual week(Mon-Sun), while 7d means every 7d since unix 0. Note that 30d means 1 natual month, not 30 days</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetMarkPriceCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, DateTime from, DateTime to, int limit = 100, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "mark_", contract, interval, from, to, limit, ct);

    /// <summary>
    /// Get futures candlesticks
    /// Return specified contract candlesticks. If prefix contract with mark_, the contract's mark price candlesticks are returned; if prefix with index_, index price candlesticks will be returned.
    /// Maximum of 2000 points are returned in one query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points. Note that 1w means natual week(Mon-Sun), while 7d means every 7d since unix 0. Note that 30d means 1 natual month, not 30 days</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetMarkPriceCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, long? from = null, long? to = null, int limit = 100, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "mark_", contract, interval, from, to, limit, ct);

    /// <summary>
    /// Get futures mark price candlesticks
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetMarkPriceCandlesticksAsync(GateFuturesCandlestickQueryRequest request, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "mark_", request.Contract, request.Interval, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, ct, request.Timezone);

    /// <summary>
    /// Get futures candlesticks
    /// Return specified contract candlesticks. If prefix contract with mark_, the contract's mark price candlesticks are returned; if prefix with index_, index price candlesticks will be returned.
    /// Maximum of 2000 points are returned in one query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points. Note that 1w means natual week(Mon-Sun), while 7d means every 7d since unix 0. Note that 30d means 1 natual month, not 30 days</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetIndexPriceCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, DateTime from, DateTime to, int limit = 100, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "index_", contract, interval, from, to, limit, ct);

    /// <summary>
    /// Get futures candlesticks
    /// Return specified contract candlesticks. If prefix contract with mark_, the contract's mark price candlesticks are returned; if prefix with index_, index price candlesticks will be returned.
    /// Maximum of 2000 points are returned in one query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points. Note that 1w means natual week(Mon-Sun), while 7d means every 7d since unix 0. Note that 30d means 1 natual month, not 30 days</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetIndexPriceCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, long? from = null, long? to = null, int limit = 100, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "index_", contract, interval, from, to, limit, ct);

    /// <summary>
    /// Get futures index price candlesticks
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestick>>> GetIndexPriceCandlesticksAsync(GateFuturesCandlestickQueryRequest request, CancellationToken ct = default)
        => _.GetCandlesticksAsync(Settlement, "index_", request.Contract, request.Interval, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, ct, request.Timezone);

    /// <summary>
    /// Premium Index K-Line
    /// Maximum of 1000 points can be returned in a query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestickPremium>>> GetPremiumIndexCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, DateTime from, DateTime to, int limit = 100, CancellationToken ct = default)
        => _.GetPremiumIndexCandlesticksAsync(Settlement, contract, interval, from, to, limit, ct);

    /// <summary>
    /// Premium Index K-Line
    /// Maximum of 1000 points can be returned in a query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval time between data points</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestickPremium>>> GetPremiumIndexCandlesticksAsync(string contract, GateFuturesCandlestickInterval interval, long? from = null, long? to = null, int limit = 100, CancellationToken ct = default)
        => _.GetPremiumIndexCandlesticksAsync(Settlement, contract, interval, from, to, limit, ct);

    /// <summary>
    /// Premium Index K-Line
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesCandlestickPremium>>> GetPremiumIndexCandlesticksAsync(GateFuturesCandlestickQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Timezone != null) throw new ArgumentException("premium_index does not support timezone", nameof(request));
        return _.GetPremiumIndexCandlesticksAsync(Settlement, request.Contract, request.Interval, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, ct);
    }

    /// <summary>
    /// List futures tickers
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTicker>>> GetTickersAsync(string contract = null, CancellationToken ct = default)
        => _.GetTickersAsync(Settlement, contract, ct);

    /// <summary>
    /// Funding rate history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesFundingRate>>> GetFundingRateHistoryAsync(string contract, DateTime from, DateTime to, int limit = 100, CancellationToken ct = default)
        => _.GetFundingRateHistoryAsync(Settlement, contract, from, to, limit, ct);

    /// <summary>
    /// Futures insurance balance history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesFundingRate>>> GetFundingRateHistoryAsync(string contract, long? from = null, long? to = null, int limit = 100, CancellationToken ct = default)
        => _.GetFundingRateHistoryAsync(Settlement, contract, from, to, limit, ct);

    /// <summary>
    /// Funding rate history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesFundingRate>>> GetFundingRateHistoryAsync(GateFuturesFundingRateQueryRequest request, CancellationToken ct = default)
        => _.GetFundingRateHistoryAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, ct);

    /// <summary>
    /// Batch Query Historical Funding Rate Data for Perpetual Contracts
    /// </summary>
    /// <param name="contracts">Futures contracts</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBatchFundingRate>>> GetBatchFundingRateHistoryAsync(IEnumerable<string> contracts, CancellationToken ct = default)
        => _.GetBatchFundingRateHistoryAsync(Settlement, new GateFuturesBatchFundingRateRequest { Contracts = contracts.ToList() }, ct);

    /// <summary>
    /// Batch Query Historical Funding Rate Data for Perpetual Contracts
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBatchFundingRate>>> GetBatchFundingRateHistoryAsync(GateFuturesBatchFundingRateRequest request, CancellationToken ct = default)
        => _.GetBatchFundingRateHistoryAsync(Settlement, request, ct);

    /// <summary>
    /// Futures insurance balance history
    /// </summary>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesInsuranceBalance>>> GetInsuranceHistoryAsync(int limit = 100, CancellationToken ct = default)
        => _.GetInsuranceHistoryAsync(Settlement, limit, ct);

    /// <summary>
    /// Futures stats
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesStats>>> GetStatsAsync(string contract, GateFuturesStatsInterval interval, DateTime from, int limit = 100, CancellationToken ct = default)
        => _.GetStatsAsync(Settlement, contract, interval, from, limit, ct);

    /// <summary>
    /// Futures stats
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="interval">Interval</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesStats>>> GetStatsAsync(string contract, GateFuturesStatsInterval? interval = null, long? from = null, int limit = 100, CancellationToken ct = default)
        => _.GetStatsAsync(Settlement, contract, interval, from, limit, ct);

    /// <summary>
    /// Futures stats
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesStats>>> GetStatsAsync(GateFuturesStatsQueryRequest request, CancellationToken ct = default)
        => _.GetStatsAsync(Settlement, request.Contract, request.Interval, GateFuturesRequestTime.Seconds(request.From), request.Limit, ct);

    /// <summary>
    /// Get index constituents
    /// </summary>
    /// <param name="index"></param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesIndexConstituents>> GetIndexConstituentsAsync(string index, CancellationToken ct = default)
        => _.GetIndexConstituentsAsync(Settlement, index, ct);

    /// <summary>
    /// Retrieve liquidation history.
    /// Interval between from and to cannot exceeds 3600. Some private fields will not be returned in public endpoints. Refer to field description for detail.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesLiquidation>>> GetLiquidationsAsync(string contract, DateTime from, DateTime to, int? limit = null, CancellationToken ct = default)
        => _.GetLiquidationsAsync(Settlement, contract, from, to, limit, ct);

    /// <summary>
    /// Retrieve liquidation history.
    /// Interval between from and to cannot exceeds 3600. Some private fields will not be returned in public endpoints. Refer to field description for detail.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesLiquidation>>> GetLiquidationsAsync(string contract = null, long? from = null, long? to = null, int? limit = null, CancellationToken ct = default)
        => _.GetLiquidationsAsync(Settlement, contract, from, to, limit, ct);

    /// <summary>
    /// Retrieve liquidation history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesLiquidation>>> GetLiquidationsAsync(GateFuturesLiquidationQueryRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        return _.GetLiquidationsAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit, ct);
    }

    /// <summary>
    /// When the 'contract' parameter is not passed, the default is to query the risk limits for the top 100 markets.'Limit' and 'offset' correspond to pagination queries at the market level, not to the length of the returned array. This only takes effect when the 'contract' parameter is empty.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesRiskLimitTier>>> GetRiskLimitTiersAsync(string contract = null, int limit = 100, long? offset = null, CancellationToken ct = default)
        => _.GetRiskLimitTiersAsync(Settlement, contract, limit, offset, ct);

    /// <summary>
    /// Query futures account
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesBalance>> GetBalancesAsync(CancellationToken ct = default)
        => _.GetBalancesAsync(Settlement, ct);

    /// <summary>
    /// Query account book
    /// If the contract field is provided, it can only filter records that include this field after 2023-10-30.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="type">Changing Type</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBalanceChange>>> GetBalanceHistoryAsync(string contract, DateTime from, DateTime to, GateFuturesBalanceChangeType type, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetBalanceHistoryAsync(Settlement, contract, GateFuturesRequestTime.Seconds(from), GateFuturesRequestTime.Seconds(to), type, limit, offset, ct);

    /// <summary>
    /// Query account book
    /// If the contract field is provided, it can only filter records that include this field after 2023-10-30.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="type">Changing Type</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBalanceChange>>> GetBalanceHistoryAsync(string contract = null, long? from = null, long? to = null, GateFuturesBalanceChangeType? type = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetBalanceHistoryAsync(Settlement, contract, from, to, type, limit, offset, ct);

    /// <summary>
    /// Query account book
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBalanceChange>>> GetBalanceHistoryAsync(GateFuturesBalanceHistoryQueryRequest request, CancellationToken ct = default)
        => _.GetBalanceHistoryAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Type, request.Limit ?? 100, request.Offset ?? 0, ct);

    /// <summary>
    /// List all positions of a user
    /// </summary>
    /// <param name="holding">Return only real positions - true, return all - false.</param>
    /// <param name="limit">Maximum number of positions to return, from 1 to 100. Omit to return all current positions.</param>
    /// <param name="offset">List offset, starting from 0. Omit to use the API default.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetPositionsAsync(bool? holding = null, int? limit = null, int? offset = null, CancellationToken ct = default)
        => _.GetPositionsAsync(Settlement, holding, limit, offset, ct);

    /// <summary>
    /// List all positions of a user
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetPositionsAsync(GateFuturesPositionQueryRequest request, CancellationToken ct = default)
        => _.GetPositionsAsync(Settlement, request.Holding, request.Limit, request.Offset, ct);

    /// <summary>
    /// Get user's historical position information list by time
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Start timestamp</param>
    /// <param name="to">End timestamp</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetHistoricalPositionsAsync(string contract, DateTime from, DateTime to, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetHistoricalPositionsAsync(Settlement, contract, from, to, limit, offset, ct);

    /// <summary>
    /// Get user's historical position information list by time
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Start timestamp in Unix seconds</param>
    /// <param name="to">End timestamp in Unix seconds</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetHistoricalPositionsAsync(string contract, long? from = null, long? to = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetHistoricalPositionsAsync(Settlement, contract, from, to, limit, offset, ct);

    /// <summary>
    /// Get user's historical position information list by time
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetHistoricalPositionsAsync(GateFuturesHistoricalPositionQueryRequest request, CancellationToken ct = default)
        => _.GetHistoricalPositionsAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit ?? 100, request.Offset ?? 0, ct);

    /// <summary>
    /// Get single position
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> GetPositionAsync(string contract, CancellationToken ct = default)
        => _.GetPositionAsync(Settlement, contract, ct);

    /// <summary>
    /// Get leverage information for specified mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="positionMarginMode">Position margin mode</param>
    /// <param name="dualSide">Long or short position side in hedge mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesLeverage>> GetLeverageAsync(string contract, GateFuturesPositionMarginMode positionMarginMode, GateFuturesDualModeSide dualSide, CancellationToken ct = default)
        => _.GetLeverageAsync(Settlement, contract, positionMarginMode, dualSide, ct);

    /// <summary>
    /// Update position margin
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="change">Margin change. Use positive number to increase margin, negative number otherwise.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetPositionMarginAsync(string contract, decimal change, CancellationToken ct = default)
        => _.SetMarginAsync(Settlement, contract, change, ct);

    /// <summary>
    /// Update position leverage
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="leverage">New position leverage</param>
    /// <param name="crossLeverageLimit">Cross margin leverage(valid only when leverage is 0)</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetLeverageAsync(string contract, decimal leverage, decimal? crossLeverageLimit = null, CancellationToken ct = default)
        => _.SetLeverageAsync(Settlement, contract, leverage, crossLeverageLimit, null, ct);

    /// <summary>
    /// Update position leverage
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="leverage">New position leverage</param>
    /// <param name="crossLeverageLimit">Set the leverage for cross margin. When setting cross margin leverage, leverage must be set to 0.</param>
    /// <param name="pid">Product ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetLeverageAsync(string contract, decimal leverage, decimal? crossLeverageLimit, int? pid, CancellationToken ct = default)
        => _.SetLeverageAsync(Settlement, contract, leverage, crossLeverageLimit, pid, ct);

    /// <summary>
    /// Switch Position Margin Mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="mode">Cross margin or isolated margin mode. ISOLATED - isolated margin mode, CROSS - cross margin mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetMarginModeAsync(string contract, GateFuturesMarginMode mode, CancellationToken ct = default)
    => _.SetMarginModeAsync(Settlement, contract, mode, ct);

    /// <summary>
    /// Switch Between Cross and Isolated Margin Modes Under Hedge Mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="mode">Cross margin or isolated margin mode. ISOLATED - isolated margin mode, CROSS - cross margin mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SwithMarginModeUnderHedgeAsync(string contract, GateFuturesMarginMode mode, CancellationToken ct = default)
    => _.SwithMarginModeUnderHedgeAsync(Settlement, contract, mode, ct);

    /// <summary>
    /// Update position risk limit
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="riskLimit">New position risk limit</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetRiskLimitAsync(string contract, decimal riskLimit, CancellationToken ct = default)
        => _.SetRiskLimitAsync(Settlement, contract, riskLimit, ct);

    /// <summary>
    /// Enable or disable dual mode
    /// Before setting dual mode, make sure all positions are closed and no orders are open
    /// </summary>
    /// <param name="dualMode">Whether to enable dual mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesBalance>> SetDualModeAsync(bool dualMode, CancellationToken ct = default)
        => _.SetDualModeAsync(Settlement, dualMode, ct);

    /// <summary>
    /// Retrieve position detail in dual mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPosition>>> GetDualModePositionsAsync(string contract, CancellationToken ct = default)
        => _.GetDualModePositionsAsync(Settlement, contract, ct);

    /// <summary>
    /// Retrieve position detail in dual mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="side">Long or short position</param>
    /// <param name="change">Margin change. Use positive number to increase margin, negative number otherwise.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetDualModeMarginAsync(string contract, GateFuturesDualModeSide side, decimal change, CancellationToken ct = default)
        => _.SetDualModeMarginAsync(Settlement, contract, side, change, ct);

    /// <summary>
    /// 
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="leverage"></param>
    /// <param name="crossLeverageLimit"></param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetDualModeLeverageAsync(string contract, decimal leverage, decimal? crossLeverageLimit = null, CancellationToken ct = default)
        => _.SetDualModeLeverageAsync(Settlement, contract, leverage, crossLeverageLimit, ct);

    /// <summary>
    /// Update position risk limit in dual mode
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="riskLimit">New position risk limit</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPosition>> SetDualModeRiskLimitAsync(string contract, decimal riskLimit, CancellationToken ct = default)
        => _.SetDualModeRiskLimitAsync(Settlement, contract, riskLimit, ct);

    /// <summary>
    /// Create a futures order
    /// 
    /// Creating futures orders requires size, which is number of contracts instead of currency amount. You can use quanto_multiplier in contract detail response to know how much currency 1 size contract represents
    /// Zero-filled order cannot be retrieved 10 minutes after order cancellation. You will get a 404 not found for such orders
    /// Set reduce_only to true can keep the position from changing side when reducing position size
    /// In single position mode, to close a position, you need to set size to 0 and close to true
    /// In dual position mode, to close one side position, you need to set auto_size side, reduce_only to true and size to 0
    /// Set stp_act to decide the strategy of self-trade prevention. For detailed usage, refer to the stp_act parameter in request body
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="size">Order size. Specify positive number to make a bid, and negative number to ask</param>
    /// <param name="iceberg">Display size for iceberg order. 0 for non-iceberg. Note that you will have to pay the taker fee for the hidden size</param>
    /// <param name="price">Order price. Zero requires explicit ImmediateOrCancel; the client does not choose tif.</param>
    /// <param name="close">Set as true to close the position, with size set to 0</param>
    /// <param name="reduceOnly">Set as true to be reduce-only order</param>
    /// <param name="clientOrderId">User defined information. If not empty, must follow the rules below:</param>
    /// <param name="timeInForce">Time in force</param>
    /// <param name="autoSize">Set side to close dual-mode position. close_long closes the long side; while close_short the short one. Note size also needs to be set to 0</param>
    /// <param name="selfTradeAction">Self-Trading Prevention Action. Users can use this field to set self-trade prevetion strategies</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrder>> PlaceOrderAsync(string contract, decimal size, decimal? iceberg = null, decimal price = 0, bool? close = null, bool? reduceOnly = null, string clientOrderId = null, GateFuturesTimeInForce? timeInForce = null, GateFuturesOrderAutoSize? autoSize = null, GateFuturesSelfTradeAction? selfTradeAction = null, CancellationToken ct = default)
        => _.PlaceOrderAsync(Settlement, contract, size, iceberg, price, close, reduceOnly, clientOrderId, timeInForce, autoSize, selfTradeAction, null, ct);

    /// <summary>
    /// Create a futures order
    /// 
    /// Creating futures orders requires size, which is number of contracts instead of currency amount. You can use quanto_multiplier in contract detail response to know how much currency 1 size contract represents
    /// Zero-filled order cannot be retrieved 10 minutes after order cancellation. You will get a 404 not found for such orders
    /// Set reduce_only to true can keep the position from changing side when reducing position size
    /// In single position mode, to close a position, you need to set size to 0 and close to true
    /// In dual position mode, to close one side position, you need to set auto_size side, reduce_only to true and size to 0
    /// Set stp_act to decide the strategy of self-trade prevention. For detailed usage, refer to the stp_act parameter in request body
    /// </summary>
    /// <param name="request">Explicit creation instructions. Market price zero requires ioc; close=true requires size=0; auto_size requires size=0 and reduce_only=true. Account mode, precision and symbol-dependent limits remain server-side.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrder>> PlaceOrderAsync(GateFuturesOrderRequest request, CancellationToken ct = default)
        => _.PlaceOrderAsync(Settlement, request, ct);

    /// <summary>
    /// List futures orders
    /// Zero-fill order cannot be retrieved for 10 minutes after cancellation
    /// Historical orders, by default, only data within the past 6 months is supported. If you need to query data for a longer period, please use GET /futures/{settle}/orders_timerange.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="status">Only list the orders with this status</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="lastId">Specify the starting point for this list based on a previously retrieved id</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> GetOrdersAsync(string contract, GateFuturesOrderStatus status, int limit = 100, int offset = 0, long? lastId = null, CancellationToken ct = default)
        => _.GetOrdersAsync(Settlement, contract, status, limit, offset, lastId, ct);

    /// <summary>
    /// List futures orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> GetOrdersAsync(GateFuturesOrderQueryRequest request, CancellationToken ct = default)
        => _.GetOrdersAsync(Settlement, request.Contract, request.Status, request.Limit ?? 100, request.Offset ?? 0, request.LastId, ct);

    /// <summary>
    /// Cancel all open orders matched
    /// Zero-filled order cannot be retrieved 10 minutes after order cancellation
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="side">All bids or asks. Both included if not specified</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> CancelOrdersAsync(string contract, GateFuturesOrderSide? side = null, CancellationToken ct = default)
        => _.CancelOrdersAsync(Settlement, contract, side, ct);

    /// <summary>
    /// Cancel all matching open orders.
    /// </summary>
    /// <param name="request">Cancellation filters</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> CancelOrdersAsync(GateFuturesOrderCancelAllRequest request, CancellationToken ct = default)
        => _.CancelOrdersAsync(Settlement, request, ct);

    /// <summary>
    /// Query futures order list by time range
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Start timestamp</param>
    /// <param name="to">Termination Timestamp</param>
    /// <param name="limit">Maximum number of records returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> GetOrdersAsync(string contract = null, DateTime? from = null, DateTime? to = null, int? limit = null, int? offset = null, CancellationToken ct = default)
        => _.GetOrdersAsync(Settlement, contract, from, to, limit, offset, ct);

    /// <summary>
    /// Query futures order list by time range
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Start timestamp</param>
    /// <param name="to">Termination Timestamp</param>
    /// <param name="limit">Maximum number of records returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> GetOrdersAsync(string contract = null, long? from = null, long? to = null, int? limit = null, int? offset = null, CancellationToken ct = default)
        => _.GetOrdersAsync(Settlement, contract, from, to, limit, offset, ct);

    /// <summary>
    /// List Futures Orders By Time Range
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrder>>> GetOrdersAsync(GateFuturesOrderTimeRangeQueryRequest request, CancellationToken ct = default)
        => _.GetOrdersAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Limit, request.Offset, ct);

    /// <summary>
    /// Create a batch of futures orders
    /// 
    /// Up to 10 orders per request
    /// If any of the order's parameters are missing or in the wrong format, all of them will not be executed, and a http status 400 error will be returned directly
    /// If the parameters are checked and passed, all are executed. Even if there is a business logic error in the middle (such as insufficient funds), it will not affect other execution orders
    /// The returned result is in array format, and the order corresponds to the orders in the request body
    /// In the returned result, the succeeded field of type bool indicates whether the execution was successful or not
    /// If the execution is successful, the normal order content is included; if the execution fails, the label field is included to indicate the cause of the error
    /// In the rate limiting, each order is counted individually
    /// </summary>
    /// <param name="requests">Order Requests</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesBatchOrder>>> PlaceOrdersAsync(IEnumerable<GateFuturesOrderRequest> requests, CancellationToken ct = default)
        => _.PlaceOrdersAsync(Settlement, requests, ct);

    /// <summary>
    /// Get a single order
    /// 
    /// Custom text lookup of an unfilled cancelled order expires after 60 seconds. Filled or partially filled orders remain queryable by text.
    /// Historical orders, by default, only data within the past 6 months is supported.
    /// </summary>
    /// <param name="orderId">Positive actual order ID. Supply exactly one of orderId/clientOrderId.</param>
    /// <param name="clientOrderId">Custom t- identifier, at most 28 ASCII letters/digits/underscore/hyphen/dot after the prefix.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrder>> GetOrderAsync(long? orderId = null, string clientOrderId = null, CancellationToken ct = default)
        => _.GetOrderAsync(Settlement, orderId, clientOrderId, ct);

    /// <summary>
    /// Cancel a single order
    /// Partial ACK/RESULT responses are not a terminal cancellation confirmation. No retry or completion synthesis is added.
    /// </summary>
    /// <param name="orderId">Positive actual order ID. Supply exactly one of orderId/clientOrderId.</param>
    /// <param name="clientOrderId">Custom t- identifier; unfilled cancelled text lookup expires after 60 seconds.</param>
    /// <param name="actionMode">Controls how much order data is returned</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrder>> CancelOrderAsync(long? orderId = null, string clientOrderId = null, GateFuturesActionMode? actionMode = null, CancellationToken ct = default)
        => _.CancelOrderAsync(Settlement, orderId, clientOrderId, actionMode, ct);

    /// <summary>
    /// Amend an order
    /// </summary>
    /// <param name="orderId">Positive actual order ID. Supply exactly one of orderId/clientOrderId.</param>
    /// <param name="clientOrderId">Custom t- identifier; unfilled cancelled text lookup expires after 60 seconds.</param>
    /// <param name="size">New total including filled quantity. At or below filled quantity cancels; keep the original side. Close-order quantity cannot be amended. Server-side order state determines these constraints.</param>
    /// <param name="price">New order price.</param>
    /// <param name="amendText">Custom info during amending order</param>
    /// <param name="text">New user-defined order identifier for internal users. Changing it requires a numeric orderId.</param>
    /// <param name="actionMode">Controls how much order data is returned</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesOrder>> AmendOrderAsync(long? orderId = null, string clientOrderId = null, decimal? size = null, decimal? price = null, string amendText = null, string text = null, GateFuturesActionMode? actionMode = null, CancellationToken ct = default)
        => _.AmendOrderAsync(Settlement, orderId, clientOrderId, size, price, amendText, text, actionMode, ct);

    /// <summary>
    /// List personal trading history
    /// By default, only data within the past 6 months is supported. If you need to query data for a longer period, please use GET /futures/{settle}/my_trades_timerange.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="orderId"></param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="lastId">Specify the starting point for this list based on a previously retrieved id</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserTrade>>> GetUserTradesAsync(string contract = null, long? orderId = null, int limit = 100, int offset = 0, long? lastId = null, CancellationToken ct = default)
        => _.GetUserTradesAsync(Settlement, contract, orderId, limit, offset, lastId, ct);

    /// <summary>
    /// List personal trading history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserTrade>>> GetUserTradesAsync(GateFuturesUserTradeQueryRequest request, CancellationToken ct = default)
        => _.GetUserTradesAsync(Settlement, request.Contract, request.OrderId, request.Limit ?? 100, request.Offset ?? 0, request.LastId, ct, request.RequestMicroseconds);

    /// <summary>
    /// List personal trading history by time range
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="role">Query role, maker or taker.</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserTrade>>> GetUserTradesAsync(string contract, DateTime from, DateTime to, GateFuturesTradeRole? role = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetUserTradesAsync(Settlement, contract, from, to, role, limit, offset, ct);

    /// <summary>
    /// List personal trading history by time range
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="role">Query role, maker or taker.</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserTrade>>> GetUserTradesAsync(string contract = null, long? from = null, long? to = null, GateFuturesTradeRole? role = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetUserTradesAsync(Settlement, contract, from, to, role, limit, offset, ct);

    /// <summary>
    /// List personal trading history by time range
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserTrade>>> GetUserTradesAsync(GateFuturesUserTradeTimeRangeQueryRequest request, CancellationToken ct = default)
        => _.GetUserTradesAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Role, request.Limit ?? 100, request.Offset ?? 0, ct, request.RequestMicroseconds);

    /// <summary>
    /// List position close history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="side">Query side. long or shot</param>
    /// <param name="pnl">Query profit or loss</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPositionClose>>> GetPositionClosesAsync(string contract, DateTime from, DateTime to, GateFuturesPositionSide? side = null, decimal? pnl = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetPositionClosesAsync(Settlement, contract, from, to, side, pnl, limit, offset, ct);

    /// <summary>
    /// List position close history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="from">Specify starting time in Unix seconds. If not specified, to and limit will be used to limit response items.</param>
    /// <param name="to">Specify end time in Unix seconds, default to current time</param>
    /// <param name="side">Query side. long or shot</param>
    /// <param name="pnl">Query profit or loss</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPositionClose>>> GetPositionClosesAsync(string contract = null, long? from = null, long? to = null, GateFuturesPositionSide? side = null, decimal? pnl = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetPositionClosesAsync(Settlement, contract, from, to, side, pnl, limit, offset, ct);

    /// <summary>
    /// List position close history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPositionClose>>> GetPositionClosesAsync(GateFuturesPositionCloseQueryRequest request, CancellationToken ct = default)
        => _.GetPositionClosesAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), request.Side, request.Pnl, request.Limit ?? 100, request.Offset ?? 0, ct);

    /// <summary>
    /// List liquidation history
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="at">Specify a liquidation timestamp</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesUserLiquidation>>> GetUserLiquidationsAsync(string contract = null, int limit = 100, long? at = null, CancellationToken ct = default)
        => _.GetUserLiquidationsAsync(Settlement, contract, limit, at, ct);

    /// <summary>Private liquidation history with all current optional filters, including from, to and offset.</summary>
    public Task<RestCallResult<List<GateFuturesUserLiquidation>>> GetUserLiquidationsAsync(GateFuturesUserLiquidationQueryRequest request, CancellationToken ct = default)
        => _.GetUserLiquidationsAsync(Settlement, request, ct);

    /// <summary>Set leverage for an explicit margin mode, optionally specifying the hedge side.</summary>
    public Task<RestCallResult<GateFuturesPosition>> SetPositionLeverageAsync(string contract, decimal leverage, GateFuturesPositionMarginMode marginMode, GateFuturesDualModeSide? dualSide = null, CancellationToken ct = default)
        => _.SetPositionLeverageAsync(Settlement, contract, leverage, marginMode, dualSide, ct);

    /// <summary>Set account holding mode: single, dual or dual_plus. Requires no holdings or pending orders; server-enforced without automatic cancellation.</summary>
    public Task<RestCallResult<GateFuturesBalance>> SetPositionModeAsync(GateFuturesAccountPositionMode positionMode, CancellationToken ct = default)
        => _.SetPositionModeAsync(Settlement, positionMode, ct);

    /// <summary>Create an order using a selected BBO book side and depth. Quantity is an integer on this endpoint.</summary>
    public Task<RestCallResult<GateFuturesOrder>> PlaceBboOrderAsync(GateFuturesBboOrderRequest request, CancellationToken ct = default)
        => _.PlaceBboOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Query ADL auto-deleveraging order information
    /// </summary>
    /// <param name="contract">Futures contract, return related data only if specified</param>
    /// <param name="from">Start timestamp</param>
    /// <param name="to">Termination Timestamp</param>
    /// <param name="at">Specify auto-deleveraging timestamp</param>
    /// <param name="limit">Maximum number of records returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesAdlRecord>>> GetAdlHistoryAsync(string contract, DateTime from, DateTime to, DateTime? at = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetAdlHistoryAsync(Settlement, contract, from, to, at, limit, offset, ct);

    /// <summary>
    /// Query ADL auto-deleveraging order information
    /// </summary>
    /// <param name="contract">Futures contract, return related data only if specified</param>
    /// <param name="from">Start timestamp</param>
    /// <param name="to">Termination Timestamp</param>
    /// <param name="at">Specify auto-deleveraging timestamp</param>
    /// <param name="limit">Maximum number of records returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesAdlRecord>>> GetAdlHistoryAsync(string contract = null, long? from = null, long? to = null, long? at = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetAdlHistoryAsync(Settlement, contract, from, to, at, limit, offset, ct);

    /// <summary>
    /// Query ADL auto-deleveraging order information
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesAdlRecord>>> GetAdlHistoryAsync(GateFuturesAdlHistoryQueryRequest request, CancellationToken ct = default)
        => _.GetAdlHistoryAsync(Settlement, request.Contract, GateFuturesRequestTime.Seconds(request.From), GateFuturesRequestTime.Seconds(request.To), GateFuturesRequestTime.Seconds(request.At), request.Limit ?? 100, request.Offset ?? 0, ct);

    /// <summary>
    /// Countdown cancel orders
    /// When the timeout set by the user is reached, if there is no cancel or set a new countdown, the related pending orders will be automatically cancelled. This endpoint can be called repeatedly to set a new countdown or cancel the countdown. For example, call this endpoint at 30s intervals, each countdowntimeout is set to 30s. If this endpoint is not called again within 30 seconds, all pending orders on the specified market will be automatically cancelled, if no market is specified, all market pending orders will be cancelled. If the timeout is set to 0 within 30 seconds, the countdown timer will expire and the cacnel function will be cancelled.
    /// </summary>
    /// <param name="timeout">Countdown time, in seconds</param>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<DateTime>> CancelAllAsync(int timeout, string contract = null, CancellationToken ct = default)
        => _.CancelAllAsync(Settlement, timeout, contract, ct);

    /// <summary>
    /// Countdown cancel orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<DateTime>> CancelAllAsync(GateFuturesCountdownCancelAllRequest request, CancellationToken ct = default)
        => _.CancelAllAsync(Settlement, request.Timeout, request.Contract, ct);

    /// <summary>
    /// Query futures market trading fee rates
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<Dictionary<string, GateFuturesFee>>> GetTradingFeesAsync(string contract = null, CancellationToken ct = default)
        => _.GetTradingFeesAsync(Settlement, contract, ct);

    /// <summary>
    /// Cancel batch orders by specified ID list
    /// Multiple different order IDs can be specified, maximum 20 records per request
    /// </summary>
    /// <param name="orderIds">Order IDs</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrderCancel>>> CancelOrdersAsync(IEnumerable<long> orderIds, CancellationToken ct = default)
        => _.CancelOrdersAsync(Settlement, orderIds, ct);

    /// <summary>
    /// Batch modify orders by specified IDs
    /// Multiple different order IDs can be specified, maximum 10 orders per request
    /// </summary>
    /// <param name="requests">Requests</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesOrderAmend>>> AmendOrdersAsync(IEnumerable<GateFuturesOrderAmendRequest> requests, CancellationToken ct = default)
        => _.AmendOrdersAsync(Settlement, requests, ct);

    /// <summary>
    /// Query risk limit table by table_id
    /// Just pass table_id
    /// </summary>
    /// <param name="tableId">Risk limit table ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesRiskLimitTable>>> GetRiskLimitTableAsync(string tableId, CancellationToken ct = default)
        => _.GetRiskLimitTableAsync(Settlement, tableId, ct);

    /// <summary>
    /// Create trail order
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<long>> PlaceTrailOrderAsync(GateFuturesTrailOrderRequest request, CancellationToken ct = default)
        => _.PlaceTrailOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Terminate trail order
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesTrailOrder>> CancelTrailOrderAsync(long orderId, CancellationToken ct = default)
        => _.CancelTrailOrderAsync(Settlement, new GateFuturesTrailOrderCancelRequest { OrderId = orderId }, ct);

    /// <summary>
    /// Terminate trail order
    /// </summary>
    /// <param name="clientOrderId">Custom order text</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesTrailOrder>> CancelTrailOrderAsync(string clientOrderId, CancellationToken ct = default)
        => _.CancelTrailOrderAsync(Settlement, new GateFuturesTrailOrderCancelRequest { ClientOrderId = clientOrderId }, ct);

    /// <summary>
    /// Terminate trail order
    /// </summary>
    /// <param name="request">Supply exactly one of OrderId or ClientOrderId.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesTrailOrder>> CancelTrailOrderAsync(GateFuturesTrailOrderCancelRequest request, CancellationToken ct = default)
        => _.CancelTrailOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Cancel matching trail orders. At least one filter is required.
    /// </summary>
    /// <param name="contract">Futures contract</param>
    /// <param name="relatedPosition">Associated position, 1-long, 2-short</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrailOrder>>> CancelTrailOrdersAsync(string contract = null, int? relatedPosition = null, CancellationToken ct = default)
        => _.CancelTrailOrdersAsync(Settlement, new GateFuturesTrailOrdersCancelRequest { Contract = contract, RelatedPosition = relatedPosition }, ct);

    /// <summary>
    /// Cancel matching trail orders. At least one filter is required.
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrailOrder>>> CancelTrailOrdersAsync(GateFuturesTrailOrdersCancelRequest request, CancellationToken ct = default)
        => _.CancelTrailOrdersAsync(Settlement, request, ct);

    /// <summary>Request cancellation of all trail orders for this settlement, without any filters.</summary>
    public Task<RestCallResult<List<GateFuturesTrailOrder>>> CancelAllTrailOrdersAsync(CancellationToken ct = default)
        => _.CancelAllTrailOrdersAsync(Settlement, ct);

    /// <summary>
    /// Get trail order list
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrailOrder>>> GetTrailOrdersAsync(GateFuturesTrailOrderQueryRequest request, CancellationToken ct = default)
        => _.GetTrailOrdersAsync(Settlement, request, ct);

    /// <summary>
    /// Get trail order details
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesTrailOrder>> GetTrailOrderAsync(long orderId, CancellationToken ct = default)
        => _.GetTrailOrderAsync(Settlement, orderId, ct);

    /// <summary>
    /// Update trail order
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesTrailOrder>> UpdateTrailOrderAsync(GateFuturesTrailOrderUpdateRequest request, CancellationToken ct = default)
        => _.UpdateTrailOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Get trail order user modification records
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesTrailOrderChange>>> GetTrailOrderChangeLogAsync(GateFuturesTrailOrderChangeLogQueryRequest request, CancellationToken ct = default)
        => _.GetTrailOrderChangeLogAsync(Settlement, request, ct);

    /// <summary>
    /// Create a chase order
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>New chase order ID</returns>
    public Task<RestCallResult<string>> PlaceChaseOrderAsync(GateFuturesChaseOrderRequest request, CancellationToken ct = default)
        => _.PlaceChaseOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Stop a chase order by order ID
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Stopped chase order</returns>
    public Task<RestCallResult<GateFuturesChaseOrder>> CancelChaseOrderAsync(string orderId, CancellationToken ct = default)
        => _.CancelChaseOrderAsync(Settlement, new GateFuturesChaseOrderCancelRequest { OrderId = orderId }, ct);

    /// <summary>
    /// Stop a chase order by order ID or custom order tag
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Stopped chase order</returns>
    public Task<RestCallResult<GateFuturesChaseOrder>> CancelChaseOrderAsync(GateFuturesChaseOrderCancelRequest request, CancellationToken ct = default)
        => _.CancelChaseOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Stop chase orders in batch
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Stopped chase orders</returns>
    public Task<RestCallResult<List<GateFuturesChaseOrder>>> CancelChaseOrdersAsync(GateFuturesChaseOrdersCancelRequest request, CancellationToken ct = default)
        => _.CancelChaseOrdersAsync(Settlement, request, ct);

    /// <summary>
    /// List chase orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Chase orders</returns>
    public Task<RestCallResult<List<GateFuturesChaseOrder>>> GetChaseOrdersAsync(GateFuturesChaseOrderQueryRequest request, CancellationToken ct = default)
        => _.GetChaseOrdersAsync(Settlement, request, ct);

    /// <summary>
    /// Get chase order detail
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Chase order detail</returns>
    public Task<RestCallResult<GateFuturesChaseOrder>> GetChaseOrderAsync(string orderId, CancellationToken ct = default)
        => _.GetChaseOrderAsync(Settlement, orderId, ct);

    /// <summary>
    /// Create a price-triggered order
    /// </summary>
    /// <param name="triggerType">Take-profit/stop-loss types, which include:</param>
    /// <param name="triggerPriceType">Price type. 0 - latest deal price, 1 - mark price, 2 - index price</param>
    /// <param name="triggerStrategy">How the order will be triggered</param>
    /// <param name="triggerCondition">Trigger condition type</param>
    /// <param name="triggerPrice">Value of price on price triggered, or price gap on price gap triggered</param>
    /// <param name="triggerExpiration">How long (in seconds) to wait for the condition to be triggered before cancelling the order.</param>
    /// <param name="orderContract">Futures contract</param>
    /// <param name="orderPrice">Order price. Set to 0 to use market price</param>
    /// <param name="orderSize">Order size. Positive size means to buy, while negative one means to sell. Set to 0 to close the position</param>
    /// <param name="orderClose">Set to true if trying to close the position</param>
    /// <param name="orderTimeInForce">Time in force. If using market price, only ioc is supported.</param>
    /// <param name="orderClientOrderId">The source of the order, including:</param>
    /// <param name="orderReduceOnly">Set to true to create a reduce-only order</param>
    /// <param name="orderAutoSize">Side for hedge-mode full closing. None omits auto_size; no closing side is inferred.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>New price-triggered order identifier</returns>
    public Task<RestCallResult<GateFuturesPriceTriggeredOrderId>> PlacePriceTriggeredOrderAsync(
            // Type
            GateFuturesTriggerType triggerType,

            // Trigger
            GateFuturesTriggerPrice triggerPriceType,
            GateFuturesTriggerStrategy triggerStrategy,
            GateSpotTriggerCondition triggerCondition,
            decimal triggerPrice,
            TimeSpan triggerExpiration,

            // Initial Order
            string orderContract,
            decimal orderPrice,
            long orderSize,
            bool orderClose,
            GateFuturesTimeInForce orderTimeInForce,
            string orderClientOrderId,
            bool orderReduceOnly,
            GateFuturesOrderAutoSize orderAutoSize,

            // CancellationToken
            CancellationToken ct = default)
        => _.PlacePriceTriggeredOrderAsync(
            // Settlement
            Settlement,

            // Type
            triggerType,

            // Trigger
            triggerPriceType,
            triggerStrategy,
            triggerCondition,
            triggerPrice,
            triggerExpiration,

            // Initial Order
            orderContract,
            orderPrice,
            orderSize,
            orderClose,
            orderTimeInForce,
            orderClientOrderId,
            orderReduceOnly,
            orderAutoSize,

            // CancellationToken
            ct);

    /// <summary>
    /// Create a price-triggered order
    /// </summary>
    /// <param name="request">Order Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>New price-triggered order identifier</returns>
    /// <remarks>
    /// Market-price creation requires explicit ioc. Only gtc/ioc and strategy_type=0 are currently writable.
    /// Order take-profit/stop-loss types and is_close/is_reduce_only are read-only; use a new request with writable fields.
    /// Amount takes precedence over Size on the server. Position mode, closing direction and live trigger-price relationships
    /// remain server-side; the wrapper does not infer them or retry submissions. Check the returned identifier as well as HTTP success.
    /// </remarks>
    public Task<RestCallResult<GateFuturesPriceTriggeredOrderId>> PlacePriceTriggeredOrderAsync(GateFuturesPriceTriggeredOrderRequest request, CancellationToken ct = default)
        => _.PlacePriceTriggeredOrderAsync(Settlement, request, ct);

    /// <summary>
    /// Modify a price-triggered order
    /// </summary>
    /// <param name="request">Update request containing the target order ID and fields to modify</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Modified price-triggered order identifier</returns>
    /// <remarks>
    /// Optional body Settlement must exactly match this client's btc/usdt/usd1 route. Null leaves it omitted.
    /// Existing tif and position mode are not fetched or inferred; partial fields remain omitted.
    /// </remarks>
    public Task<RestCallResult<GateFuturesPriceTriggeredOrderId>> AmendPriceTriggeredOrderAsync(GateFuturesPriceTriggeredOrderUpdateRequest request, CancellationToken ct = default)
        => _.AmendPriceTriggeredOrderAsync(Settlement, request, ct);

    /// <summary>
    /// List all auto orders
    /// </summary>
    /// <param name="status">Only list the orders with this status</param>
    /// <param name="contract">Futures contract</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPriceTriggeredOrder>>> GetPriceTriggeredOrdersAsync(GateSpotTriggerFilter status, string contract = null, int limit = 100, int offset = 0, CancellationToken ct = default)
        => _.GetPriceTriggeredOrdersAsync(Settlement, status, contract, limit, offset, ct);

    /// <summary>
    /// List all auto orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateFuturesPriceTriggeredOrder>>> GetPriceTriggeredOrdersAsync(GateFuturesPriceTriggeredOrderQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        return _.GetPriceTriggeredOrdersAsync(Settlement, request.Status, request.Contract, request.Limit ?? 100, request.Offset ?? 0, ct);
    }

    /// <summary>
    /// Cancel all open orders
    /// </summary>
    /// <param name="contract">One literal Futures contract. Null intentionally targets all eligible orders in this settlement; blank is rejected.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>
    /// HTTP success is not proof that every order was cancelled. Inspect each returned Status and FinishAs.
    /// A trigger's succeeded finish means it created an order, not that the resulting order filled. No automatic polling or retry is performed.
    /// </remarks>
    public Task<RestCallResult<List<GateFuturesPriceTriggeredOrder>>> CancelPriceTriggeredOrdersAsync(string contract = null, CancellationToken ct = default)
        => _.CancelPriceTriggeredOrdersAsync(Settlement, contract, ct);

    /// <summary>
    /// Get a price-triggered order
    /// </summary>
    /// <param name="orderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateFuturesPriceTriggeredOrder>> GetPriceTriggeredOrderAsync(long orderId, CancellationToken ct = default)
        => _.GetPriceTriggeredOrderAsync(Settlement, orderId, ct);

    /// <summary>
    /// cancel a price-triggered order
    /// </summary>
    /// <param name="orderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>Inspect the returned Status and FinishAs; HTTP success alone does not confirm terminal cancellation. No automatic polling or retry is performed.</remarks>
    public Task<RestCallResult<GateFuturesPriceTriggeredOrder>> CancelPriceTriggeredOrderAsync(long orderId, CancellationToken ct = default)
        => _.CancelPriceTriggeredOrderAsync(Settlement, orderId, ct);
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Runtime.ConstrainedExecution;
using static System.Net.Mime.MediaTypeNames;

namespace Gate.IO.Api.Spot;

/// <summary>
/// Gate.IO Spot REST API Client
/// </summary>
public class GateSpotRestApiClient
{
    // Api
    private const string api = "api";
    private const string v4 = "4";
    private const string spot = "spot";

    // Root Client
    internal GateRestApiClient _ { get; }

    // Constructor
    internal GateSpotRestApiClient(GateRestApiClient root) => _ = root;

    private static void ValidateTradeQuote(string quote)
    {
        if (quote != null && string.IsNullOrWhiteSpace(quote))
            throw new ArgumentException("Supply a non-empty actual quote currency or null to omit it.", nameof(quote));
    }

    private static void ValidateOrderRequest(GateSpotOrderRequest request, bool batch = false)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Symbol))
            throw new ArgumentException("Currency pair is required.", nameof(request.Symbol));
        ValidateTradeQuote(request.TradeQuote);
        if (string.IsNullOrEmpty(request.ClientOrderId) ? batch : !GateSpotAmendRequest.IsClientOrderId(request.ClientOrderId))
            throw new ArgumentException("A valid custom order ID is required when supplied or in a batch.", nameof(request.ClientOrderId));
        if (!Enum.IsDefined(typeof(GateSpotAccountType), request.Account))
            throw new ArgumentException("Select an account explicitly.", nameof(request.Account));
        if (request.Type is not (GateSpotOrderType.Limit or GateSpotOrderType.Market))
            throw new ArgumentException("Select a limit or market order.", nameof(request.Type));
        if (request.Side is not (GateSpotOrderSide.Buy or GateSpotOrderSide.Sell))
            throw new ArgumentException("Select buy or sell.", nameof(request.Side));
        if (request.Amount <= 0)
            throw new ArgumentException("Amount must be positive.", nameof(request.Amount));
        if (request.TimeInForce is { } tif && !Enum.IsDefined(typeof(GateSpotTimeInForce), tif))
            throw new ArgumentException("Invalid time in force.", nameof(request.TimeInForce));
        if (request.ActionMode is { } mode && !Enum.IsDefined(typeof(GateSpotActionMode), mode))
            throw new ArgumentException("Invalid action mode.", nameof(request.ActionMode));
        if (request.SelfTradeAction is { } action && !Enum.IsDefined(typeof(GateSpotSelfTradeAction), action))
            throw new ArgumentException("Invalid self-trade action.", nameof(request.SelfTradeAction));
        if (request.Iceberg < 0)
            throw new ArgumentException("Fully hidden iceberg orders are not supported.", nameof(request.Iceberg));
        if (batch && request.RpiTakerAccess.HasValue)
            throw new ArgumentException("Batch orders do not support rpi_taker_access.", nameof(request.RpiTakerAccess));

        var taker = request.TimeInForce is GateSpotTimeInForce.ImmediateOrCancel or GateSpotTimeInForce.FillOrKill;
        if (request.Type == GateSpotOrderType.Market)
        {
            if (request.Price.HasValue)
                throw new ArgumentException("Omit price for a market order.", nameof(request.Price));
            if (request.StopProfit != null || request.StopLoss != null)
                throw new ArgumentException("Only limit orders support take profit and stop loss.", nameof(request));
            if (request.TimeInForce.HasValue && !taker)
                throw new ArgumentException("Only IOC and FOK are supported for market orders.", nameof(request.TimeInForce));
            return; // An omitted time in force defaults to IOC for market orders.
        }

        if (request.RpiTakerAccess == true && !taker)
            throw new ArgumentException("RPI taker access requires effective IOC or FOK.", nameof(request.TimeInForce));
        if (request.Price is not > 0)
            throw new ArgumentException("A limit order requires a positive price.", nameof(request.Price));
        var buy = request.Side == GateSpotOrderSide.Buy;
        ValidatePlacementProtection(request.StopProfit, request.Price.Value, buy, nameof(request.StopProfit));
        ValidatePlacementProtection(request.StopLoss, request.Price.Value, !buy, nameof(request.StopLoss));
    }

    private static void ValidatePlacementProtection(GateSpotOrderTpsl protection, decimal limit, bool above, string name)
    {
        if (protection == null) return;
        if (protection.TriggerPrice == null && protection.OrderPrice == null)
            throw new ArgumentException("Empty protection is only valid when cancelling protection on amendment.", name);
        if (protection.OrderPrice != null && (!GateFuturesOrderDecimalStringConverter.TryParseExact(protection.OrderPrice, out var price) || price <= 0))
            throw new ArgumentException("Protection order price must be an exact positive decimal.", name);
        if (protection.TriggerPrice == null) return;
        if (!GateFuturesOrderDecimalStringConverter.TryParseExact(protection.TriggerPrice, out var trigger) || trigger <= 0)
            throw new ArgumentException("Trigger price must be an exact positive decimal.", name);
        if (above ? trigger <= limit : trigger >= limit)
            throw new ArgumentException(above ? "Trigger must exceed the limit price." : "Trigger must be below the limit price.", name);
    }

    private static string OrderIdentity(long? orderId, string clientOrderId)
    {
        if (orderId.HasValue == !string.IsNullOrEmpty(clientOrderId) || orderId <= 0)
            throw new ArgumentException("Specify either a positive order ID or a custom order ID.");
        if (orderId.HasValue) return orderId.Value.ToString(CultureInfo.InvariantCulture);
        if (!GateSpotAmendRequest.IsClientOrderId(clientOrderId))
            throw new ArgumentException("Invalid custom order ID", nameof(clientOrderId));
        return clientOrderId;
    }

    private static void ValidateOrderQuery(string symbol, GateSpotOrderQueryStatus status, GateSpotOrderSide? side, long? from, long? to, int? page, int? limit)
    {
        if (page <= 0 || limit <= 0 || from > to) throw new ArgumentException("Invalid paging or time range");
        if (status == GateSpotOrderQueryStatus.Open)
        {
            if (string.IsNullOrWhiteSpace(symbol) || side.HasValue || from.HasValue || to.HasValue || limit > 100)
                throw new ArgumentException("Open orders require a pair, no side or time filters, and a limit of at most 100.");
        }
        else if (status != GateSpotOrderQueryStatus.Finished) throw new ArgumentOutOfRangeException(nameof(status));
    }

    private static void ValidateAccountBook(long? from, long? to, int? page, int? limit)
    {
        if (page <= 0 || limit <= 0 || (long)(limit ?? 100) * ((page ?? 1) - 1L) > 100000)
            throw new ArgumentException("Invalid account book pagination");
        if (from > to || (decimal?)to - from > 30 * 86400)
            throw new ArgumentException("Account book range must be ordered and at most 30 days");
    }

    private static void ValidateTradePagination(int? limit, int? page)
    {
        var effectiveLimit = limit ?? 100;
        effectiveLimit.ValidateIntBetween(nameof(limit), 1, 1000);
        if (page.HasValue && page.Value < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if ((long)effectiveLimit * ((long)(page ?? 1) - 1) > 100000)
            throw new ArgumentException("Trade pagination offset cannot exceed 100000.", nameof(page));
    }

    private static void ValidateTradeHistoryQuery(string symbol, string orderId, int? limit, int? page, long? from, long? to)
    {
        ValidateTradePagination(limit, page);
        if (orderId != null && string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Currency pair is required when filtering by order ID.", nameof(symbol));
        if (from.HasValue && to.HasValue && (to.Value < from.Value || (decimal)to.Value - from.Value > 30 * 24 * 60 * 60))
            throw new ArgumentException("Trade history time range must be ordered and cannot exceed 30 days.");
    }

    private static GateSpotPriceTriggeredOrderAccountType MapPriceTriggeredAccount(GateSpotAccountType account)
        => account switch
        {
            GateSpotAccountType.Margin => GateSpotPriceTriggeredOrderAccountType.Margin,
            GateSpotAccountType.Unified => GateSpotPriceTriggeredOrderAccountType.Unified,
            _ => GateSpotPriceTriggeredOrderAccountType.Normal,
        };

    /// <summary>
    /// List all currencies' details
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotCurrency>>> GetCurrenciesAsync(CancellationToken ct = default)
    {
        return _.SendRequestInternal<List<GateSpotCurrency>>(_.GetUrl(api, v4, spot, "currencies"), HttpMethod.Get, ct);
    }

    /// <summary>
    /// Get details of a specific currency
    /// </summary>
    /// <param name="currency">Currency name</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotCurrency>> GetCurrencyAsync(string currency, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency is "." or ".." || currency.IndexOfAny(['/', '\\', '?', '#', '%']) >= 0)
            throw new ArgumentException("Specify one literal currency", nameof(currency));
        return _.SendRequestInternal<GateSpotCurrency>(_.GetUrl(api, v4, spot, "currencies".AppendPath(Uri.EscapeDataString(currency))), HttpMethod.Get, ct);
    }

    /// <summary>
    /// List all currency pairs supported
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotMarket>>> GetMarketsAsync(CancellationToken ct = default)
    {
        return _.SendRequestInternal<List<GateSpotMarket>>(_.GetUrl(api, v4, spot, "currency_pairs"), HttpMethod.Get, ct);
    }

    /// <summary>
    /// Get details of a specific currency pair
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotMarket>> GetMarketAsync(string symbol, CancellationToken ct = default)
    {
        return _.SendRequestInternal<GateSpotMarket>(_.GetUrl(api, v4, spot, "currency_pairs".AppendPath(symbol)), HttpMethod.Get, ct);
    }

    /// <summary>
    /// Retrieve ticker information
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="timezone">Timezone</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTicker>>> GetTickersAsync(string symbol = null, GateSpotTickerTimezone? timezone = null, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptionalEnum("timezone", timezone);

        return _.SendRequestInternal<List<GateSpotTicker>>(_.GetUrl(api, v4, spot, "tickers"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>
    /// Retrieve order book
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="interval">Order depth. 0 means no aggregation is applied. default to 0</param>
    /// <param name="limit">Maximum number of order depth data in asks or bids</param>
    /// <param name="withId">Return order book ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotOrderBook>> GetOrderBookAsync(string symbol, decimal interval = 0.0m, int limit = 10, bool withId = true, CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, object>
        {
            { "currency_pair", symbol },
            { "interval", interval },
            { "limit", limit },
            { "with_id", withId.ToString().ToLower() },
        };

        return _.SendRequestInternal<GateSpotOrderBook>(_.GetUrl(api, v4, spot, "order_book"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>Public RPI depth. Omit optional filters to use the exchange defaults.</summary>
    public Task<RestCallResult<GateSpotOrderBook>> GetRpiOrderBookAsync(string symbol, decimal? interval = null, int? limit = null, bool? withId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("Specify a currency pair", nameof(symbol));
        if (interval < 0) throw new ArgumentOutOfRangeException(nameof(interval));
        if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
        var parameters = new ParameterCollection { { "currency_pair", symbol } };
        parameters.AddOptionalString("interval", interval);
        parameters.AddOptional("limit", limit);
        parameters.AddOptional("with_id", withId?.ToString().ToLowerInvariant());
        return _.SendRequestInternal<GateSpotOrderBook>(_.GetUrl(api, v4, spot, "rpi_order_book"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>
    /// Retrieve market trades
    /// You can use from and to to query by time range, or use last_id by scrolling page. The default behavior is by time range, The query range is the last 30 days.
    /// Scrolling query using last_id is not recommended any more. If last_id is specified, time range query parameters will be ignored.
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list. Default: 100, Minimum: 1, Maximum: 1000</param>
    /// <param name="lastId">Specify list staring point using the id of last record in previous list-query results</param>
    /// <param name="reverse">Whether the id of records to be retrieved should be less than the last_id specified. Default to false.</param>
    /// <param name="page">Page number</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTrade>>> GetTradesAsync(string symbol, DateTime? from = null, DateTime? to = null, int limit = 100, long? lastId = null, bool reverse = false, int page = 1, CancellationToken ct = default)
        => GetTradesAsync(new GateSpotTradeQueryRequest
        {
            Symbol = symbol,
            From = from,
            To = to,
            Limit = limit,
            LastId = lastId?.ToString(),
            Reverse = reverse,
            Page = page,
        }, ct);

    /// <summary>
    /// Retrieve market trades
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTrade>>> GetTradesAsync(GateSpotTradeQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Symbol)) throw new ArgumentException("Currency pair is required.", nameof(request.Symbol));
        var limit = request.Limit ?? 100;
        ValidateTradePagination(limit, request.Page);
        var parameters = new ParameterCollection
        {
            { "currency_pair", request.Symbol },
            { "limit", limit },
        };
        parameters.AddOptional("reverse", request.Reverse?.ToString().ToLowerInvariant());
        parameters.AddOptional("page", request.Page);
        parameters.AddOptionalSeconds("from", request.From);
        parameters.AddOptionalSeconds("to", request.To);
        parameters.AddOptional("last_id", request.LastId);

        return _.SendRequestInternal<List<GateSpotTrade>>(_.GetUrl(api, v4, spot, "trades"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>
    /// Retrieve private trades
    /// You can use from and to to query by time range, or use last_id by scrolling page. The default behavior is by time range, The query range is the last 30 days.
    /// Scrolling query using last_id is not recommended any more. If last_id is specified, time range query parameters will be ignored.
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="limit">Maximum number of records to be returned in a single list. Default: 100, Minimum: 1, Maximum: 1000</param>
    /// <param name="lastId">Specify list staring point using the id of last record in previous list-query results</param>
    /// <param name="reverse">Whether the id of records to be retrieved should be less than the last_id specified. Default to false.</param>
    /// <param name="page">Page number</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPrivateTrade>>> GetPrivateTradesAsync(string symbol, DateTime? from = null, DateTime? to = null, int limit = 100, long? lastId = null, bool reverse = false, int page = 1, CancellationToken ct = default)
        => GetPrivateTradesAsync(new GateSpotTradeQueryRequest
        {
            Symbol = symbol,
            From = from,
            To = to,
            Limit = limit,
            LastId = lastId?.ToString(),
            Reverse = reverse,
            Page = page,
        }, ct);

    /// <summary>
    /// Retrieve private trades
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPrivateTrade>>> GetPrivateTradesAsync(GateSpotTradeQueryRequest request, CancellationToken ct = default)
    {
        var limit = request.Limit ?? 100;
        limit.ValidateIntBetween(nameof(request.Limit), 1, 1000);
        var parameters = new ParameterCollection
        {
            { "currency_pair", request.Symbol },
            { "limit", limit },
        };
        parameters.AddOptional("reverse", request.Reverse);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptionalSeconds("from", request.From);
        parameters.AddOptionalSeconds("to", request.To);
        parameters.AddOptional("last_id", request.LastId);

        return _.SendRequestInternal<List<GateSpotPrivateTrade>>(_.GetUrl(api, v4, spot, "trades"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Market candlesticks
    /// Maximum of 1000 points can be returned in a query. Be sure not to exceed the limit when specifying from, to and interval
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="interval">Interval time between data points. Note that 30d means 1 natual month, not 30 days</param>
    /// <param name="from">Start time of candlesticks, formatted in Unix timestamp in seconds. Default toto - 100 * interval if not specified</param>
    /// <param name="to">End time of candlesticks, formatted in Unix timestamp in seconds. Default to current time</param>
    /// <param name="limit">Maximum recent data points to return. limit is conflicted with from and to. If either from or to is specified, request will be rejected.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotCandlestick>>> GetCandlesticksAsync(string symbol, GateSpotCandlestickInterval interval, DateTime? from = null, DateTime? to = null, int limit = 100, CancellationToken ct = default)
        => GetCandlesticksAsync(new GateSpotCandlestickQueryRequest
        {
            Symbol = symbol,
            Interval = interval,
            From = from,
            To = to,
            Limit = limit,
        }, ct);

    /// <summary>
    /// Market candlesticks
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotCandlestick>>> GetCandlesticksAsync(GateSpotCandlestickQueryRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.Add("currency_pair", request.Symbol);
        parameters.AddEnum("interval", request.Interval);
        parameters.AddOptionalSeconds("from", request.From);
        parameters.AddOptionalSeconds("to", request.To);
        if (!request.From.HasValue && !request.To.HasValue) parameters.AddOptional("limit", request.Limit ?? 100);

        return _.SendRequestInternal<List<GateSpotCandlestick>>(_.GetUrl(api, v4, spot, "candlesticks"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>
    /// Query a batch of user trading fee rates
    /// </summary>
    /// <param name="symbols">A request can only query up to 50 currency pairs</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<Dictionary<string, GateSpotUserTradingFee>>> GetUserFeeRatesAsync(IEnumerable<string> symbols, CancellationToken ct = default)
    {
        if (symbols.Count() > 50)
            throw new ArgumentException("A request can only query up to 50 currency pairs");

        var parameters = new Dictionary<string, object> {
            { "currency_pairs", string.Join(",", symbols) }
        };

        return _.SendRequestInternal<Dictionary<string, GateSpotUserTradingFee>>(_.GetUrl(api, v4, spot, "batch_fee"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// List spot accounts.
    /// The P2P Merchant "Query spot balance" guide entry reuses this Spot endpoint and does not define a separate P2P contract.
    /// </summary>
    /// <param name="currency">Currency name</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotBalance>>> GetBalancesAsync(string currency = null, CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, object>();
        parameters.AddOptionalParameter("currency", currency);

        return _.SendRequestInternal<List<GateSpotBalance>>(_.GetUrl(api, v4, spot, "accounts"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Query spot account transaction history
    /// Record query time range cannot exceed 30 days.
    /// When using limit&amp;page pagination to retrieve data, the maximum number of pages is 100,000, that is, limit* (page - 1) &lt;= 100,000.
    /// </summary>
    /// <param name="currency">Query by specified currency name</param>
    /// <param name="type">Query by specified account change type. If not specified, all change types will be included.</param>
    /// <param name="code">Specify account change code for query. If not specified, all change types are included. This parameter has higher priority than type</param>
    /// <param name="from">Start timestamp for the query</param>
    /// <param name="to">End timestamp for the query, defaults to current time if not specified</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">Maximum number of records returned in a single list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTransaction>>> GetTransactionHistoryAsync(
        string currency = null,
        string type = null,
        string code = null,
        long? from = null,
        long? to = null,
        int page = 1,
        int limit = 100,
        CancellationToken ct = default)
    {
        var parameters = new ParameterCollection()
        {
            { "page", page },
            { "limit", limit },
        };
        ValidateAccountBook(from, to, page, limit);
        parameters.AddOptional("currency", currency);
        parameters.AddOptional("type", type);
        parameters.AddOptional("code", code);
        parameters.AddOptional("from", from);
        parameters.AddOptional("to", to);

        return _.SendRequestInternal<List<GateSpotTransaction>>(_.GetUrl(api, v4, spot, "account_book"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Query spot account transaction history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTransaction>>> GetTransactionHistoryAsync(GateSpotTransactionHistoryQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var from = GateFuturesRequestTime.Seconds(request.From);
        var to = GateFuturesRequestTime.Seconds(request.To);
        ValidateAccountBook(from, to, request.Page, request.Limit);
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency", request.Currency);
        parameters.AddOptional("type", request.Type);
        parameters.AddOptional("code", request.Code);
        parameters.AddOptional("from", from);
        parameters.AddOptional("to", to);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);

        return _.SendRequestInternal<List<GateSpotTransaction>>(_.GetUrl(api, v4, spot, "account_book"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Create a batch of orders. All items must pass the same placement checks as single orders before submission.
    /// 
    /// Batch orders requirements:
    /// A distinct custom order ID (text) is required for every placement in the batch.
    /// At most 4 currency pairs, maximum 10 orders each, are allowed in one request
    /// No mixture of spot orders and margin orders, i.e. account must be identical for all orders
    /// </summary>
    /// <param name="requests">Orders to submit together.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Rows in server order. Success confirms correlation, not acceptance of every item.
    /// Check each Succeeded flag. Conflicting choices retain rows for reconciliation; malformed choices return no rows.</returns>
    /// <exception cref="ArgumentException">Invalid batch; no request is sent.</exception>
    public Task<RestCallResult<List<GateSpotBatchOrder>>> PlaceOrdersAsync(IEnumerable<GateSpotOrderRequest> requests, CancellationToken ct = default)
    {
        if (requests == null) throw new ArgumentNullException(nameof(requests));
        var orders = requests.Take(41).Select(o => o == null ? null : o with { }).ToList();
        if (orders.Count == 0) throw new ArgumentException("At least one order is required.", nameof(requests));
        if (orders.Select(x => x?.Account).Distinct().Count() != 1)
            throw new ArgumentException("All batch orders must use the same account type.", nameof(requests));
        var markets = orders.GroupBy(x => x?.Symbol).ToList();
        if (markets.Count > 4 || markets.Any(x => x.Count() > 10))
            throw new ArgumentException("A batch supports at most four currency pairs and ten orders per pair.", nameof(requests));
        var pending = new Dictionary<string, GateSpotOrderRequest>(StringComparer.Ordinal);
        foreach (var order in orders)
        {
            ValidateOrderRequest(order, batch: true);
            if (pending.ContainsKey(order.ClientOrderId))
                throw new ArgumentException("Each order in a batch must have a unique custom order ID.", nameof(requests));
            pending.Add(order.ClientOrderId, order);
        }
        return SendBatchPlacementAsync(orders, pending, ct);
    }

    private async Task<RestCallResult<List<GateSpotBatchOrder>>> SendBatchPlacementAsync(
        List<GateSpotOrderRequest> orders, Dictionary<string, GateSpotOrderRequest> pending, CancellationToken ct)
    {
        var parameters = new ParameterCollection();
        parameters.SetBody(orders);
        var serializer = GateOrderIdentity.CreateSerializer();
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, spot, "batch_orders"),
            HttpMethod.Post, ct, true, bodyParameters: parameters, deserializer: serializer).ConfigureAwait(false);
        if (!result.Success && result.Error is not DeserializeError) return result.As<List<GateSpotBatchOrder>>(null);
        try
        {
            if (!result.Success || GateSensitiveEnvelopeConverter.ReadToken(result, serializer) is not JArray rows)
                return InvalidPlacement<List<GateSpotBatchOrder>>(result);

            var matched = rows.Count == pending.Count;
            var seen = new HashSet<long>();
            foreach (var item in rows)
            {
                if (item is not JObject row || !ValidPlacementRow(row) || !ValidBatchRow(row)
                    || row["succeeded"]?.Type != JTokenType.Boolean)
                    return InvalidPlacement<List<GateSpotBatchOrder>>(result);

                var id = (long?)row["id"];
                var orderId = (long?)row["order_id"];
                if ((id.HasValue && orderId.HasValue && id != orderId)
                    || ((bool)row["succeeded"] && (id ?? orderId) == null))
                    return InvalidPlacement<List<GateSpotBatchOrder>>(result);

                var text = (string)row["text"];
                if (text == null || !pending.TryGetValue(text, out var order) || !MatchesPlacement(row, order))
                    matched = false;
                else
                    pending.Remove(text);
                if ((id ?? orderId) is long number && !seen.Add(number)) matched = false;
                GateOrderIdentity.PrepareTimestamps(row);
            }

            var response = result.As(rows.ToObject<List<GateSpotBatchOrder>>(serializer));
            return matched ? response : PlacementMismatch(response);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException or InvalidCastException)
        {
            return InvalidPlacement<List<GateSpotBatchOrder>>(result);
        }
    }

    /// <summary>
    /// List all open orders
    /// List open orders in all currency pairs.
    /// Note that pagination parameters affect record number in each currency pair's open order list. No pagination is applied to the number of currency pairs returned. All currency pairs with open orders will be returned.
    /// Spot,portfolio and margin orders are returned by default. To list cross margin orders, account must be set to cross_margin
    /// </summary>
    /// <param name="account"></param>
    /// <param name="page"></param>
    /// <param name="limit"></param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOpenOrders>>> GetOpenOrdersAsync(GateSpotAccountType? account = null, int page = 1, int limit = 100, CancellationToken ct = default)
        => GetOpenOrdersAsync(new GateSpotOpenOrdersRequest
        {
            Account = account,
            Page = page,
            Limit = limit,
        }, ct);

    /// <summary>
    /// List all open orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOpenOrders>>> GetOpenOrdersAsync(GateSpotOpenOrdersRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Page <= 0 || request.Limit <= 0) throw new ArgumentException("Invalid pagination", nameof(request));
        var parameters = new ParameterCollection();
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);
        parameters.AddOptionalEnum("account", request.Account);


        return _.SendRequestInternal<List<GateSpotOpenOrders>>(_.GetUrl(api, v4, spot, "open_orders"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Close position when cross-currency is disabled
    /// Currently, only cross-margin accounts are supported to close position when cross currencies are disabled. Maximum buy quantity = (unpaid principal and interest - currency balance - the amount of the currency in the order book) / 0.998
    /// </summary>
    /// <param name="request">Requests</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotOrder>> CloseLiquidatedPositionsAsync(GateSpotCloseRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Symbol)) throw new ArgumentException("Currency pair is required", nameof(request));
        ExchangeHelpers.ValidateClientOrderId(request.ClientOrderId, true);

        var parameters = new ParameterCollection()
        {
            { "currency_pair", request.Symbol },
        };
        parameters.AddString("price", request.Price);
        parameters.AddString("amount", request.Amount);
        parameters.AddOptional("text", request.ClientOrderId);
        parameters.AddOptionalEnum("action_mode", request.ProcessingMode);

        return _.SendRequestInternal<GateSpotOrder>(_.GetUrl(api, v4, spot, "cross_liquidate_orders"), HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Create an order
    /// 
    /// Use spot, margin or unified to select the account. Margin auto borrowing uses POST /margin/uni/loans;
    /// isolated-margin repayment is account-level, while unified auto_repay applies to this order only.
    /// Open orders finish as closed when fully filled or cancelled when cancelled; auto repayment occurs on completion.
    /// Iceberg quantities must not hide the entire order; hidden fills pay taker fees. Use stp_act for self-trade prevention.
    /// Use the request overload and TradeQuote to select an actual quote currency in a unified market.
    /// </summary>
    /// <param name="account">Spot, margin or unified account. CrossMargin is retained for compatibility.</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="type">Order Type</param>
    /// <param name="side">Order side</param>
    /// <param name="timeInForce">Time in force</param>
    /// <param name="amount">Positive amount in the actual quote currency for market buys, otherwise in the base currency.</param>
    /// <param name="price">Positive price required for limit orders. Omit for market orders.</param>
    /// <param name="iceberg">Amount to display for the iceberg order. Null or 0 for normal orders. Hiding all amount is not supported.</param>
    /// <param name="autoBorrow">Used in margin or cross margin trading to allow automatic loan of insufficient amount if balance is not enough.</param>
    /// <param name="autoRepay">Enable or disable automatic repayment for automatic borrow loan generated by cross margin order. Default is disabled. Note that:</param>
    /// <param name="clientOrderId">User defined information. If not empty, must follow the rules below:</param>
    /// <param name="stpAction">Self-Trading Prevention Action. Users can use this field to set self-trade prevetion strategies</param>
    /// <param name="actionMode">Processing Mode</param>
    /// <param name="slippage">Maximum accepted slippage ratio for Spot market orders</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>An acknowledgement is not a fill. Conflicting choices retain the order for reconciliation;
    /// malformed choices return no order. Verify the outcome before retrying.</returns>
    public Task<RestCallResult<GateSpotOrder>> PlaceOrderAsync(
        string symbol,
        GateSpotAccountType account,
        GateSpotOrderType type,
        GateSpotOrderSide side,
        GateSpotTimeInForce timeInForce,
        decimal amount,
        decimal? price = null,
        decimal? iceberg = null,
        bool? autoBorrow = null,
        bool? autoRepay = null,
        string clientOrderId = null,
        GateSpotSelfTradeAction? stpAction = null,
        GateSpotActionMode? actionMode = null,
        decimal? slippage = null,
        CancellationToken ct = default)
        => PlaceOrderAsync(new GateSpotOrderRequest
        {
            Account = account,
            Symbol = symbol,
            Type = type,
            Side = side,
            TimeInForce = timeInForce,
            Amount = amount,
            Price = price,
            Iceberg = iceberg,
            AutoBorrow = autoBorrow,
            AutoRepay = autoRepay,
            ClientOrderId = clientOrderId,
            SelfTradeAction = stpAction,
            ActionMode = actionMode,
            Slippage = slippage,
        }, ct);

    /// <summary>
    /// Create an order
    /// 
    /// Use spot, margin or unified to select the account. Margin auto borrowing uses POST /margin/uni/loans;
    /// isolated-margin repayment is account-level, while unified auto_repay applies to this order only.
    /// Open orders finish as closed when fully filled or cancelled when cancelled; auto repayment occurs on completion.
    /// Iceberg quantities must not hide the entire order; hidden fills pay taker fees. Use stp_act for self-trade prevention.
    /// TradeQuote selects the actual quote currency in a unified market; it is never inferred from Symbol.
    /// </summary>
    /// <param name="request">Select an account, type, side and positive amount. Limit orders require a positive price.
    /// Market orders reject price and TP/SL settings.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>An acknowledgement is not a fill. Conflicting choices retain the order for reconciliation;
    /// malformed choices return no order. Verify the outcome before retrying.</returns>
    /// <exception cref="ArgumentException">Invalid order; no request is sent.</exception>
    public Task<RestCallResult<GateSpotOrder>> PlaceOrderAsync(GateSpotOrderRequest request, CancellationToken ct = default)
    {
        // Compare the response with the submitted values, not later changes to the caller's DTO.
        request = request == null ? null : request with { };
        ValidateOrderRequest(request);

        var parameters = new ParameterCollection()
        {
            { "currency_pair", request.Symbol },
        };
        parameters.AddOptional("text", request.ClientOrderId);
        parameters.AddOptional("trade_quote", request.TradeQuote);
        parameters.AddEnum("type", request.Type);
        parameters.AddEnum("account", request.Account);
        parameters.AddEnum("side", request.Side);
        parameters.AddString("amount", request.Amount);
        parameters.AddOptionalString("price", request.Price);
        parameters.AddOptionalEnum("time_in_force", request.TimeInForce);
        parameters.AddOptionalString("iceberg", request.Iceberg);
        parameters.AddOptionalString("slippage", request.Slippage);
        parameters.AddOptional("auto_borrow", request.AutoBorrow);
        parameters.AddOptional("auto_repay", request.AutoRepay);
        parameters.AddOptionalEnum("stp_act", request.SelfTradeAction);
        parameters.AddOptionalEnum("action_mode", request.ActionMode);
        parameters.AddOptional("stop_profit", request.StopProfit);
        parameters.AddOptional("stop_loss", request.StopLoss);
        parameters.AddOptional("use_earn", request.UseEarn);
        parameters.AddOptional("rpi_taker_access", request.RpiTakerAccess);

        return SendPlacementAsync(request, parameters, ct);
    }

    private async Task<RestCallResult<GateSpotOrder>> SendPlacementAsync(
        GateSpotOrderRequest order, ParameterCollection parameters, CancellationToken ct)
    {
        var serializer = GateOrderIdentity.CreateSerializer();
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, spot, "orders"), HttpMethod.Post, ct,
            true, bodyParameters: parameters, deserializer: serializer).ConfigureAwait(false);
        if (!result.Success && result.Error is not DeserializeError) return result.As<GateSpotOrder>(null);
        try
        {
            if (!result.Success || GateSensitiveEnvelopeConverter.ReadObject(result, serializer) is not JObject row
                || !ValidPlacementRow(row)
                || !GateOrderIdentity.TryRead(row["id"], out long _)
                || row["order_id"] != null || row["succeeded"] != null || row["label"] != null || row["message"] != null)
                return InvalidPlacement<GateSpotOrder>(result);

            GateOrderIdentity.PrepareTimestamps(row);
            var response = result.As(row.ToObject<GateSpotOrder>(serializer));
            var matches = string.IsNullOrEmpty(order.ClientOrderId) || order.ClientOrderId == response.Data.ClientOrderId;
            return matches && MatchesPlacement(row, order) ? response : PlacementMismatch(response);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException or InvalidCastException)
        {
            return InvalidPlacement<GateSpotOrder>(result);
        }
    }

    private static RestCallResult<T> InvalidPlacement<T>(RestCallResult<JToken> result) where T : class
        => result.AsError<T>(new DeserializeError("Invalid Spot placement response; reconcile before retrying", null));

    private static RestCallResult<T> PlacementMismatch<T>(RestCallResult<T> result) where T : class
        => new(result.Request, result.Response, result.Data, result.Raw,
            new DeserializeError("Spot order identity or submitted terms not confirmed; reconcile before retrying", null));

    private static bool ValidPlacementRow(JObject row)
        => !GateSensitiveEnvelopeConverter.HasUnexpectedNames(row)
            && !row.Properties().Any(p => p.Name.Any(char.IsControl))
            && row["text"]?.Type is null or JTokenType.String or JTokenType.Null
            && row["trade_quote"]?.Type is null or JTokenType.String or JTokenType.Null
            && row["success"] == null && row["code"] == null && row["error"] == null && row["data"] == null
            && ValidPlacementChoices(row)
            && ValidPlacementNumber(row["amount"]) && ValidPlacementNumber(row["price"], optional: true);

    // Validate before binding: MapConverter and Json.NET can turn bad tokens into real choices.
    private static bool ValidPlacementChoices(JObject row)
        => (row["currency_pair"] == null || row["currency_pair"] is JValue { Value: string pair } && !string.IsNullOrWhiteSpace(pair))
            && (row["account"] == null || row["account"] is JValue { Value: "spot" or "margin" or "cross_margin" or "unified" })
            && (row["type"] == null || row["type"] is JValue { Value: "limit" or "market" })
            && (row["side"] == null || row["side"] is JValue { Value: "buy" or "sell" })
            && (row["stp_id"] == null || row["stp_id"] is JValue { Value: long id } && id >= 0)
            && (row["time_in_force"] == null || row["time_in_force"] is JValue { Value: "gtc" or "ioc" or "poc" or "fok" })
            && (row["stp_act"] == null || row["stp_act"] is JValue { Value: "-" or "cn" or "co" or "cb" })
            && (row["action_mode"] == null || row["action_mode"] is JValue { Value: "ACK" or "RESULT" or "FULL" })
            && row["auto_borrow"]?.Type is null or JTokenType.Boolean
            && row["auto_repay"]?.Type is null or JTokenType.Boolean
            && row["use_earn"]?.Type is null or JTokenType.Boolean or JTokenType.Null
            && row["rpi_taker_access"]?.Type is null or JTokenType.Boolean
            && row["gt_discount"]?.Type is null or JTokenType.Boolean;

    // Json.NET would accept thousands separators and round over-precise strings during binding.
    private static bool ValidPlacementNumber(JToken token, bool optional = false)
    {
        if (token == null) return true; // Reduced acknowledgements can omit order fields.
        if (token.Type == JTokenType.Null) return optional;
        if (token.Type != JTokenType.String) return false;
        var text = (string)token;
        return (optional && text == "") || GateFuturesOrderDecimalStringConverter.TryParseExact(text, out decimal _);
    }

    // ACK can omit order details. Never infer a match from CLR enum defaults.
    private static bool MatchesPlacement(JObject row, GateSpotOrderRequest order)
    {
        bool Matches(string name, string value) => row[name] == null
            || row[name].Type == JTokenType.String && (string)row[name] == value;

        // Missing flags are allowed. A returned null for use_earn cannot confirm an explicit choice.
        bool MatchesFlag(string name, bool? selected) => row[name] == null
            || (row[name].Type == JTokenType.Null ? !selected.HasValue : (bool)row[name] == (selected ?? false));

        var timeInForce = order.TimeInForce ?? (order.Type == GateSpotOrderType.Market
            ? GateSpotTimeInForce.ImmediateOrCancel : GateSpotTimeInForce.GoodTillCancelled);
        return Matches("currency_pair", order.Symbol) && Matches("side", MapConverter.GetString(order.Side))
            && Matches("type", MapConverter.GetString(order.Type)) && Matches("account", MapConverter.GetString(order.Account))
            && (order.TradeQuote == null || Matches("trade_quote", order.TradeQuote))
            && Matches("time_in_force", MapConverter.GetString(timeInForce))
            && (order.SelfTradeAction.HasValue
                ? Matches("stp_act", MapConverter.GetString(order.SelfTradeAction.Value))
                : Matches("stp_act", "-") || Matches("stp_act", "cn"))
            && Matches("action_mode", MapConverter.GetString(order.ActionMode ?? GateSpotActionMode.Full))
            && MatchesFlag("auto_borrow", order.AutoBorrow) && MatchesFlag("auto_repay", order.AutoRepay)
            && MatchesFlag("use_earn", order.UseEarn) && MatchesFlag("rpi_taker_access", order.RpiTakerAccess);
    }

    private static bool ValidBatchRow(JObject row)
        => row["succeeded"]?.Type is null or JTokenType.Boolean
            && row["label"]?.Type is null or JTokenType.String or JTokenType.Null
            && row["message"]?.Type is null or JTokenType.String or JTokenType.Null
            && ((bool?)row["succeeded"] != true || string.IsNullOrEmpty((string)row["label"]) && string.IsNullOrEmpty((string)row["message"]))
            && (row["id"] == null || GateOrderIdentity.TryRead(row["id"], out long _))
            && (row["order_id"] == null || GateOrderIdentity.TryRead(row["order_id"], out long _));

    /// <summary>
    /// List orders
    /// Spot, portfolio and margin orders are returned by default. If cross margin orders are needed, account must be set to cross_margin
    /// When status is open, i.e., listing open orders, only pagination parameters page and limit are supported and limit cannot be larger than 100. Query by side and time range parameters from and to are not supported.
    /// When status is finished, i.e., listing finished orders, pagination parameters, time range parameters from and to, and side parameters are all supported. Time range parameters are handled as order finish time.
    /// </summary>
    /// <param name="symbol">Retrieve results with specified currency pair. It is required for open orders, but optional for finished ones.</param>
    /// <param name="status">List orders based on status</param>
    /// <param name="account">Specify operation account. Default to spot ,portfolio and margin account if not specified. Set to cross_margin to operate against margin account. Portfolio margin account must set to cross_margin only</param>
    /// <param name="side">All bids or asks. Both included if not specified</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">Maximum number of records to be returned. If status is open, maximum of limit is 100</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOrder>>> GetOrdersAsync(
        string symbol,
        GateSpotOrderQueryStatus status,
        GateSpotAccountType account,
        GateSpotOrderSide side,
        DateTime from,
        DateTime to,
        int page = 1,
        int limit = 100,
        CancellationToken ct = default)
        => GetOrdersAsync(new GateSpotOrderQueryRequest
        {
            Symbol = symbol,
            Status = status,
            Account = account,
            Side = side,
            From = from,
            To = to,
            Page = page,
            Limit = limit,
        }, ct);

    /// <summary>
    /// List orders
    /// Spot, portfolio and margin orders are returned by default. If cross margin orders are needed, account must be set to cross_margin
    /// When status is open, i.e., listing open orders, only pagination parameters page and limit are supported and limit cannot be larger than 100. Query by side and time range parameters from and to are not supported.
    /// When status is finished, i.e., listing finished orders, pagination parameters, time range parameters from and to, and side parameters are all supported. Time range parameters are handled as order finish time.
    /// </summary>
    /// <param name="symbol">Retrieve results with specified currency pair. It is required for open orders, but optional for finished ones.</param>
    /// <param name="status">List orders based on status</param>
    /// <param name="account">Specify operation account. Default to spot ,portfolio and margin account if not specified. Set to cross_margin to operate against margin account. Portfolio margin account must set to cross_margin only</param>
    /// <param name="side">All bids or asks. Both included if not specified</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">Maximum number of records to be returned. If status is open, maximum of limit is 100</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOrder>>> GetOrdersAsync(
        string symbol,
        GateSpotOrderQueryStatus status,
        GateSpotAccountType? account = null,
        GateSpotOrderSide? side = null,
        long? from = null,
        long? to = null,
        int page = 1,
        int limit = 100,
        CancellationToken ct = default)
    {
        ValidateOrderQuery(symbol, status, side, from, to, page, limit);
        var parameters = new ParameterCollection { { "page", page }, { "limit", limit } };
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptionalEnum("status", status);
        parameters.AddOptionalEnum("account", account);
        parameters.AddOptionalEnum("side", side);
        parameters.AddOptional("from", from);
        parameters.AddOptional("to", to);

        return _.SendRequestInternal<List<GateSpotOrder>>(_.GetUrl(api, v4, spot, "orders"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// List orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOrder>>> GetOrdersAsync(GateSpotOrderQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var from = GateFuturesRequestTime.Seconds(request.From);
        var to = GateFuturesRequestTime.Seconds(request.To);
        ValidateOrderQuery(request.Symbol, request.Status, request.Side, from, to, request.Page, request.Limit);
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", request.Symbol);
        parameters.AddEnum("status", request.Status);
        parameters.AddOptionalEnum("account", request.Account);
        parameters.AddOptionalEnum("side", request.Side);
        parameters.AddOptional("from", from);
        parameters.AddOptional("to", to);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);

        return _.SendRequestInternal<List<GateSpotOrder>>(_.GetUrl(api, v4, spot, "orders"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Cancel matching open orders. Omitted currency pair, account or side filters broaden the cancellation scope.
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="account">Specify account type:</param>
    /// <param name="side">All bids or asks. Both included if not specified</param>
    /// <param name="actionMode">Processing Mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotOrder>>> CancelOrdersAsync(
        string symbol = null,
        GateSpotOrderSide? side = null,
        GateSpotAccountType? account = null,
        GateSpotActionMode? actionMode = null,
        CancellationToken ct = default)
        => CancelOrdersAsync(new GateSpotCancelOrdersRequest
        {
            Symbol = symbol,
            Side = side,
            Account = account,
            ActionMode = actionMode,
        }, ct);

    /// <summary>
    /// Cancel matching open orders. In a unified market, TradeQuote restricts cancellation to that actual quote currency.
    /// If omitted, all quotes matching the other filters are included. Inspect each response's Succeeded and error fields.
    /// </summary>
    /// <param name="request">Cancellation filters. An empty request targets all eligible open orders.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Per-order results, not a blanket guarantee of cancellation.</returns>
    public Task<RestCallResult<List<GateSpotOrder>>> CancelOrdersAsync(GateSpotCancelOrdersRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        ValidateTradeQuote(request.TradeQuote);
        if (request.Symbol != null && string.IsNullOrWhiteSpace(request.Symbol))
            throw new ArgumentException("Supply a non-empty currency pair or null to explicitly omit the filter.", nameof(request.Symbol));
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", request.Symbol);
        parameters.AddOptionalEnum("side", request.Side);
        parameters.AddOptionalEnum("account", request.Account);
        parameters.AddOptionalEnum("action_mode", request.ActionMode);
        parameters.AddOptional("trade_quote", request.TradeQuote);

        return _.SendRequestInternal<List<GateSpotOrder>>(_.GetUrl(api, v4, spot, "orders"), HttpMethod.Delete, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Cancel a batch of orders with an ID list
    /// Multiple currency pairs can be specified, but maximum 20 orders are allowed per request
    /// </summary>
    /// <param name="requests">Request List</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotCancelOrder>>> CancelOrdersAsync(IEnumerable<GateSpotCancelRequest> requests, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.SetBody(requests);

        return _.SendRequestInternal<List<GateSpotCancelOrder>>(_.GetUrl(api, v4, spot, "cancel_batch_orders"), HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Get a single order
    /// Spot, portfolio and margin orders are queried by default. If cross margin orders are needed or portfolio margin account are used, account must be set to cross_margin.
    /// </summary>
    /// <param name="symbol">Specify the transaction pair to query. If you are querying pending order records, this field is required. If you are querying traded records, this field can be left blank.</param>
    /// <param name="orderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="clientOrderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="account">Specify operation account. Default to spot ,portfolio and margin account if not specified. Set to cross_margin to operate against margin account. Portfolio margin account must set to cross_margin only</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<GateSpotOrder>> GetOrderAsync(
        string symbol,
        long? orderId = null,
        string clientOrderId = null,
        GateSpotAccountType? account = null,
        CancellationToken ct = default)
    {
        var oid = OrderIdentity(orderId, clientOrderId);
        if (!orderId.HasValue && string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("A pending order requires a pair", nameof(symbol));
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptionalEnum("account", account);

        return _.SendSingleOrderAsync<GateSpotOrder>(_.GetUrl(api, v4, spot, "orders".AppendPath(oid)), HttpMethod.Get, ct, orderId, clientOrderId, queryParameters: parameters);
    }

    /// <summary>
    /// Amend an order
    /// By default, the orders of spot, portfolio and margin account are updated. If you need to modify orders of the cross-margin account, you must specify account as cross_margin. For portfolio margin account, only cross_margin account is supported.
    /// Currently, both request body and query support currency_pair and account parameter passing, but request body has higher priority
    /// Use the request overload for take-profit and stop-loss amendments.
    /// Regarding rate limiting: modify order and create order sharing rate limiting rules. Regarding matching priority: Only reducing the quantity without modifying the priority of matching, altering the price or increasing the quantity will adjust the priority to the new price at the end Note: If the modified amount is less than the fill amount, the order will be cancelled.
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="orderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="clientOrderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="amount">Specify operation account. Default to spot ,portfolio and margin account if not specified. Set to cross_margin to operate against margin account. Portfolio margin account must set to cross_margin only</param>
    /// <param name="price">New order price. amount and Price must specify one of them"</param>
    /// <param name="account">指定查询账户。</param>
    /// <param name="amendText">Custom info during amending order</param>
    /// <param name="actionMode">Processing Mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<GateSpotOrder>> AmendOrderAsync(
        string symbol = null,
        long? orderId = null,
        string clientOrderId = null,
        decimal? amount = null,
        decimal? price = null,
        string amendText = null,
        GateSpotAccountType? account = null,
        GateSpotActionMode? actionMode = null,
        CancellationToken ct = default)
        => AmendOrderInternalAsync(
            symbol,
            orderId,
            clientOrderId,
            amount?.ToString(CultureInfo.InvariantCulture),
            price?.ToString(CultureInfo.InvariantCulture),
            amendText,
            account,
            actionMode,
            null,
            null,
            ct);

    /// <summary>
    /// Amend an order
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotOrder>> AmendOrderAsync(GateSpotAmendRequest request, CancellationToken ct = default)
        => AmendOrderInternalAsync(
            (request ?? throw new ArgumentNullException(nameof(request))).Symbol,
            request.OrderId,
            request.ClientOrderId,
            request.Amount,
            request.Price,
            request.AmendText,
            request.Account,
            request.ActionMode,
            request.StopProfit,
            request.StopLoss,
            ct);

    private Task<RestCallResult<GateSpotOrder>> AmendOrderInternalAsync(
        string symbol,
        long? orderId,
        string clientOrderId,
        string amount,
        string price,
        string amendText,
        GateSpotAccountType? account,
        GateSpotActionMode? actionMode,
        GateSpotOrderTpsl stopProfit,
        GateSpotOrderTpsl stopLoss,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("Currency pair is required", nameof(symbol));
        if (string.IsNullOrWhiteSpace(amount) && string.IsNullOrWhiteSpace(price))
            throw new ArgumentException("Specify amount or price when amending a single order");
        if (amendText?.Count(c => !char.IsLowSurrogate(c)) > 31)
            throw new ArgumentException("Specify at most 31 characters of amend_text", nameof(amendText));
        var oid = OrderIdentity(orderId, clientOrderId);
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptionalEnum("account", account);
        parameters.AddOptional("amount", amount);
        parameters.AddOptional("price", price);
        parameters.AddOptional("amend_text", amendText);
        parameters.AddOptionalEnum("action_mode", actionMode);
        parameters.AddOptional("stop_profit", stopProfit);
        parameters.AddOptional("stop_loss", stopLoss);

        var uri = _.GetUrl(api, v4, spot, "orders".AppendPath(oid));
        return _.SendSingleOrderAsync<GateSpotOrder>(uri, new HttpMethod("PATCH"), ct, orderId, clientOrderId, bodyParameters: parameters);
    }

    /// <summary>
    /// Cancel a single order
    /// Spot,portfolio and margin orders are cancelled by default. If trying to cancel cross margin orders or portfolio margin account are used, account must be set to cross_margin
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="orderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="clientOrderId">Order ID returned, or user custom ID(i.e., text field).</param>
    /// <param name="account">Specify operation account. Default to spot ,portfolio and margin account if not specified. Set to cross_margin to operate against margin account. Portfolio margin account must set to cross_margin only</param>
    /// <param name="actionMode">Processing Mode</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<GateSpotOrder>> CancelOrderAsync(
        string symbol,
        long? orderId = null,
        string clientOrderId = null,
        GateSpotAccountType? account = null,
        GateSpotActionMode? actionMode = null,
        CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptionalEnum("account", account);
        parameters.AddOptionalEnum("action_mode", actionMode);

        if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("Currency pair is required", nameof(symbol));
        var oid = OrderIdentity(orderId, clientOrderId);
        return _.SendSingleOrderAsync<GateSpotOrder>(_.GetUrl(api, v4, spot, "orders".AppendPath(oid)), HttpMethod.Delete, ct, orderId, clientOrderId, queryParameters: parameters);
    }

    /// <summary>
    /// List personal trading history
    /// Queries spot, unified and isolated-margin transaction records. The account filter is deprecated by Gate and retained for compatibility.
    /// You can also set from and(or) to to query by time range. If you don't specify from and/or to parameters, only the last 7 days of data will be retured. The range of from and to is not alloed to exceed 30 days. Time range parameters are handled as order finish time.
    /// </summary>
    /// <param name="account">Deprecated by Gate; retained for compatibility.</param>
    /// <param name="symbol">Retrieve results with specified currency pair</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">Maximum number of records to be returned in a single list. Default: 100, Minimum: 1, Maximum: 1000</param>
    /// <param name="orderId">Filter trades with specified order ID. currency_pair is also required if this field is present</param>
    /// <param name="clientOrderId">Filter trades with specified order ID. currency_pair is also required if this field is present</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<List<GateSpotTradeHistory>>> GetTradeHistoryAsync(
        GateSpotAccountType account,
        string symbol,
        DateTime from,
        DateTime to,
        int page = 1,
        int limit = 100,
        long? orderId = null,
        string clientOrderId = null,
        CancellationToken ct = default)
        => GetTradeHistoryAsync(new GateSpotTradeHistoryQueryRequest
        {
            Account = account,
            Symbol = symbol,
            From = from,
            To = to,
            Page = page,
            Limit = limit,
            OrderId = orderId,
            ClientOrderId = clientOrderId,
        }, ct);

    /// <summary>
    /// List personal trading history
    /// Queries spot, unified and isolated-margin transaction records. The account filter is deprecated by Gate and retained for compatibility.
    /// You can also set from and(or) to to query by time range. If you don't specify from and/or to parameters, only the last 7 days of data will be retured. The range of from and to is not alloed to exceed 30 days. Time range parameters are handled as order finish time.
    /// </summary>
    /// <param name="account">Deprecated by Gate; retained for compatibility.</param>
    /// <param name="symbol">Retrieve results with specified currency pair</param>
    /// <param name="from">Start timestamp of the query</param>
    /// <param name="to">Time range ending, default to current time</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">Maximum number of records to be returned in a single list. Default: 100, Minimum: 1, Maximum: 1000</param>
    /// <param name="orderId">Filter trades with specified order ID. currency_pair is also required if this field is present</param>
    /// <param name="clientOrderId">Filter trades with specified order ID. currency_pair is also required if this field is present</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<List<GateSpotTradeHistory>>> GetTradeHistoryAsync(
        GateSpotAccountType? account = null,
        string symbol = null,
        long? from = null,
        long? to = null,
        int page = 1,
        int limit = 100,
        long? orderId = null,
        string clientOrderId = null,
        CancellationToken ct = default)
    {
        var oid = orderId != null || !string.IsNullOrEmpty(clientOrderId) ? _.CheckOrderId(orderId, clientOrderId) : null;
        ValidateTradeHistoryQuery(symbol, oid, limit, page, from, to);
        var parameters = new ParameterCollection
        {
            { "page", page },
            { "limit", limit },
        };
        parameters.AddOptionalEnum("account", account);
        parameters.AddOptional("currency_pair", symbol);
        parameters.AddOptional("order_id", oid);
        parameters.AddOptional("from", from);
        parameters.AddOptional("to", to);

        return _.SendRequestInternal<List<GateSpotTradeHistory>>(_.GetUrl(api, v4, spot, "my_trades"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// List personal trading history
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotTradeHistory>>> GetTradeHistoryAsync(GateSpotTradeHistoryQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var oid = request.OrderId != null || !string.IsNullOrEmpty(request.ClientOrderId) ? _.CheckOrderId(request.OrderId, request.ClientOrderId) : null;
        ValidateTradeHistoryQuery(request.Symbol, oid, request.Limit, request.Page, request.From?.ConvertToSeconds(), request.To?.ConvertToSeconds());
        var parameters = new ParameterCollection();
        parameters.AddOptionalEnum("account", request.Account);
        parameters.AddOptional("currency_pair", request.Symbol);
        parameters.AddOptional("order_id", oid);
        parameters.AddOptionalSeconds("from", request.From);
        parameters.AddOptionalSeconds("to", request.To);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);

        return _.SendRequestInternal<List<GateSpotTradeHistory>>(_.GetUrl(api, v4, spot, "my_trades"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Get server current time
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<DateTime>> GetServerTimeAsync(CancellationToken ct = default)
    {
        var result = await _.SendRequestInternal<GateSpotTime>(_.GetUrl(api, v4, spot, "time"), HttpMethod.Get, ct);
        return result.As(result.Data?.Time ?? default);
    }

    /// <summary>
    /// Countdown cancel orders
    /// When the timeout set by the user is reached, if there is no cancel or set a new countdown, the related pending orders will be automatically cancelled. This endpoint can be called repeatedly to set a new countdown or cancel the countdown. For example, call this endpoint at 30s intervals, each countdowntimeout is set to 30s. If this endpoint is not called again within 30 seconds, all pending orders on the specified market will be automatically cancelled, if no market is specified, all market pending orders will be cancelled. If the timeout is set to 0 within 30 seconds, the countdown timer will expire and the cacnel function will be cancelled.
    /// </summary>
    /// <param name="timeout">Countdown time, in seconds</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<DateTime>> CancelAllAsync(
        int timeout,
        string symbol = null,
        CancellationToken ct = default)
        => await CancelAllAsync(new GateSpotCountdownCancelAllRequest
        {
            Timeout = timeout,
            Symbol = symbol,
        }, ct).ConfigureAwait(false);

    /// <summary>
    /// Countdown cancel orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<DateTime>> CancelAllAsync(GateSpotCountdownCancelAllRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.Add("timeout", request.Timeout);
        parameters.AddOptional("currency_pair", request.Symbol);
        var result = await _.SendRequestInternal<GateSpotCountdown>(_.GetUrl(api, v4, spot, "countdown_cancel_all"), HttpMethod.Post, ct, true, bodyParameters: parameters);
        return result.As(result.Data?.Time ?? default);
    }

    /// <summary>
    /// Batch modification of orders
    /// Modify orders in spot, unified account and isolated margin account by default. Modify uncompleted orders, up to 5 orders can be modified at a time.Request parameters should be passed in array format.If there are order modification failures during the batch modification process, the modification of the next order will continue to be executed, and the execution will return with the corresponding order failure information. The call order of batch modification orders is consistent with the order list order. The return content order of batch modification orders is consistent with the order list order.
    /// </summary>
    /// <param name="requests">Amend Order Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotBatchOrder>>> AmendOrdersAsync(IEnumerable<GateSpotAmendRequest> requests, CancellationToken ct = default)
    {
        if (requests == null) throw new ArgumentNullException(nameof(requests));
        var orders = requests.Take(6).ToList();
        if (orders.Count is < 1 or > 5) throw new ArgumentException("Specify 1 to 5 amendments", nameof(requests));
        foreach (var order in orders)
        {
            if (string.IsNullOrWhiteSpace(order?.Symbol) || order.AmendText?.Count(c => !char.IsLowSurrogate(c)) > 31)
                throw new ArgumentException("Specify a pair and at most 31 characters of amend_text.", nameof(requests));
            OrderIdentity(order.OrderId, order.ClientOrderId);
            if (order.Amount != null && order.Price != null)
                throw new ArgumentException("Specify only one of amount or price per batch item.", nameof(requests));
            if (order.Amount == null && order.Price == null && order.StopProfit == null && order.StopLoss == null)
                throw new ArgumentException("Specify an amendment for every order.", nameof(requests));
        }
        return SendBatchAmendmentsAsync(orders, ct);
    }

    private async Task<RestCallResult<List<GateSpotBatchOrder>>> SendBatchAmendmentsAsync(
        List<GateSpotAmendRequest> orders, CancellationToken ct)
    {
        var targets = orders.Select(o => (o.OrderId, o.ClientOrderId)).ToList();
        var parameters = new ParameterCollection();
        parameters.SetBody(orders);
        var serializer = GateOrderIdentity.CreateSerializer();
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, spot, "amend_batch_orders"),
            HttpMethod.Post, ct, true, bodyParameters: parameters, deserializer: serializer).ConfigureAwait(false);
        RestCallResult<List<GateSpotBatchOrder>> Invalid() =>
            result.AsError<List<GateSpotBatchOrder>>(new DeserializeError("Invalid Spot amendment response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<List<GateSpotBatchOrder>>(null);
        try
        {
            if (GateSensitiveEnvelopeConverter.ReadToken(result, serializer) is not JArray rows) return Invalid();
            foreach (var item in rows)
            {
                if (item is not JObject row || GateSensitiveEnvelopeConverter.HasUnexpectedNames(row)
                    || row["text"]?.Type is not (null or JTokenType.String or JTokenType.Null)
                    || !ValidBatchRow(row))
                    return Invalid();
                GateOrderIdentity.PrepareTimestamps(row);
            }

            var batch = result.As(rows.ToObject<List<GateSpotBatchOrder>>(serializer));
            var seen = new HashSet<long>();
            var matched = new HashSet<int>();
            // Response order is not a correlation key. Require a one-to-one match.
            foreach (var row in batch.Data)
            {
                var id = row.OrderId > 0 ? row.OrderId : row.Id;
                if (id <= 0 || (row.Id > 0 && row.Id != id) || !seen.Add(id))
                    return GateOrderIdentity.Mismatch(batch, HttpMethod.Post);
                bool Matches((long? OrderId, string ClientOrderId) target) =>
                    target.OrderId.HasValue ? target.OrderId == id : target.ClientOrderId == row.ClientOrderId;
                var index = targets.FindIndex(Matches);
                if (index < 0 || targets.FindLastIndex(Matches) != index || !matched.Add(index))
                    return GateOrderIdentity.Mismatch(batch, HttpMethod.Post);
            }
            return targets.Count == matched.Count ? batch : GateOrderIdentity.Mismatch(batch, HttpMethod.Post);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException or InvalidCastException)
        {
            return Invalid();
        }
    }

    /// <summary>
    /// Query spot insurance fund historical data
    /// </summary>
    /// <param name="business">Leverage business, margin - position by position; unified - unified account</param>
    /// <param name="currency">Currency</param>
    /// <param name="from">Start timestamp in seconds</param>
    /// <param name="to">End timestamp in seconds</param>
    /// <param name="page">Page number</param>
    /// <param name="limit">The maximum number of items returned in the list, the default value is 30</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotInsurance>>> GetInsuranceHistoryAsync(
        string business,
        string currency,
        long? from = null,
        long? to = null,
        int page = 1,
        int limit = 100,
        CancellationToken ct = default)
        => GetInsuranceHistoryAsync(new GateSpotInsuranceHistoryRequest
        {
            Business = business,
            Currency = currency,
            From = from.HasValue ? DateTimeOffset.FromUnixTimeSeconds(from.Value).UtcDateTime : null,
            To = to.HasValue ? DateTimeOffset.FromUnixTimeSeconds(to.Value).UtcDateTime : null,
            Page = page,
            Limit = limit,
        }, ct);

    /// <summary>
    /// Query spot insurance fund historical data
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotInsurance>>> GetInsuranceHistoryAsync(GateSpotInsuranceHistoryRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddParameter("business", request.Business);
        parameters.AddParameter("currency", request.Currency);
        parameters.AddOptionalSeconds("from", request.From);
        parameters.AddOptionalSeconds("to", request.To);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);

        return _.SendRequestInternal<List<GateSpotInsurance>>(_.GetUrl(api, v4, spot, "insurance_history"), HttpMethod.Get, ct, false, queryParameters: parameters);
    }

    /// <summary>
    /// Create a price-triggered order
    /// </summary>
    /// <param name="symbol">Currency pair</param>
    /// <param name="triggerPrice">Trigger price</param>
    /// <param name="triggerCondition">Price trigger condition</param>
    /// <param name="triggerExpiration">How long (in seconds) to wait for the condition to be triggered before cancelling the order.</param>
    /// <param name="orderAccount">Trading account type. Portfolio margin account must set to cross_margin</param>
    /// <param name="orderType">Order type，default to limit</param>
    /// <param name="orderSide">Order side</param>
    /// <param name="orderTimeInForce">time_in_force</param>
    /// <param name="orderAmount">When type is limit, it refers to base currency. For instance, BTC_USDT means BTC</param>
    /// <param name="orderPrice">Order price</param>
    /// <param name="orderClientOrderId">The source of the order, including:</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<long>> PlacePriceTriggeredOrderAsync(
        string symbol,
        decimal triggerPrice,
        GateSpotTriggerCondition triggerCondition,
        TimeSpan triggerExpiration,
        GateSpotAccountType orderAccount,
        GateSpotOrderType orderType,
        GateSpotOrderSide orderSide,
        GateSpotTriggerTimeInForce orderTimeInForce,
        decimal? orderAmount,
        decimal? orderPrice,
        string orderClientOrderId = null,
        CancellationToken ct = default)
        => PlacePriceTriggeredOrderAsync(new GateSpotPriceTriggeredOrderRequest
        {
            Symbol = symbol,
            Trigger = new GateSpotTriggerPrice
            {
                Price = triggerPrice.ToGateString(),
                Rule = triggerCondition,
                Expiration = Convert.ToInt32(triggerExpiration.TotalSeconds),
            },
            Order = new GateSpotTriggerOrder
            {
                Account = MapPriceTriggeredAccount(orderAccount),
                Type = orderType,
                Side = orderSide,
                TimeInForce = orderTimeInForce,
                Amount = orderAmount?.ToGateString(),
                Price = orderPrice?.ToGateString(),
                ClientOrderId = orderClientOrderId,
            }
        }, ct);

    /// <summary>
    /// Create a price-triggered order
    /// </summary>
    /// <param name="request">Order Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<long>> PlacePriceTriggeredOrderAsync(GateSpotPriceTriggeredOrderRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.SetBody(request);

        var result = await _.SendRequestInternal<GateSpotPriceTriggeredOrderId>(_.GetUrl(api, v4, spot, "price_orders"), HttpMethod.Post, ct, true, bodyParameters: parameters);
        return result.As(result.Data?.OrderId ?? default);
    }

    /// <summary>
    /// Retrieve running auto order list
    /// </summary>
    /// <param name="account">Trading account type. Portfolio margin account must set to cross_margin</param>
    /// <param name="status">Only list the orders with this status</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="limit">Maximum number of records to be returned in a single list</param>
    /// <param name="offset">List offset, starting from 0</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPriceTriggeredOrder>>> GetPriceTriggeredOrdersAsync(
    GateSpotTriggerFilter status,
    GateSpotAccountType? account = null,
    string symbol = null,
    int limit = 100,
    int offset = 0,
    CancellationToken ct = default)
        => GetPriceTriggeredOrdersAsync(new GateSpotPriceTriggeredOrderQueryRequest
        {
            Status = status,
            Account = account.HasValue ? MapPriceTriggeredAccount(account.Value) : null,
            Symbol = symbol,
            Limit = limit,
            Offset = offset,
        }, ct);

    /// <summary>
    /// Retrieve running auto order list
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPriceTriggeredOrder>>> GetPriceTriggeredOrdersAsync(GateSpotPriceTriggeredOrderQueryRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddEnum("status", request.Status);
        parameters.AddOptional("market", request.Symbol);
        parameters.AddOptionalEnum("account", request.Account);
        parameters.AddOptional("limit", request.Limit);
        parameters.AddOptional("offset", request.Offset);

        return _.SendRequestInternal<List<GateSpotPriceTriggeredOrder>>(_.GetUrl(api, v4, spot, "price_orders"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Cancel all open orders
    /// </summary>
    /// <param name="account">Trading account type. Portfolio margin account must set to cross_margin</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPriceTriggeredOrder>>> CancelPriceTriggeredOrdersAsync(
        GateSpotAccountType? account = null,
        string symbol = null,
        CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        GateSpotPriceTriggeredOrderAccountType? priceTriggeredAccount = account.HasValue ? MapPriceTriggeredAccount(account.Value) : null;
        parameters.AddOptional("market", symbol);
        parameters.AddOptionalEnum("account", priceTriggeredAccount);

        return _.SendRequestInternal<List<GateSpotPriceTriggeredOrder>>(_.GetUrl(api, v4, spot, "price_orders"), HttpMethod.Delete, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Get a price-triggered order
    /// </summary>
    /// <param name="orderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="clientOrderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<GateSpotPriceTriggeredOrder>> GetPriceTriggeredOrderAsync(
        long? orderId = null,
        string clientOrderId = null,
        CancellationToken ct = default)
    {
        var oid = _.CheckOrderId(orderId, clientOrderId);
        return _.SendRequestInternal<GateSpotPriceTriggeredOrder>(_.GetUrl(api, v4, spot, "price_orders".AppendPath(oid)), HttpMethod.Get, ct, true);
    }

    /// <summary>
    /// Cancel a price-triggered order
    /// </summary>
    /// <param name="orderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="clientOrderId">Retrieve the data of the order with the specified ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public Task<RestCallResult<GateSpotPriceTriggeredOrder>> CancelPriceTriggeredOrderAsync(
        long? orderId = null,
        string clientOrderId = null,
        CancellationToken ct = default)
    {
        var oid = _.CheckOrderId(orderId, clientOrderId);
        return _.SendRequestInternal<GateSpotPriceTriggeredOrder>(_.GetUrl(api, v4, spot, "price_orders".AppendPath(oid)), HttpMethod.Delete, ct, true);
    }

    /// <summary>
    /// List Spot POV orders
    /// </summary>
    /// <param name="status">Active or finished order filter. Defaults to active orders.</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="side">Buy or sell side. Both are returned when omitted.</param>
    /// <param name="page">Page number, from 1 through 100</param>
    /// <param name="limit">Maximum number of records returned in a single list. Defaults to 100 when omitted; maximum 1000.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPovOrder>>> GetPovOrdersAsync(
        GateSpotOrderQueryStatus status = GateSpotOrderQueryStatus.Open,
        string symbol = null,
        GateSpotOrderSide? side = null,
        int? page = null,
        int? limit = null,
        CancellationToken ct = default)
        => GetPovOrdersAsync(new GateSpotPovOrderQueryRequest
        {
            Status = status,
            Symbol = symbol,
            Side = side,
            Page = page,
            Limit = limit,
        }, ct);

    /// <summary>
    /// List Spot POV orders
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateSpotPovOrder>>> GetPovOrdersAsync(GateSpotPovOrderQueryRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (!Enum.IsDefined(typeof(GateSpotOrderQueryStatus), request.Status))
            throw new ArgumentOutOfRangeException(nameof(request.Status));
        request.Page?.ValidateIntBetween(nameof(request.Page), 1, 100);
        request.Limit?.ValidateIntBetween(nameof(request.Limit), 1, 1000);

        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", request.Symbol);
        parameters.AddEnum("status", request.Status);
        parameters.AddOptionalEnum("side", request.Side);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("limit", request.Limit);

        return _.SendRequestInternal<List<GateSpotPovOrder>>(_.GetUrl(api, v4, spot, "pov_orders"), HttpMethod.Get, ct, true, queryParameters: parameters);
    }

    /// <summary>
    /// Create a Spot POV order
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotPovOrder>> PlacePovOrderAsync(GateSpotPovOrderRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Symbol))
            throw new ArgumentException("Currency pair is required.", nameof(request.Symbol));
        if (!Enum.IsDefined(typeof(GateSpotOrderSide), request.Side))
            throw new ArgumentOutOfRangeException(nameof(request.Side));
        if (!request.Amount.HasValue)
            throw new ArgumentException("Trade amount is required.", nameof(request.Amount));
        if (!Enum.IsDefined(typeof(GateSpotPovParticipationRate), request.ParticipationRate))
            throw new ArgumentOutOfRangeException(nameof(request.ParticipationRate));
        if (!Enum.IsDefined(typeof(GateSpotPovTimeToLive), request.TimeToLive))
            throw new ArgumentOutOfRangeException(nameof(request.TimeToLive));
        ExchangeHelpers.ValidateClientOrderId(request.ClientOrderId, true);

        var parameters = new ParameterCollection();
        parameters.SetBody(request);

        return _.SendRequestInternal<GateSpotPovOrder>(_.GetUrl(api, v4, spot, "pov_orders"), HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Cancel Spot POV orders. The response reports the orders accepted for cancellation; callers must inspect their subsequent status to confirm completion.
    /// </summary>
    /// <param name="symbol">Currency pair. When omitted, all eligible Spot POV orders are targeted.</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<List<GateSpotPovOrder>>> CancelPovOrdersAsync(string symbol = null, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddOptional("currency_pair", symbol);

        var result = await _.SendRequestInternal<List<GateSpotPovOrder>>(_.GetUrl(api, v4, spot, "pov_orders"), HttpMethod.Delete, ct, true, queryParameters: parameters).ConfigureAwait(false);
        if (result.Success && (result.Data == null || result.Data.Any(order => order == null)))
            return result.AsError<List<GateSpotPovOrder>>(new DeserializeError("Expected a Spot POV cancellation array containing order objects", result.Data));
        return result;
    }

    /// <summary>
    /// Query Spot POV order details
    /// </summary>
    /// <param name="orderId">Exchange order ID or the custom ID supplied in the text field</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateSpotPovOrder>> GetPovOrderAsync(string orderId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            throw new ArgumentException("Order ID is required.", nameof(orderId));

        return _.SendRequestInternal<GateSpotPovOrder>(_.GetUrl(api, v4, spot, "pov_orders".AppendPath(orderId.Trim())), HttpMethod.Get, ct, true);
    }

    /// <summary>
    /// Cancel a Spot POV order. The response acknowledges the request; callers must inspect the returned and subsequent status to confirm completion.
    /// </summary>
    /// <param name="orderId">Exchange order ID or the custom ID supplied in the text field</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public async Task<RestCallResult<GateSpotPovOrder>> CancelPovOrderAsync(string orderId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            throw new ArgumentException("Order ID is required.", nameof(orderId));

        var id = orderId.Trim();
        // URI normalization must never turn a single-order cancellation into a bulk request.
        if (id == "." || id == ".." || id.IndexOfAny(['/', '\\', '?', '#', '%']) >= 0 || id.Any(char.IsControl))
            throw new ArgumentException("Order ID must be a literal path segment without URL routing syntax.", nameof(orderId));

        var result = await _.SendRequestInternal<GateSpotPovOrder>(_.GetUrl(api, v4, spot, "pov_orders".AppendPath(id)), HttpMethod.Delete, ct, true).ConfigureAwait(false);
        if (result.Success && result.Data == null)
            return result.AsError<GateSpotPovOrder>(new DeserializeError("Expected a Spot POV cancellation order object", result.Data));
        return result;
    }
}

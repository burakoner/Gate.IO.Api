namespace Gate.IO.Api.CrossEx;

public partial class GateCrossExRestApiClient
{
    /// <summary>Signed prediction rules. Supply complete symbols, one per entry, or omit to list all markets.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionSymbol>>> GetPredictionSymbolsAsync(
        IEnumerable<string> symbols = null, CancellationToken ct = default)
    {
        var values = symbols?.ToList();
        var query = new ParameterCollection();
        if (values != null && values.Count > 0)
        {
            foreach (var symbol in values)
            {
                ValidateRequiredValue(symbol, nameof(symbols));
                ValidateSymbol(symbol);
            }
            query.Add("symbols", string.Join(",", values));
        }
        return ReadListAsync<GateCrossExPredictionSymbol>("prediction/rule/symbols", query, ct);
    }

    /// <summary>Prediction market account and its asset balances.</summary>
    public async Task<RestCallResult<GateCrossExFundAccount>> GetFundAccountAsync(CancellationToken ct = default)
    {
        var result = await _.SendRequestInternal<GateCrossExFundAccount>(_.GetUrl(api, v4, crossex, "fund_accounts"),
            HttpMethod.Get, ct, true).ConfigureAwait(false);
        if (result.Success && (result.Data?.Assets == null || result.Data.Assets.Any(x => x == null)))
            return result.AsError<GateCrossExFundAccount>(new DeserializeError("Missing prediction account balances", null));
        return result;
    }

    /// <summary>Submit a prediction order. The acknowledgement is not a fill. No implicit transfer or follow-up.</summary>
    public Task<RestCallResult<GateCrossExOrderActionResult>> PlacePredictionOrderAsync(
        GateCrossExPredictionOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateRequiredValue(request.Symbol, nameof(request.Symbol));
        ValidateSymbol(request.Symbol);
        ValidateInstructionEnum(request.Outcome, nameof(request.Outcome));
        ValidateInstructionEnum(request.Side, nameof(request.Side));
        if (request.Type.HasValue) ValidateInstructionEnum(request.Type.Value, nameof(request.Type));
        if (request.Text != null && !Regex.IsMatch(request.Text, @"\A[A-Za-z0-9_-]{0,64}\z"))
            throw new ArgumentException("Invalid prediction client order ID", nameof(request.Text));

        var market = request.Type == GateCrossExOrderType.Market;
        var marketBuy = market && request.Side == GateCrossExOrderSide.Buy;
        if (market ? request.TimeInForce is not (GateCrossExTimeInForce.ImmediateOrCancelled or GateCrossExTimeInForce.FillOrKill)
            : request.TimeInForce is not (GateCrossExTimeInForce.GoodTillCancelled or GateCrossExTimeInForce.PendingOrCancelled))
            throw new ArgumentException("Prediction limits require GTC/POC and markets require IOC/FOK", nameof(request.TimeInForce));
        if (market ? request.Price.HasValue : request.Price is not (> 0 and < 1))
            throw new ArgumentException("Supply a price strictly between zero and one for limit orders only", nameof(request.Price));
        if (marketBuy)
        {
            if (request.Quantity.HasValue || request.QuoteQuantity is not (>= 0.1m and <= 1_000_000m))
                throw new ArgumentException("Market buys require 0.1 to 1000000 USDC and no share quantity", nameof(request.QuoteQuantity));
        }
        else if (request.QuoteQuantity.HasValue || request.Quantity is not (> 0 and <= 1_000_000m))
            throw new ArgumentException("Use a positive share quantity up to 1000000 and no USDC amount", nameof(request.Quantity));

        var body = new ParameterCollection();
        body.SetBody(request);
        return SendOrderActionAsync("prediction/orders", HttpMethod.Post, body, ct);
    }

    /// <summary>Request cancellation by system or client reference. Query the order to confirm final state.</summary>
    public Task<RestCallResult<GateCrossExOrderActionResult>> CancelPredictionOrderAsync(string orderId, CancellationToken ct = default)
        => SendOrderActionAsync($"prediction/orders/{OrderReference(orderId)}", HttpMethod.Delete, null, ct);

    /// <summary>Read one open or historical order by system or client reference.</summary>
    public async Task<RestCallResult<GateCrossExPredictionOrder>> GetPredictionOrderAsync(string orderId, CancellationToken ct = default)
    {
        var result = await _.SendRequestInternal<GateCrossExPredictionOrder>(_.GetUrl(api, v4, crossex,
            $"prediction/orders/{OrderReference(orderId)}"), HttpMethod.Get, ct, true).ConfigureAwait(false);
        if (result.Success && result.Data?.OrderId is not > 0)
            return result.AsError<GateCrossExPredictionOrder>(new DeserializeError("Missing prediction order ID", null));
        return result;
    }

    private static ParameterCollection PredictionFilters(string symbol, string exchangeType)
    {
        ValidateSymbol(symbol);
        if (exchangeType != null) ValidateRequiredValue(exchangeType, nameof(exchangeType));
        var query = new ParameterCollection();
        query.AddOptional("symbol", symbol);
        query.AddOptional("exchange_type", exchangeType);
        return query;
    }

    /// <summary>Open prediction market orders, optionally filtered by market and venue.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionOrder>>> GetPredictionOpenOrdersAsync(
        string symbol = null, string exchangeType = null, CancellationToken ct = default)
        => ReadListAsync<GateCrossExPredictionOrder>("prediction/open_orders", PredictionFilters(symbol, exchangeType), ct);

    /// <summary>Current prediction positions with a positive share balance.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionPosition>>> GetPredictionPositionsAsync(
        string symbol = null, string exchangeType = null, CancellationToken ct = default)
        => ReadListAsync<GateCrossExPredictionPosition>("prediction/positions", PredictionFilters(symbol, exchangeType), ct);

    private static ParameterCollection PredictionRange(DateTime? from, DateTime? to, int? page, int? limit)
    {
        ValidateRange(from, to, page, limit);
        if (page == 0) throw new ArgumentOutOfRangeException(nameof(page));
        var earliest = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        if (Utc(from) < earliest || Utc(to) < earliest)
            throw new ArgumentException("Prediction history starts at 2025-01-01 UTC");
        var query = new ParameterCollection();
        AddMilliseconds(query, from, to);
        AddPaging(query, page, limit);
        return query;
    }

    private static ParameterCollection PredictionHistory(GateCrossExPredictionHistoryQueryRequest request, bool orders, bool trades)
    {
        request ??= new GateCrossExPredictionHistoryQueryRequest();
        ValidateSymbol(request.Symbol);
        if (!orders && (request.Text != null || request.Attributes != null))
            throw new ArgumentException("Text and attributes apply only to order history", nameof(request));
        if (!orders && !trades && request.OrderId.HasValue)
            throw new ArgumentException("Position history cannot filter by order", nameof(request.OrderId));
        if (request.OrderId <= 0) throw new ArgumentOutOfRangeException(nameof(request.OrderId));
        var query = PredictionRange(request.From, request.To, request.Page, request.Limit);
        query.AddOptional("symbol", request.Symbol);
        query.AddOptional("order_id", request.OrderId);
        query.AddOptional("text", request.Text);
        if (request.Attributes != null)
        {
            var attributes = request.Attributes.ToArray();
            if (attributes.Length == 0 || attributes.Any(x => x is not ("COMMON" or "PREDICTION_SETTLEMENT")))
                throw new ArgumentException("Invalid prediction order attribute", nameof(request.Attributes));
            query.Add("attributes", string.Join(",", attributes));
        }
        return query;
    }

    /// <summary>Prediction order history. All supplied filters apply together.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionOrder>>> GetPredictionHistoricalOrdersAsync(
        GateCrossExPredictionHistoryQueryRequest request = null, CancellationToken ct = default)
        => ReadListAsync<GateCrossExPredictionOrder>("prediction/history_orders", PredictionHistory(request, orders: true, trades: false), ct);

    /// <summary>Prediction fills, optionally filtered by market and order ID.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionTrade>>> GetPredictionTradeHistoryAsync(
        GateCrossExPredictionHistoryQueryRequest request = null, CancellationToken ct = default)
        => ReadListAsync<GateCrossExPredictionTrade>("prediction/history_trades", PredictionHistory(request, orders: false, trades: true), ct);

    /// <summary>Partial and full position closures for prediction markets.</summary>
    public Task<RestCallResult<List<GateCrossExPredictionHistoricalPosition>>> GetPredictionHistoricalPositionsAsync(
        GateCrossExPredictionHistoryQueryRequest request = null, CancellationToken ct = default)
        => ReadListAsync<GateCrossExPredictionHistoricalPosition>("prediction/history_positions", PredictionHistory(request, orders: false, trades: false), ct);

    /// <summary>Prediction fund entries. Statement types: TRANSFER_IN, TRANSFER_OUT, TRANSACTION, TRADING_FEE or OTHER.</summary>
    public Task<RestCallResult<List<GateCrossExFundAccountBookRecord>>> GetFundAccountBookAsync(
        GateCrossExAccountBookQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateCrossExAccountBookQueryRequest();
        var query = PredictionRange(request.From, request.To, request.Page, request.Limit);
        query.AddOptional("coin", request.Coin);
        query.AddOptional("statement_type", request.StatementType);
        return ReadListAsync<GateCrossExFundAccountBookRecord>("fund_account_book", query, ct);
    }
}

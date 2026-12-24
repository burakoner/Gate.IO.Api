namespace Gate.IO.Api.TradFi;

/// <summary>
/// Gate.IO TradFi REST API client
/// </summary>
public class GateTradFiRestApiClient
{
    // Api
    private const string api = "api";
    private const string v4 = "4";
    private const string tradfi = "tradfi";

    // Root Client
    internal GateRestApiClient _ { get; }

    private readonly bool leadTrading;

    // Constructor
    internal GateTradFiRestApiClient(GateRestApiClient root, bool leadTrading)
    {
        _ = root;
        this.leadTrading = leadTrading;
    }

    private Dictionary<string, string> GetHeaders(string endpoint)
        => leadTrading && endpoint != "users" && endpoint != "transactions"
            ? new Dictionary<string, string> { ["x-gate-trader-copy-type"] = "cfd_copy" }
            : null;

    private async Task<RestCallResult<T>> SendTradFiDataRequestAsync<T>(
        string endpoint,
        HttpMethod method,
        CancellationToken ct,
        bool signed = false,
        ParameterCollection queryParameters = null,
        ParameterCollection bodyParameters = null) where T : class
    {
        var result = await _.SendRequestInternal<GateTradFiResponse<T>>(_.GetUrl(api, v4, tradfi, endpoint), method, ct, signed, queryParameters, bodyParameters, headerParameters: GetHeaders(endpoint)).ConfigureAwait(false);
        if (!result.Success) return result.As<T>(default);

        if (BusinessError(result.Data) is Error error) return result.AsError<T>(error);
        var data = result.Data?.Data;
        if (data == null && typeof(T) == typeof(object))
            data = (T)(object)new object();

        return result.As(data);
    }

    private static Error BusinessError<T>(GateTradFiResponse<T> envelope) where T : class
    {
        if ((envelope?.Code is null or 0) && string.IsNullOrEmpty(envelope?.Label)) return null;
        var message = envelope.Message ?? "TradFi business error";
        return envelope.Code.HasValue
            ? new ServerError(envelope.Code.Value, message, envelope.Label)
            : new ServerError(message, envelope.Label);
    }

    private async Task<RestCallResult<T>> SendTradingRequestAsync<T>(
        string endpoint, HttpMethod method, CancellationToken ct, long? expectedId = null, ParameterCollection body = null) where T : class
    {
        var serializer = GateSensitiveEnvelopeConverter.CreateSerializer();
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, tradfi, endpoint), method, ct, true,
            bodyParameters: body, headerParameters: GetHeaders(endpoint), deserializer: serializer).ConfigureAwait(false);
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError(
            method == HttpMethod.Put ? "Invalid TradFi update; reconcile before retrying" : "Invalid TradFi trading response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        try
        {
            var root = GateSensitiveEnvelopeConverter.ReadObject(result, serializer);
            if (root == null || GateSensitiveEnvelopeConverter.HasUnexpectedNames(root)
                || root["code"]?.Type is not (null or JTokenType.Integer or JTokenType.Null)
                || root["label"]?.Type is not (null or JTokenType.String or JTokenType.Null))
                return Invalid();

            var envelope = root.ToObject<GateTradFiResponse<JToken>>(serializer);
            if (BusinessError(envelope) is Error error) return result.AsError<T>(error);
            if (envelope.Data is not JObject data || GateSensitiveEnvelopeConverter.HasUnexpectedNames(data)) return Invalid();

            if (typeof(T) == typeof(List<GateTradFiOrder>) || typeof(T) == typeof(List<GateTradFiPosition>))
            {
                if (root["message"] is not (null or JValue { Value: "" or null })
                    || root["success"] != null || root["error"] != null) return Invalid();
                return ReadActiveList<T>(result, serializer, data);
            }
            if (method == HttpMethod.Put) return ReadProtectionUpdate<T>(result, serializer, root, data, expectedId, body);

            // Create returns a task ID. Only the log lookup compares log_id, never order_id.
            var field = method == HttpMethod.Post ? "id" : "log_id";
            if (!GateOrderIdentity.TryRead(data[field], out var id)) return Invalid();
            if (method == HttpMethod.Get && data["order_id"] != null && !GateOrderIdentity.TryRead(data["order_id"], out long _))
                return Invalid();

            var order = result.As(data.ToObject<T>(serializer));
            return expectedId.HasValue && expectedId.Value != id ? GateOrderIdentity.Mismatch(order, method) : order;
        }
        catch (Exception ex) when (ex is JsonException or OverflowException or FormatException or ArgumentException or InvalidCastException)
        {
            return Invalid();
        }
    }

    // The two active lists can supply prices for a later PUT. Never let Json.NET reinterpret
    // a malformed price, and never treat missing data as proof that the account has no orders.
    private static RestCallResult<T> ReadActiveList<T>(RestCallResult<JToken> result, JsonSerializer serializer,
        JObject data) where T : class
    {
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid active TradFi list", null));
        if (data["list"] is not JArray rows) return Invalid();
        var orders = typeof(T) == typeof(List<GateTradFiOrder>);
        foreach (var token in rows)
        {
            if (token is not JObject row || GateSensitiveEnvelopeConverter.HasUnexpectedNames(row)) return Invalid();
            var id = row[orders ? "order_id" : "position_id"];
            if (id != null && !GateOrderIdentity.TryRead(id, out long _)) return Invalid();
            foreach (var field in row.Properties())
            {
                if (field.Name is not ("price_tp" or "price_sl") && !(orders && field.Name == "price")) continue;
                if (field.Value is not JValue { Value: string text }
                    || !GateFuturesOrderDecimalStringConverter.TryParseExact(text, out var price)) return Invalid();
                field.Value = price;
            }
        }
        return result.As(rows.ToObject<T>(serializer));
    }

    private static RestCallResult<T> ReadProtectionUpdate<T>(RestCallResult<JToken> result, JsonSerializer serializer,
        JObject root, JObject data, long? orderId, ParameterCollection body) where T : class
    {
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid TradFi update; reconcile before retrying", null));
        if (root.Properties().Any(p => p.Name is not ("timestamp" or "data" or "code" or "label" or "message"))
            || root["timestamp"] != null && root["timestamp"] is not JValue { Value: long }
            || root["message"] != null && root["message"] is not JValue { Value: "" })
            return Invalid();

        // Position updates acknowledge the request without returning the resulting protection levels.
        if (typeof(T) == typeof(object)) return data.Count == 0 ? result.As<T>(data as T) : Invalid();

        if (!orderId.HasValue || !GateOrderIdentity.TryRead(data["order_id"], out long _)
            || data["symbol"] is not JValue { Value: string symbol } || string.IsNullOrWhiteSpace(symbol)
            || data["state"] is not JValue { Value: string state }
            || state.Any(c => c < '0' || c > '9') || !int.TryParse(state, NumberStyles.None, CultureInfo.InvariantCulture, out int _)
            || data["price"]?.Type != JTokenType.String || data["price_tp"]?.Type != JTokenType.String
            || data["price_sl"]?.Type != JTokenType.String || data["volume"]?.Type != JTokenType.String
            || data.Properties().Any(p => p.Name is "success" or "code" or "label" or "message" or "error"))
            return Invalid();

        bool Matches(string key, decimal value) => GateFuturesOrderDecimalStringConverter.TryParseExact((string)body[key], out var sent)
            && sent == value;
        var response = result.As(data.ToObject<T>(serializer));
        if (response.Data is not GateTradFiOrderUpdateResult update) return Invalid();
        if (update.OrderId != orderId) return GateOrderIdentity.Mismatch(response, HttpMethod.Put);
        if (!Matches("price", update.Price) || !Matches("price_tp", update.TakeProfitPrice)
            || !Matches("price_sl", update.StopLossPrice))
            return new RestCallResult<T>(result.Request, result.Response, response.Data, result.Raw,
                new DeserializeError("TradFi update prices not confirmed; reconcile before retrying", null));
        return response;
    }

    private async Task<RestCallResult<List<T>>> SendTradFiListRequestAsync<T>(
        string endpoint,
        HttpMethod method,
        CancellationToken ct,
        bool signed = false,
        ParameterCollection queryParameters = null,
        ParameterCollection bodyParameters = null) where T : class
    {
        var result = await SendTradFiDataRequestAsync<GateTradFiList<T>>(endpoint, method, ct, signed, queryParameters, bodyParameters).ConfigureAwait(false);
        if (!result.Success) return result.As<List<T>>([]);

        return result.As(result.Data?.List ?? []);
    }

    /// <summary>
    /// Query MT5 account information
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiMt5Account>> GetMt5AccountAsync(CancellationToken ct = default)
        => SendTradFiDataRequestAsync<GateTradFiMt5Account>("users/mt5-account", HttpMethod.Get, ct, true);

    /// <summary>
    /// Query trading symbol categories
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiCategory>>> GetSymbolCategoriesAsync(CancellationToken ct = default)
        => SendTradFiListRequestAsync<GateTradFiCategory>("symbols/categories", HttpMethod.Get, ct);

    /// <summary>
    /// Query symbol commission rates
    /// </summary>
    /// <param name="symbols">Trading symbol code list</param>
    /// <param name="categoryCodes">Category code list</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>The current official documentation requires API v4 authentication.</remarks>
    public Task<RestCallResult<List<GateTradFiSymbolCommission>>> GetSymbolCommissionsAsync(IEnumerable<string> symbols, IEnumerable<string> categoryCodes = null, CancellationToken ct = default)
        => GetSymbolCommissionsAsync(new GateTradFiSymbolCommissionQueryRequest
        {
            Symbols = symbols,
            CategoryCodes = categoryCodes,
        }, ct);

    /// <summary>
    /// Query symbol commission rates
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>The current official documentation requires API v4 authentication.</remarks>
    public Task<RestCallResult<List<GateTradFiSymbolCommission>>> GetSymbolCommissionsAsync(GateTradFiSymbolCommissionQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var symbols = request.Symbols?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList() ?? [];
        var categoryCodes = request.CategoryCodes?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList() ?? [];
        ValidateListEntries(symbols, nameof(request.Symbols));
        ValidateListEntries(categoryCodes, nameof(request.CategoryCodes));
        if (symbols.Count == 0 && categoryCodes.Count == 0)
            throw new ArgumentException("At least one symbol or category code must be provided.", nameof(request));

        var parameters = new ParameterCollection();
        parameters.AddOptional("symbols", symbols.Count == 0 ? null : string.Join(",", symbols));
        parameters.AddOptional("category_code", categoryCodes.Count == 0 ? null : string.Join(",", categoryCodes));

        return SendTradFiListRequestAsync<GateTradFiSymbolCommission>("symbols/commissions", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Query trading symbol list
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiSymbol>>> GetSymbolsAsync(CancellationToken ct = default)
        => SendTradFiListRequestAsync<GateTradFiSymbol>("symbols", HttpMethod.Get, ct);

    /// <summary>
    /// Query trading symbol details
    /// </summary>
    /// <param name="symbols">Trading symbol code list, max 10 symbols</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>Pass one symbol per entry; API v4 authentication is required.</remarks>
    public Task<RestCallResult<List<GateTradFiSymbolDetails>>> GetSymbolDetailsAsync(IEnumerable<string> symbols, CancellationToken ct = default)
        => GetSymbolDetailsAsync(new GateTradFiSymbolDetailsRequest { Symbols = symbols }, ct);

    /// <summary>
    /// Query trading symbol details
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    /// <remarks>Pass one symbol per entry; API v4 authentication is required.</remarks>
    public Task<RestCallResult<List<GateTradFiSymbolDetails>>> GetSymbolDetailsAsync(GateTradFiSymbolDetailsRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var symbols = request.Symbols?.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? [];
        ValidateListEntries(symbols, nameof(request.Symbols));
        symbols.Count.ValidateIntBetween(nameof(request.Symbols), 1, 10);

        var parameters = new ParameterCollection
        {
            { "symbols", string.Join(",", symbols) },
        };

        return SendTradFiListRequestAsync<GateTradFiSymbolDetails>("symbols/detail", HttpMethod.Get, ct, true, parameters);
    }

    private static void ValidateListEntries(IEnumerable<string> entries, string name)
    {
        if (entries.Any(x => x.Contains(",")))
            throw new ArgumentException("Pass one symbol or category code per collection entry, not a comma-separated list.", name);
    }

    /// <summary>
    /// Query trading symbol klines
    /// </summary>
    /// <param name="symbol">Trading symbol code</param>
    /// <param name="interval">Kline type</param>
    /// <param name="beginTime">Start time</param>
    /// <param name="endTime">End time</param>
    /// <param name="limit">Kline limit, max 500</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiCandlestick>>> GetCandlesticksAsync(string symbol, GateTradFiKlineInterval interval, DateTime? beginTime = null, DateTime? endTime = null, int? limit = null, CancellationToken ct = default)
        => GetCandlesticksAsync(new GateTradFiCandlestickQueryRequest
        {
            Symbol = symbol,
            Interval = interval,
            BeginTime = beginTime,
            EndTime = endTime,
            Limit = limit,
        }, ct);

    /// <summary>
    /// Query trading symbol klines
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiCandlestick>>> GetCandlesticksAsync(GateTradFiCandlestickQueryRequest request, CancellationToken ct = default)
    {
        request.Limit?.ValidateIntBetween(nameof(request.Limit), 1, 500);

        var parameters = new ParameterCollection();
        parameters.AddEnum("kline_type", request.Interval);
        parameters.AddOptionalSeconds("begin_time", request.BeginTime);
        parameters.AddOptionalSeconds("end_time", request.EndTime);
        parameters.AddOptional("limit", request.Limit);

        return SendTradFiListRequestAsync<GateTradFiCandlestick>("symbols/{symbol}/klines".Replace("{symbol}", request.Symbol), HttpMethod.Get, ct, queryParameters: parameters);
    }

    /// <summary>
    /// Query trading symbol ticker
    /// </summary>
    /// <param name="symbol">Trading symbol code</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiTicker>> GetTickerAsync(string symbol, CancellationToken ct = default)
        => SendTradFiDataRequestAsync<GateTradFiTicker>("symbols/{symbol}/tickers".Replace("{symbol}", symbol), HttpMethod.Get, ct);

    /// <summary>
    /// Create TradFi user
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiUser>> CreateUserAsync(CancellationToken ct = default)
        => SendTradFiDataRequestAsync<GateTradFiUser>("users", HttpMethod.Post, ct, true);

    /// <summary>
    /// Query account assets
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiAccountAssets>> GetAccountAssetsAsync(CancellationToken ct = default)
        => SendTradFiDataRequestAsync<GateTradFiAccountAssets>("users/assets", HttpMethod.Get, ct, true);

    /// <summary>
    /// Query fund transfer in/out records
    /// </summary>
    /// <param name="beginTime">Start time</param>
    /// <param name="endTime">End time</param>
    /// <param name="type">Transaction type</param>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Number per page, maximum 50</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiTransactionList>> GetTransactionsAsync(DateTime? beginTime = null, DateTime? endTime = null, GateTradFiTransactionType? type = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
        => GetTransactionsAsync(new GateTradFiTransactionQueryRequest
        {
            BeginTime = beginTime,
            EndTime = endTime,
            Type = type,
            Page = page,
            PageSize = pageSize,
        }, ct);

    /// <summary>
    /// Query fund transfer in/out records
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiTransactionList>> GetTransactionsAsync(GateTradFiTransactionQueryRequest request, CancellationToken ct = default)
    {
        request.PageSize?.ValidateIntBetween(nameof(request.PageSize), 1, 50);

        var parameters = new ParameterCollection();
        parameters.AddOptionalSeconds("begin_time", request.BeginTime);
        parameters.AddOptionalSeconds("end_time", request.EndTime);
        parameters.AddOptionalEnum("type", request.Type);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);

        return SendTradFiDataRequestAsync<GateTradFiTransactionList>("transactions", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Fund deposit and withdrawal
    /// </summary>
    /// <param name="asset">Asset type, currently only USDT is supported</param>
    /// <param name="change">Change quantity</param>
    /// <param name="type">Transaction type</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<object>> CreateTransactionAsync(string asset, decimal change, GateTradFiTransactionType type, CancellationToken ct = default)
        => CreateTransactionAsync(new GateTradFiTransactionRequest
        {
            Asset = asset,
            Change = change,
            Type = type,
        }, ct);

    /// <summary>
    /// Fund deposit and withdrawal
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<object>> CreateTransactionAsync(GateTradFiTransactionRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection
        {
            { "asset", request.Asset },
        };
        parameters.AddString("change", request.Change);
        parameters.AddEnum("type", request.Type);

        return SendTradFiDataRequestAsync<object>("transactions", HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Query active order list
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiOrder>>> GetOrdersAsync(CancellationToken ct = default)
        => SendTradingRequestAsync<List<GateTradFiOrder>>("orders", HttpMethod.Get, ct);

    /// <summary>
    /// Submit an order and return its queue task acknowledgement, not an order ID or fill confirmation
    /// </summary>
    /// <param name="symbol">Trading symbol code</param>
    /// <param name="side">Order side</param>
    /// <param name="volume">Order volume</param>
    /// <param name="priceType">Price type</param>
    /// <param name="price">Order price</param>
    /// <param name="takeProfitPrice">Take profit price</param>
    /// <param name="stopLossPrice">Stop loss price</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiOrderId>> PlaceOrderAsync(string symbol, GateTradFiOrderSide side, decimal volume, GateTradFiOrderPriceType priceType, decimal price, decimal? takeProfitPrice = null, decimal? stopLossPrice = null, CancellationToken ct = default)
        => PlaceOrderAsync(new GateTradFiOrderRequest
        {
            Symbol = symbol,
            Side = side,
            Volume = volume,
            PriceType = priceType,
            Price = price,
            TakeProfitPrice = takeProfitPrice,
            StopLossPrice = stopLossPrice,
        }, ct);

    /// <summary>
    /// Submit an order and return its queue task acknowledgement, not an order ID or fill confirmation
    /// </summary>
    /// <param name="request">Order request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiOrderId>> PlaceOrderAsync(GateTradFiOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Symbol)) throw new ArgumentException("A symbol is required.", nameof(request.Symbol));
        if (!Enum.IsDefined(typeof(GateTradFiOrderSide), request.Side)) throw new ArgumentOutOfRangeException(nameof(request.Side));
        if (!Enum.IsDefined(typeof(GateTradFiOrderPriceType), request.PriceType)) throw new ArgumentOutOfRangeException(nameof(request.PriceType));

        var parameters = new ParameterCollection
        {
            { "symbol", request.Symbol },
            { "side", (int)request.Side },
        };
        parameters.AddEnum("price_type", request.PriceType);
        parameters.AddString("price", request.Price);
        parameters.AddString("volume", request.Volume);
        parameters.AddOptionalString("price_tp", request.TakeProfitPrice);
        parameters.AddOptionalString("price_sl", request.StopLossPrice);

        parameters.AddOptional("leverage", request.Leverage);

        return SendTradingRequestAsync<GateTradFiOrderId>("orders", HttpMethod.Post, ct, body: parameters);
    }

    private static decimal ProtectionPrice(decimal? price, bool clear, string name)
    {
        if (clear && price == null) return 0m;
        if (!clear && price > 0) return price.Value;
        throw new ArgumentException("Specify a positive price to set or retain protection, or its clear flag alone to remove it.", name);
    }

    private static ParameterCollection ProtectionBody(decimal? takeProfit, bool clearTakeProfit, decimal? stopLoss, bool clearStopLoss)
    {
        var body = new ParameterCollection();
        body.AddString("price_tp", ProtectionPrice(takeProfit, clearTakeProfit, nameof(takeProfit)));
        body.AddString("price_sl", ProtectionPrice(stopLoss, clearStopLoss, nameof(stopLoss)));
        return body;
    }

    /// <summary>
    /// Modify order. Supply both positive TP and SL prices. To remove either, use the request overload.
    /// To retain a level, supply its verified current price. No automatic lookup or retry.
    /// </summary>
    /// <param name="orderId">Actual created order ID, not the submission queue task ID</param>
    /// <param name="price">Price</param>
    /// <param name="takeProfitPrice">Take profit price</param>
    /// <param name="stopLossPrice">Stop loss price</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>A different ID or price fails with the returned order for reconciliation.</returns>
    /// <exception cref="ArgumentException">Invalid ID, price or protection choice. No request is sent.</exception>
    public Task<RestCallResult<GateTradFiOrderUpdateResult>> UpdateOrderAsync(long orderId, decimal price, decimal? takeProfitPrice = null, decimal? stopLossPrice = null, CancellationToken ct = default)
        => UpdateOrderAsync(orderId, new GateTradFiOrderUpdateRequest
        {
            Price = price,
            TakeProfitPrice = takeProfitPrice,
            StopLossPrice = stopLossPrice,
        }, ct);

    /// <summary>
    /// Modify order. Choose each TP and SL explicitly: a positive price or its clear flag alone.
    /// To retain a level, supply its verified current price. No automatic lookup or retry.
    /// </summary>
    /// <param name="orderId">Order ID</param>
    /// <param name="request">Order update request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>A different ID or price fails with the returned order for reconciliation.</returns>
    /// <exception cref="ArgumentException">Invalid ID, price or protection choice. No request is sent.</exception>
    public Task<RestCallResult<GateTradFiOrderUpdateResult>> UpdateOrderAsync(long orderId, GateTradFiOrderUpdateRequest request, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        if (request == null) throw new ArgumentNullException(nameof(request));
        var price = request.Price;
        if (price <= 0) throw new ArgumentOutOfRangeException(nameof(request.Price));
        var parameters = ProtectionBody(request.TakeProfitPrice, request.ClearTakeProfit, request.StopLossPrice, request.ClearStopLoss);
        parameters.AddString("price", price);

        return SendTradingRequestAsync<GateTradFiOrderUpdateResult>("orders/" + orderId.ToString(CultureInfo.InvariantCulture),
            HttpMethod.Put, ct, orderId, parameters);
    }

    /// <summary>Look up order details using a log ID. Do not substitute an order ID or infer the log ID.</summary>
    public Task<RestCallResult<GateTradFiOrderLog>> GetOrderByLogIdAsync(long logId, CancellationToken ct = default)
    {
        if (logId <= 0) throw new ArgumentOutOfRangeException(nameof(logId));
        return SendTradingRequestAsync<GateTradFiOrderLog>("orders/log/" + logId.ToString(CultureInfo.InvariantCulture),
            HttpMethod.Get, ct, logId);
    }

    /// <summary>
    /// Cancel order
    /// </summary>
    /// <param name="orderId">Actual created order ID, not the submission queue task ID</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<object>> CancelOrderAsync(long orderId, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId), "Specify an actual created order ID");
        return SendTradFiDataRequestAsync<object>("orders/" + orderId.ToString(CultureInfo.InvariantCulture), HttpMethod.Delete, ct, true);
    }

    /// <summary>
    /// Query historical order list
    /// </summary>
    /// <param name="beginTime">Start time</param>
    /// <param name="endTime">End time</param>
    /// <param name="symbol">Currency pair</param>
    /// <param name="side">Order side</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiOrderHistory>>> GetOrderHistoryAsync(DateTime? beginTime = null, DateTime? endTime = null, string symbol = null, GateTradFiOrderSide? side = null, CancellationToken ct = default)
        => GetOrderHistoryAsync(new GateTradFiOrderHistoryQueryRequest
        {
            BeginTime = beginTime,
            EndTime = endTime,
            Symbol = symbol,
            Side = side,
        }, ct);

    /// <summary>
    /// Query historical order list
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiOrderHistory>>> GetOrderHistoryAsync(GateTradFiOrderHistoryQueryRequest request, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddOptionalSeconds("begin_time", request.BeginTime);
        parameters.AddOptionalSeconds("end_time", request.EndTime);
        parameters.AddOptional("symbol", request.Symbol);
        if (request.Side.HasValue) parameters.Add("side", (int)request.Side.Value);

        return SendTradFiListRequestAsync<GateTradFiOrderHistory>("orders/history", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Query active position list
    /// </summary>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<List<GateTradFiPosition>>> GetPositionsAsync(CancellationToken ct = default)
        => SendTradingRequestAsync<List<GateTradFiPosition>>("positions", HttpMethod.Get, ct);

    /// <summary>
    /// Modify position. Supply both positive TP and SL prices. To remove either, use the request overload.
    /// To retain a level, supply its verified current price. No automatic lookup or retry.
    /// </summary>
    /// <param name="positionId">Position ID</param>
    /// <param name="takeProfitPrice">Take profit price</param>
    /// <param name="stopLossPrice">Stop loss price</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Acknowledgement only; Gate does not confirm the resulting prices.</returns>
    /// <exception cref="ArgumentException">Invalid ID, price or protection choice. No request is sent.</exception>
    public Task<RestCallResult<object>> UpdatePositionAsync(long positionId, decimal? takeProfitPrice = null, decimal? stopLossPrice = null, CancellationToken ct = default)
        => UpdatePositionAsync(positionId, new GateTradFiPositionUpdateRequest
        {
            TakeProfitPrice = takeProfitPrice,
            StopLossPrice = stopLossPrice,
        }, ct);

    /// <summary>
    /// Modify position. Choose each TP and SL explicitly: a positive price or its clear flag alone.
    /// To retain a level, supply its verified current price. No automatic lookup or retry.
    /// </summary>
    /// <param name="positionId">Position ID</param>
    /// <param name="request">Position update request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns>Acknowledgement only; Gate does not confirm the resulting prices.</returns>
    /// <exception cref="ArgumentException">Invalid ID, price or protection choice. No request is sent.</exception>
    public Task<RestCallResult<object>> UpdatePositionAsync(long positionId, GateTradFiPositionUpdateRequest request, CancellationToken ct = default)
    {
        if (positionId <= 0) throw new ArgumentOutOfRangeException(nameof(positionId));
        if (request == null) throw new ArgumentNullException(nameof(request));
        var parameters = ProtectionBody(request.TakeProfitPrice, request.ClearTakeProfit, request.StopLossPrice, request.ClearStopLoss);
        return SendTradingRequestAsync<object>("positions/" + positionId.ToString(CultureInfo.InvariantCulture),
            HttpMethod.Put, ct, body: parameters);
    }

    /// <summary>
    /// Close position. Use 1 with positive volume for a partial close. Type 2 closes fully and ignores volume.
    /// </summary>
    /// <param name="positionId">Position ID</param>
    /// <param name="closeType">Close position type</param>
    /// <param name="closeVolume">Close volume</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<object>> ClosePositionAsync(long positionId, int closeType, decimal? closeVolume = null, CancellationToken ct = default)
        => ClosePositionAsync(positionId, new GateTradFiClosePositionRequest
        {
            CloseType = closeType,
            CloseVolume = closeVolume,
        }, ct);

    /// <summary>
    /// Close position. Use 1 with positive volume for a partial close. Type 2 closes fully and ignores volume.
    /// </summary>
    /// <param name="positionId">Position ID</param>
    /// <param name="request">Close position request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<object>> ClosePositionAsync(long positionId, GateTradFiClosePositionRequest request, CancellationToken ct = default)
    {
        if (positionId <= 0) throw new ArgumentOutOfRangeException(nameof(positionId));
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.CloseType is not (1 or 2)) throw new ArgumentOutOfRangeException(nameof(request.CloseType));
        if (request.CloseType == 1 && request.CloseVolume is not > 0)
            throw new ArgumentException("Partial close requires a positive volume", nameof(request.CloseVolume));
        var parameters = new ParameterCollection
        {
            { "close_type", request.CloseType },
        };
        parameters.AddOptionalString("close_volume", request.CloseVolume);

        return SendTradFiDataRequestAsync<object>("positions/{position_id}/close".Replace("{position_id}", positionId.ToString(CultureInfo.InvariantCulture)), HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Query historical position list
    /// </summary>
    /// <param name="beginTime">Start time</param>
    /// <param name="endTime">End time</param>
    /// <param name="symbol">Trading symbol</param>
    /// <param name="direction">Position direction</param>
    /// <param name="page">Page number, starting from one</param>
    /// <param name="pageSize">Number of records per page, up to 100</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiPositionHistoryList>> GetPositionHistoryAsync(DateTime? beginTime = null, DateTime? endTime = null, string symbol = null, GateTradFiPositionDirection? direction = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
        => GetPositionHistoryAsync(new GateTradFiPositionHistoryQueryRequest
        {
            Page = page,
            PageSize = pageSize,
            BeginTime = beginTime,
            EndTime = endTime,
            Symbol = symbol,
            Direction = direction,
        }, ct);

    /// <summary>
    /// Query historical position list
    /// </summary>
    /// <param name="request">Request</param>
    /// <param name="ct">Cancellation Token</param>
    /// <returns></returns>
    public Task<RestCallResult<GateTradFiPositionHistoryList>> GetPositionHistoryAsync(GateTradFiPositionHistoryQueryRequest request, CancellationToken ct = default)
    {
        request.PageSize?.ValidateIntBetween(nameof(request.PageSize), 1, 100);

        var parameters = new ParameterCollection();
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);
        parameters.AddOptionalSeconds("begin_time", request.BeginTime);
        parameters.AddOptionalSeconds("end_time", request.EndTime);
        parameters.AddOptional("symbol", request.Symbol);
        parameters.AddOptionalEnum("position_dir", request.Direction);

        return SendTradFiDataRequestAsync<GateTradFiPositionHistoryList>("positions/history", HttpMethod.Get, ct, true, parameters);
    }
}

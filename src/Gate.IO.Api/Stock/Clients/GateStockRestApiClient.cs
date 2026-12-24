namespace Gate.IO.Api.Stock;

/// <summary>
/// Gate.IO Stock REST API client
/// </summary>
/// <remarks>
/// The current documentation specifies 5 requests per second for each Stock operation except
/// exchanges, whose limit is not specified. This client does not automatically enforce these limits.
/// </remarks>
public class GateStockRestApiClient
{
    private const string Api = "api";
    private const string V4 = "4";
    private const string Stock = "stock";
    private readonly bool leadTrading;

    internal GateRestApiClient Root { get; }

    internal GateStockRestApiClient(GateRestApiClient root, bool leadTrading)
    {
        Root = root;
        this.leadTrading = leadTrading;
    }

    private Dictionary<string, string> Headers(string endpoint) => leadTrading && endpoint != "transactions"
        ? new Dictionary<string, string> { ["x-gate-trader-copy-type"] = "stock_copy" }
        : null;

    // Inspect the original JSON before default-initialized lists or string coercion hide missing data.
    private async Task<RestCallResult<T>> SendTradingRequestAsync<T>(
        string endpoint, HttpMethod method, CancellationToken ct, bool signed = false,
        ParameterCollection queryParameters = null, ParameterCollection bodyParameters = null) where T : class
    {
        var serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            CheckAdditionalContent = true,
            DateParseHandling = DateParseHandling.None,
            Converters = { new GateSensitiveEnvelopeConverter(), new GateStockAmountConverter() },
        });
        var result = await Root.SendRequestInternal<JToken>(Root.GetUrl(Api, V4, Stock, endpoint), method, ct,
            signed, queryParameters, bodyParameters, Headers(endpoint), deserializer: serializer).ConfigureAwait(false);
        if (bodyParameters != null && result.Request != null) result.Request.Body = "[stock instruction omitted]";
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid or incomplete stock response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        try
        {
            var token = result.Data;
            if (!string.IsNullOrEmpty(result.Raw))
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
                token = serializer.Deserialize<JToken>(reader);
            }

            if (token is not JObject root || root["label"]?.Type is not (null or JTokenType.String)) return Invalid();
            var label = (string)root["label"];
            if (!string.IsNullOrEmpty(label))
                return result.AsError<T>(new ServerError(0, root["message"]?.Type == JTokenType.String
                    ? (string)root["message"] : label, label));
            if (root["data"] is not JObject data || root["timestamp"]?.Type is not (null or JTokenType.Integer)
                || root.Descendants().OfType<JProperty>().Any(p => p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal)))
                return Invalid();

            if (method == HttpMethod.Post)
            {
                // Only data and timestamp are documented on placement success. A conflicting
                // top-level acknowledgement must not be hidden by an otherwise valid data.id.
                if (root.Properties().Any(p => p.Name is not ("data" or "timestamp"))
                    || data.Count != 1 || data["id"]?.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)data["id"]))
                    return Invalid();
            }
            else
            {
                if (data["list"] is not JArray list || list.Any(x => x is not JObject { HasValues: true }))
                    return Invalid();
                if (endpoint == "orders" && list.Any(row => row["order_id"]?.Type != JTokenType.String
                    || string.IsNullOrWhiteSpace((string)row["order_id"])))
                    return Invalid();
                if (endpoint == "orders/deals" && list.Any(row =>
                    !GateOrderIdentity.TryRead(row["order_id"], out var id) || id != (long)queryParameters["order_id"]))
                    return Invalid();
                if (endpoint is "orders" or "positions") return result.As(list.ToObject<T>(serializer));
            }
            return result.As(data.ToObject<T>(serializer));
        }
        catch (JsonException) { return Invalid(); }
        catch (OverflowException) { return Invalid(); }
    }

    private async Task<RestCallResult<T>> SendDataRequestAsync<T>(
        string endpoint,
        HttpMethod method,
        CancellationToken ct,
        bool signed = false,
        ParameterCollection queryParameters = null,
        ParameterCollection bodyParameters = null) where T : class
    {
        var result = await Root.SendRequestInternal<GateStockResponse<T>>(
            Root.GetUrl(Api, V4, Stock, endpoint),
            method,
            ct,
            signed,
            queryParameters,
            bodyParameters,
            headerParameters: Headers(endpoint)).ConfigureAwait(false);

        if (!result.Success)
            return result.As<T>(default);

        if (!string.IsNullOrEmpty(result.Data?.Label))
            return result.AsError<T>(new ServerError(result.Data.Message ?? result.Data.Label, result.Data.Label));
        var data = result.Data?.Data;
        if (data == null && endpoint is "users/margin-feature" or "users/balance-records")
            return result.AsError<T>(new DeserializeError("Missing stock result data", null));
        if (data == null && typeof(T) == typeof(object))
            data = (T)(object)new object();

        return result.As(data);
    }

    private async Task<RestCallResult<List<T>>> SendListRequestAsync<T>(
        string endpoint,
        HttpMethod method,
        CancellationToken ct,
        bool signed = false,
        ParameterCollection queryParameters = null,
        ParameterCollection bodyParameters = null) where T : class
    {
        var result = await SendDataRequestAsync<GateStockList<T>>(
            endpoint,
            method,
            ct,
            signed,
            queryParameters,
            bodyParameters).ConfigureAwait(false);

        if (!result.Success)
            return result.As<List<T>>([]);

        return result.As(result.Data?.List ?? []);
    }

    /// <summary>
    /// Query stock account assets
    /// </summary>
    public Task<RestCallResult<GateStockAssets>> GetAssetsAsync(
        GateStockPnlCalculationType? pnlCalculationType = null,
        GateStockPnlPriceType? pnlPriceType = null,
        CancellationToken ct = default)
        => GetAssetsAsync(new GateStockAssetQueryRequest
        {
            PnlCalculationType = pnlCalculationType,
            PnlPriceType = pnlPriceType,
        }, ct);

    /// <summary>
    /// Query stock account assets
    /// </summary>
    public Task<RestCallResult<GateStockAssets>> GetAssetsAsync(GateStockAssetQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        var parameters = new ParameterCollection();
        parameters.AddOptionalEnum("pnl_calc_type", request.PnlCalculationType);
        parameters.AddOptionalEnum("pnl_calc_price", request.PnlPriceType);

        return SendDataRequestAsync<GateStockAssets>("users/assets", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>Explicitly enable or disable margin financing. No borrowing or order is placed by this method.</summary>
    public Task<RestCallResult<JObject>> SetMarginFeatureAsync(bool enabled, CancellationToken ct = default)
        => SendDataRequestAsync<JObject>("users/margin-feature", HttpMethod.Put, ct, true,
            bodyParameters: new ParameterCollection { { "margin_feature", enabled } });

    /// <summary>Read executions for one order. The server caps page size at 100.</summary>
    public Task<RestCallResult<GateStockPage<GateStockOrderDeal>>> GetOrderDealsAsync(long orderId, int? page = null, int? pageSize = null, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        if (page <= 0 || pageSize <= 0) throw new ArgumentException("Invalid page or page size");
        var parameters = new ParameterCollection { { "order_id", orderId } };
        parameters.AddOptional("page", page);
        parameters.AddOptional("page_size", pageSize);
        return SendTradingRequestAsync<GateStockPage<GateStockOrderDeal>>("orders/deals", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>Read the authenticated user's stock account records. Detail is omitted by default.</summary>
    public Task<RestCallResult<GateStockPage<GateStockBalanceRecord>>> GetBalanceRecordsAsync(GateStockBalanceRecordQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockBalanceRecordQueryRequest();
        if (request.Page <= 0 || request.PageSize <= 0) throw new ArgumentException("Invalid page or page size");
        if (request.BeginTime >= request.EndTime) throw new ArgumentException("End time must be after begin time");
        if (request.SortDirection is not (null or "asc" or "desc")) throw new ArgumentOutOfRangeException(nameof(request.SortDirection));
        var parameters = new ParameterCollection();
        parameters.AddOptional("type", request.Type);
        parameters.AddOptional("business", request.Business);
        parameters.AddOptional("symbol", request.Symbol);
        parameters.AddOptional("begin_time", request.BeginTime);
        parameters.AddOptional("end_time", request.EndTime);
        parameters.AddOptional("start_id", request.StartId);
        parameters.AddOptional("sort_direction", request.SortDirection);
        parameters.AddOptional("include_detail", request.IncludeDetail?.ToString().ToLowerInvariant());
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);
        return SendDataRequestAsync<GateStockPage<GateStockBalanceRecord>>("users/balance-records", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Query stock symbols
    /// </summary>
    public Task<RestCallResult<GateStockPage<GateStockSymbol>>> GetSymbolsAsync(GateStockSymbolQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockSymbolQueryRequest();
        ValidateFilter(request.Exchange, nameof(request.Exchange));
        ValidatePage(request.Page, request.PageSize);

        var parameters = new ParameterCollection();
        parameters.AddOptional("symbols", JoinValues(request.Symbols));
        parameters.AddOptionalEnum("exchange", request.Exchange);
        parameters.AddOptional("with_desc_i18n", request.IncludeLocalizedDescriptions?.ToString().ToLowerInvariant());
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);

        return SendTradingRequestAsync<GateStockPage<GateStockSymbol>>("symbols", HttpMethod.Get, ct, queryParameters: parameters);
    }

    /// <summary>
    /// Query stock symbol details
    /// </summary>
    public Task<RestCallResult<GateStockPage<GateStockSymbolDetails>>> GetSymbolDetailsAsync(GateStockSymbolDetailsQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockSymbolDetailsQueryRequest();
        ValidateFilter(request.Exchange, nameof(request.Exchange));
        ValidatePage(request.Page, request.PageSize);

        var parameters = new ParameterCollection();
        parameters.AddOptional("symbols", JoinValues(request.Symbols));
        parameters.AddOptionalEnum("exchange", request.Exchange);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);

        return SendTradingRequestAsync<GateStockPage<GateStockSymbolDetails>>("symbols/detail", HttpMethod.Get, ct, queryParameters: parameters);
    }

    /// <summary>
    /// Query a stock symbol order book
    /// </summary>
    public Task<RestCallResult<GateStockOrderBook>> GetOrderBookAsync(string symbol, CancellationToken ct = default)
    {
        ValidateRequired(symbol, nameof(symbol));
        return SendDataRequestAsync<GateStockOrderBook>($"market/{Uri.EscapeDataString(symbol.Trim())}/orderbook", HttpMethod.Get, ct);
    }

    /// <summary>
    /// Query active stock orders
    /// </summary>
    public Task<RestCallResult<List<GateStockOrder>>> GetOrdersAsync(string symbol = null, CancellationToken ct = default)
    {
        var parameters = new ParameterCollection();
        parameters.AddOptional("symbol", string.IsNullOrWhiteSpace(symbol) ? null : symbol.Trim());
        return SendTradingRequestAsync<List<GateStockOrder>>("orders", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Place a day order. Only limit orders take a price. Optional client IDs allow 30 Unicode characters.
    /// </summary>
    public Task<RestCallResult<GateStockOrderId>> PlaceOrderAsync(
        string symbol,
        GateStockOrderSide side,
        decimal volume,
        GateStockOrderPriceType priceType,
        GateStockTradingSession tradingSession,
        decimal? price = null,
        string clientOrderId = null,
        CancellationToken ct = default)
        => PlaceOrderAsync(new GateStockOrderRequest
        {
            Symbol = symbol,
            Side = side,
            Volume = volume,
            PriceType = priceType,
            TradingSession = tradingSession,
            Price = price,
            ClientOrderId = clientOrderId,
        }, ct);

    /// <summary>
    /// Place a day order. Only limit orders take a price. Optional client IDs allow 30 Unicode characters.
    /// </summary>
    public Task<RestCallResult<GateStockOrderId>> PlaceOrderAsync(GateStockOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateRequired(request.Symbol, nameof(request.Symbol));
        if (request.Volume <= 0) throw new ArgumentOutOfRangeException(nameof(request.Volume), "Volume must be greater than zero.");
        if (!Enum.IsDefined(typeof(GateStockOrderSide), request.Side)) throw new ArgumentOutOfRangeException(nameof(request.Side));
        if (!Enum.IsDefined(typeof(GateStockOrderPriceType), request.PriceType)) throw new ArgumentOutOfRangeException(nameof(request.PriceType));
        if (!Enum.IsDefined(typeof(GateStockTradingSession), request.TradingSession)) throw new ArgumentOutOfRangeException(nameof(request.TradingSession));
        if (request.TimeInForce != GateStockTimeInForce.Day) throw new ArgumentOutOfRangeException(nameof(request.TimeInForce), "The current Stock API supports day orders only.");
        if (request.PriceType == GateStockOrderPriceType.Limit && (!request.Price.HasValue || request.Price <= 0))
            throw new ArgumentException("A positive price is required for a limit order.", nameof(request));
        if (request.PriceType == GateStockOrderPriceType.Limit && request.TradingSession != GateStockTradingSession.All)
            throw new ArgumentException("Limit orders support the all trading session only.", nameof(request));
        if (request.PriceType == GateStockOrderPriceType.Market && request.TradingSession != GateStockTradingSession.Regular)
            throw new ArgumentException("Market orders support the regular trading session only.", nameof(request));
        if (request.PriceType == GateStockOrderPriceType.Market && request.Price.HasValue)
            throw new ArgumentException("Market orders cannot specify a price.", nameof(request.Price));
        var clientOrderId = ValidateClientOrderId(request.ClientOrderId);

        var parameters = new ParameterCollection();
        parameters.AddString("volume", request.Volume);
        parameters.Add("symbol", request.Symbol.Trim());
        parameters.Add("side", (int)request.Side);
        parameters.AddEnum("price_type", request.PriceType);
        parameters.AddEnum("trading_session", request.TradingSession);
        parameters.AddEnum("time_in_force", request.TimeInForce);
        parameters.AddOptionalString("price", request.Price);
        parameters.AddOptional("client_order_id", clientOrderId);

        return SendTradingRequestAsync<GateStockOrderId>("orders", HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Cancel all active stock orders
    /// </summary>
    public Task<RestCallResult<object>> CancelAllOrdersAsync(CancellationToken ct = default)
        => SendDataRequestAsync<object>("orders", HttpMethod.Delete, ct, true);

    /// <summary>
    /// Query historical stock orders
    /// </summary>
    public Task<RestCallResult<GateStockPage<GateStockOrderHistory>>> GetOrderHistoryAsync(GateStockOrderHistoryQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockOrderHistoryQueryRequest();
        ValidatePage(request.Page, request.PageSize);
        ValidateTimeRange(request.BeginTime, request.EndTime);

        var orderIds = request.OrderIds?.ToList() ?? [];
        if (orderIds.Count > 20) throw new ArgumentOutOfRangeException(nameof(request.OrderIds), "A maximum of 20 order identifiers can be queried.");
        if (orderIds.Any(x => x <= 0)) throw new ArgumentOutOfRangeException(nameof(request.OrderIds), "Order identifiers must be positive.");

        var parameters = new ParameterCollection();
        parameters.AddOptional("symbol", string.IsNullOrWhiteSpace(request.Symbol) ? null : request.Symbol.Trim());
        parameters.AddOptional("order_ids", orderIds.Count == 0
            ? null
            : string.Join(",", orderIds.Select(x => x.ToString(CultureInfo.InvariantCulture))));
        parameters.AddOptionalSeconds("begin_time", request.BeginTime);
        parameters.AddOptionalSeconds("end_time", request.EndTime);
        parameters.AddOptionalEnum("side", request.Side);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);

        return SendDataRequestAsync<GateStockPage<GateStockOrderHistory>>("orders/history", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Update a stock order
    /// </summary>
    public Task<RestCallResult<GateStockOrderUpdateResult>> UpdateOrderAsync(long orderId, decimal volume, decimal price, CancellationToken ct = default)
        => UpdateOrderAsync(orderId, new GateStockOrderUpdateRequest { Volume = volume, Price = price }, ct);

    /// <summary>
    /// Update a stock order
    /// </summary>
    public Task<RestCallResult<GateStockOrderUpdateResult>> UpdateOrderAsync(long orderId, GateStockOrderUpdateRequest request, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Volume <= 0) throw new ArgumentOutOfRangeException(nameof(request.Volume));
        if (request.Price <= 0) throw new ArgumentOutOfRangeException(nameof(request.Price));

        var parameters = new ParameterCollection();
        parameters.AddString("volume", request.Volume);
        parameters.AddString("price", request.Price);

        return SendDataRequestAsync<GateStockOrderUpdateResult>($"orders/{orderId}", HttpMethod.Put, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Cancel a stock order
    /// </summary>
    public Task<RestCallResult<object>> CancelOrderAsync(long orderId, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        return SendDataRequestAsync<object>($"orders/{orderId}", HttpMethod.Delete, ct, true);
    }

    /// <summary>
    /// Query stock positions
    /// </summary>
    public Task<RestCallResult<List<GateStockPosition>>> GetPositionsAsync(GateStockPositionQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockPositionQueryRequest();
        ValidateFilter(request.PnlCalculationType, nameof(request.PnlCalculationType));
        ValidateFilter(request.PnlPriceType, nameof(request.PnlPriceType));
        ValidateFilter(request.Exchange, nameof(request.Exchange));

        var parameters = new ParameterCollection();
        parameters.AddOptionalEnum("pnl_calc_type", request.PnlCalculationType);
        parameters.AddOptionalEnum("pnl_calc_price", request.PnlPriceType);
        parameters.AddOptional("symbol", string.IsNullOrWhiteSpace(request.Symbol) ? null : request.Symbol.Trim());
        parameters.AddOptionalEnum("exchange", request.Exchange);

        return SendTradingRequestAsync<List<GateStockPosition>>("positions", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Close a stock position
    /// </summary>
    public Task<RestCallResult<GateStockPositionCloseResult>> ClosePositionAsync(GateStockClosePositionRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        ValidateRequired(request.Symbol, nameof(request.Symbol));
        if (!Enum.IsDefined(typeof(GateStockPositionCloseType), request.CloseType)) throw new ArgumentOutOfRangeException(nameof(request.CloseType));
        if (request.CloseType == GateStockPositionCloseType.Partial && (!request.CloseVolume.HasValue || request.CloseVolume <= 0))
            throw new ArgumentException("A positive close volume is required for a partial close.", nameof(request));

        var parameters = new ParameterCollection
        {
            { "symbol", request.Symbol.Trim() },
        };
        parameters.AddOptionalString("close_volume", request.CloseVolume);
        parameters.Add("close_type", (int)request.CloseType);

        return SendDataRequestAsync<GateStockPositionCloseResult>("positions/close", HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Query stock account transactions
    /// </summary>
    public Task<RestCallResult<GateStockPage<GateStockTransaction>>> GetTransactionsAsync(GateStockTransactionQueryRequest request = null, CancellationToken ct = default)
    {
        request ??= new GateStockTransactionQueryRequest();

        var parameters = new ParameterCollection();
        if (!string.IsNullOrWhiteSpace(request.ReferenceId))
        {
            parameters.Add("ref_id", request.ReferenceId.Trim());
        }
        else
        {
            ValidatePage(request.Page, request.PageSize);
            ValidateTimeRange(request.BeginTime, request.EndTime);
            parameters.AddOptionalSeconds("begin_time", request.BeginTime);
            parameters.AddOptionalSeconds("end_time", request.EndTime);
            parameters.AddOptionalEnum("type", request.Type);
            parameters.AddOptional("page", request.Page);
            parameters.AddOptional("page_size", request.PageSize);
        }

        return SendDataRequestAsync<GateStockPage<GateStockTransaction>>("transactions", HttpMethod.Get, ct, true, parameters);
    }

    /// <summary>
    /// Transfer funds into or out of the stock account
    /// </summary>
    public Task<RestCallResult<object>> CreateTransactionAsync(GateStockTransferRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (!string.Equals(request.Asset, "USDT", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The current Stock API supports USDT transfers only.", nameof(request.Asset));
        ValidateRequired(request.ReferenceId, nameof(request.ReferenceId));
        if (!Enum.IsDefined(typeof(GateStockTransferType), request.Type)) throw new ArgumentOutOfRangeException(nameof(request.Type));

        var parameters = new ParameterCollection
        {
            { "asset", "USDT" },
            { "ref_id", request.ReferenceId.Trim() },
        };
        parameters.AddString("change", request.Change);
        parameters.AddEnum("type", request.Type);

        return SendDataRequestAsync<object>("transactions", HttpMethod.Post, ct, true, bodyParameters: parameters);
    }

    /// <summary>
    /// Query supported stock exchanges
    /// </summary>
    /// <remarks>The official documentation marks this endpoint public, but Gate production currently requires API v4 authentication.</remarks>
    public Task<RestCallResult<List<GateStockExchangeInfo>>> GetExchangesAsync(CancellationToken ct = default)
        => SendListRequestAsync<GateStockExchangeInfo>("exchanges", HttpMethod.Get, ct, true);

    /// <summary>
    /// Query fee rates for Japanese and Korean stocks
    /// </summary>
    public Task<RestCallResult<List<GateStockFeeRate>>> GetFeeRatesAsync(CancellationToken ct = default)
        => SendListRequestAsync<GateStockFeeRate>("fee-rate", HttpMethod.Get, ct);

    private static void ValidateFilter<T>(T? value, string name) where T : struct, Enum
    {
        if (value.HasValue && !Enum.IsDefined(typeof(T), value.Value))
            throw new ArgumentOutOfRangeException(name);
    }

    private static string ValidateClientOrderId(string clientOrderId)
    {
        if (string.IsNullOrWhiteSpace(clientOrderId)) return null;
        if (char.IsWhiteSpace(clientOrderId[0]) || char.IsWhiteSpace(clientOrderId[clientOrderId.Length - 1]))
            throw new ArgumentException("Client order ID cannot begin or end with whitespace.", nameof(clientOrderId));

        // Stock maxLength counts Unicode characters, not UTF-16 code units or UTF-8 bytes.
        int count = 0;
        for (int i = 0; i < clientOrderId.Length; i++)
        {
            if (++count > 30) throw new ArgumentException("Client order ID exceeds 30 characters.", nameof(clientOrderId));
            if (!char.IsSurrogate(clientOrderId[i])) continue;
            if (!char.IsSurrogatePair(clientOrderId, i))
                throw new ArgumentException("Client order ID contains an invalid Unicode character.", nameof(clientOrderId));
            i++;
        }
        return clientOrderId;
    }

    private static string JoinValues(IEnumerable<string> values)
    {
        var normalized = values?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList() ?? [];
        return normalized.Count == 0 ? null : string.Join(",", normalized);
    }

    private static void ValidatePage(int? page, int? pageSize)
    {
        page?.ValidateIntBetween(nameof(page), 1, int.MaxValue);
        pageSize?.ValidateIntBetween(nameof(pageSize), 1, 500);
    }

    private static void ValidateTimeRange(DateTime? beginTime, DateTime? endTime)
    {
        if (!beginTime.HasValue || !endTime.HasValue) return;
        if (endTime < beginTime) throw new ArgumentException("End time cannot be earlier than begin time.", nameof(endTime));
        if (endTime > beginTime.Value.AddMonths(3)) throw new ArgumentException("The requested time range cannot exceed three months.", nameof(endTime));
    }

    private static void ValidateRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value is required.", parameterName);
    }
}

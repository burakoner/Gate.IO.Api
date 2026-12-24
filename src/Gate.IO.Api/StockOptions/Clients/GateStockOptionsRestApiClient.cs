namespace Gate.IO.Api.StockOptions;

/// <summary>Stock option market data, positions and trading. Separate from stock and crypto options.</summary>
public class GateStockOptionsRestApiClient
{
    private readonly GateRestApiClient _client;

    internal GateStockOptionsRestApiClient(GateRestApiClient client) => _client = client;

    /// <summary>Public SEC, TAF, OCC, ORF and CAT fee configuration.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionFeeRates>>> GetFeeRatesAsync(CancellationToken ct = default)
        => SendAsync<GateStockOptionFeeRates>("fee-rate", HttpMethod.Get, ct, false);

    /// <summary>Public underlying list. Omit to request all, or pass comma-separated symbols.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionList<GateStockOptionUnderlying>>>> GetUnderlyingsAsync(
        string underlyings = null, CancellationToken ct = default)
    {
        if (underlyings != null)
            foreach (var item in underlyings.Split(',')) Single(item, nameof(underlyings));
        var query = new ParameterCollection();
        query.AddOptional("underlyings", underlyings);
        return SendAsync<GateStockOptionList<GateStockOptionUnderlying>>("underlyings", HttpMethod.Get, ct, false, query);
    }

    /// <summary>Public contract terms for one underlying. Omit the option type for both calls and puts.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionPage<GateStockOptionContract>>>> GetContractsAsync(
        string underlying, string exchange = null, string expirationDate = null, GateStockOptionType? optionType = null,
        int? page = null, int? pageSize = null, CancellationToken ct = default)
    {
        if (exchange != null && exchange != "us") throw new ArgumentOutOfRangeException(nameof(exchange));
        if (optionType == GateStockOptionType.All) throw new ArgumentOutOfRangeException(nameof(optionType));
        var query = MarketQuery(underlying, expirationDate, optionType);
        query.AddOptional("exchange", exchange);
        AddPage(query, page, pageSize, 1000);
        return SendAsync<GateStockOptionPage<GateStockOptionContract>>("contracts", HttpMethod.Get, ct, false, query);
    }

    /// <summary>Public expiration calendar for one underlying.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionExpirations>>> GetExpirationsAsync(
        string underlying, CancellationToken ct = default)
        => SendAsync<GateStockOptionExpirations>("market/expirations", HttpMethod.Get, ct, false, MarketQuery(underlying));

    /// <summary>Public chain for a calendar date in yyyy-MM-dd format. Omit the type or select All for both types.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionChain>>> GetChainAsync(
        string underlying, string expirationDate, GateStockOptionType? optionType = null, CancellationToken ct = default)
    {
        if (expirationDate == null) throw new ArgumentNullException(nameof(expirationDate));
        return SendAsync<GateStockOptionChain>("market/chain", HttpMethod.Get, ct, false,
            MarketQuery(underlying, expirationDate, optionType));
    }

    /// <summary>Public best bid and ask prices. No size data. Both sides may be empty for an unknown contract.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderBook>>> GetOrderBookAsync(
        string symbol, CancellationToken ct = default)
    {
        Single(symbol, nameof(symbol));
        if (symbol is "." or ".." || symbol.IndexOfAny(new[] { '/', '\\', '?', '#', '%' }) >= 0)
            throw new ArgumentException("Expected a contract symbol", nameof(symbol));
        return SendAsync<GateStockOptionOrderBook>("market/" + Uri.EscapeDataString(symbol) + "/orderbook", HttpMethod.Get, ct, false);
    }

    /// <summary>Signed positions and total daily PnL, including positions fully closed today.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionPositions>>> GetPositionsAsync(
        string underlying = null, string symbol = null, GateStockOptionPnlPriceType? priceType = null, CancellationToken ct = default)
    {
        var query = Filters(underlying, symbol);
        if (priceType.HasValue) query.AddEnum("price_type", Defined(priceType.Value, nameof(priceType)));
        return SendAsync<GateStockOptionPositions>("positions", HttpMethod.Get, ct, query: query);
    }

    /// <summary>Signed unpaginated open and partially filled orders.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionList<GateStockOptionOrder>>>> GetOrdersAsync(
        string underlying = null, string symbol = null, GateStockOptionOrderSide? side = null, CancellationToken ct = default)
        => SendAsync<GateStockOptionList<GateStockOptionOrder>>("orders", HttpMethod.Get, ct, query: Filters(underlying, symbol, side));

    /// <summary>Signed details of one current or terminal order.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderDetail>>> GetOrderAsync(long orderId, CancellationToken ct = default)
        => SendAsync<GateStockOptionOrderDetail>(OrderPath(orderId), HttpMethod.Get, ct, expectedId: orderId);

    /// <summary>Signed terminal orders by creation time (Unix seconds). Up to 100 per page.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionPage<GateStockOptionOrderDetail>>>> GetOrderHistoryAsync(
        string underlying = null, string symbol = null, GateStockOptionOrderSide? side = null,
        DateTime? beginTime = null, DateTime? endTime = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
    {
        if (beginTime?.ToUniversalTime() > endTime?.ToUniversalTime())
            throw new ArgumentException("Begin time must not follow end time", nameof(beginTime));
        var query = Filters(underlying, symbol, side);
        query.AddOptional("begin_time", beginTime?.ConvertToSeconds());
        query.AddOptional("end_time", endTime?.ConvertToSeconds());
        AddPage(query, page, pageSize, 100);
        return SendAsync<GateStockOptionPage<GateStockOptionOrderDetail>>("orders/history", HttpMethod.Get, ct, query: query);
    }

    private static ParameterCollection MarketQuery(string underlying, string expirationDate = null, GateStockOptionType? optionType = null)
    {
        var query = new ParameterCollection { { "underlying", Single(underlying, nameof(underlying)) } };
        if (expirationDate != null && !IsDate(expirationDate))
            throw new ArgumentException("Expected yyyy-MM-dd", nameof(expirationDate));
        query.AddOptional("expiration_date", expirationDate);
        if (optionType.HasValue) query.AddEnum("option_type", Defined(optionType.Value, nameof(optionType)));
        return query;
    }

    private static bool IsDate(string value)
        => DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private static ParameterCollection Filters(string underlying, string symbol, GateStockOptionOrderSide? side = null)
    {
        var query = new ParameterCollection();
        if (underlying != null) query.Add("underlying", Single(underlying, nameof(underlying)));
        if (symbol != null) query.Add("symbol", Single(symbol, nameof(symbol)));
        if (side.HasValue) query.Add("side", (int)Defined(side.Value, nameof(side)));
        return query;
    }

    private static void AddPage(ParameterCollection query, int? page, int? pageSize, int maximum)
    {
        if (page <= 0) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize <= 0 || pageSize > maximum) throw new ArgumentOutOfRangeException(nameof(pageSize));
        query.AddOptional("page", page);
        query.AddOptional("page_size", pageSize);
    }

    /// <summary>Submit an order. Verify current contract terms and available long quantity before selling.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderResult>>> PlaceOrderAsync(
        string symbol, GateStockOptionOrderSide side, GateStockOptionOrderType orderType, GateStockOptionTimeInForce timeInForce,
        decimal quantity, decimal? price = null, string clientOrderId = null, CancellationToken ct = default)
        => PlaceOrderAsync(new GateStockOptionOrderRequest
        {
            Symbol = symbol, Side = side, OrderType = orderType, TimeInForce = timeInForce, Quantity = quantity,
            Price = price, ClientOrderId = clientOrderId,
        }, ct);

    /// <summary>Submit a buy or sell order. An order ID does not imply a fill.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderResult>>> PlaceOrderAsync(
        GateStockOptionOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var order = request with { ClientOrderId = ClientId(request.ClientOrderId) };
        ValidateOrder(order.Symbol, order.OrderType, order.Quantity, order.Price);
        Defined(order.Side, nameof(order.Side));
        Defined(order.TimeInForce, nameof(order.TimeInForce));
        if (order.OrderType == GateStockOptionOrderType.Market && order.TimeInForce != GateStockOptionTimeInForce.Day)
            throw new ArgumentException("Market orders require day validity", nameof(request));
        if (order.ClientOrderId != null && Encoding.UTF8.GetByteCount(order.ClientOrderId) > 30)
            throw new ArgumentException("Client order ID exceeds 30 UTF-8 bytes", nameof(request));
        return SendAsync<GateStockOptionOrderResult>("orders", HttpMethod.Post, ct, instruction: order);
    }

    /// <summary>Submit a day closing order. Supply a positive quantity, never an implicit full close.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionCloseResult>>> ClosePositionAsync(
        string symbol, decimal quantity, GateStockOptionOrderType orderType, decimal? price = null,
        string clientOrderId = null, CancellationToken ct = default)
        => ClosePositionAsync(new GateStockOptionClosePositionRequest
        {
            Symbol = symbol, OrderType = orderType, Quantity = quantity, Price = price, ClientOrderId = clientOrderId,
        }, ct);

    /// <summary>Gate determines the side from the position. The client requires an explicit order type.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionCloseResult>>> ClosePositionAsync(
        GateStockOptionClosePositionRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var order = request with { ClientOrderId = ClientId(request.ClientOrderId) };
        ValidateOrder(order.Symbol, order.OrderType, order.Quantity, order.Price);
        return SendAsync<GateStockOptionCloseResult>("positions/close", HttpMethod.Post, ct, instruction: order);
    }

    /// <summary>Amend a limit order. Total quantity must cover existing fills.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderResult>>> UpdateOrderAsync(
        long orderId, decimal price, decimal quantity, CancellationToken ct = default)
        => UpdateOrderAsync(orderId, new GateStockOptionOrderUpdateRequest { Price = price, Quantity = quantity }, ct);

    /// <summary>Amend a limit order with a new price and total quantity.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderResult>>> UpdateOrderAsync(
        long orderId, GateStockOptionOrderUpdateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var order = request with { };
        if (order.Price <= 0) throw new ArgumentOutOfRangeException(nameof(request.Price));
        if (order.Quantity <= 0) throw new ArgumentOutOfRangeException(nameof(request.Quantity));
        return SendAsync<GateStockOptionOrderResult>(OrderPath(orderId), HttpMethod.Put, ct, instruction: order, expectedId: orderId);
    }

    /// <summary>Request cancellation of one limit order. Existing fills are unaffected.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionOrderResult>>> CancelOrderAsync(long orderId, CancellationToken ct = default)
        => SendAsync<GateStockOptionOrderResult>(OrderPath(orderId), HttpMethod.Delete, ct, expectedId: orderId);

    /// <summary>Request cancellation of all option limit orders for this account, without filters.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionCancelResult>>> CancelAllOrdersAsync(CancellationToken ct = default)
        => SendAsync<GateStockOptionCancelResult>("orders", HttpMethod.Delete, ct);

    /// <summary>Cancel matching option limit orders only. At least one filter is required.</summary>
    public Task<RestCallResult<GateStockOptionResponse<GateStockOptionCancelResult>>> CancelOrdersAsync(
        GateStockOptionCancelOrdersRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var filters = request with { };
        if (filters.Underlying == null && filters.Symbol == null && filters.Side == null)
            throw new ArgumentException("At least one filter is required. Use CancelAllOrdersAsync for all orders.", nameof(request));
        if (filters.Underlying != null) Single(filters.Underlying, nameof(filters.Underlying));
        if (filters.Symbol != null) Single(filters.Symbol, nameof(filters.Symbol));
        if (filters.Side.HasValue) Defined(filters.Side.Value, nameof(filters.Side));
        return SendAsync<GateStockOptionCancelResult>("orders", HttpMethod.Delete, ct, instruction: filters);
    }

    private static string ClientId(string id) => string.IsNullOrWhiteSpace(id) ? null : id;

    private static void ValidateOrder(string symbol, GateStockOptionOrderType type, decimal quantity, decimal? price)
    {
        Single(symbol, nameof(symbol));
        Defined(type, nameof(type));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (type == GateStockOptionOrderType.Limit && price is not > 0)
            throw new ArgumentOutOfRangeException(nameof(price), "A limit order requires a positive price");
        if (type == GateStockOptionOrderType.Market && price.HasValue)
            throw new ArgumentException("A market order cannot specify a price", nameof(price));
    }

    private static string OrderPath(long orderId)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        return "orders/" + orderId.ToString(CultureInfo.InvariantCulture);
    }

    private static T Defined<T>(T value, string name) where T : struct, Enum
        => Enum.IsDefined(typeof(T), value) ? value : throw new ArgumentOutOfRangeException(name);

    private static string Single(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c == ','))
            throw new ArgumentException("Expected a single nonblank symbol", name);
        return value;
    }

    private static bool Valid(object value) => value switch
    {
        GateStockOptionList<GateStockOptionUnderlying> rows => rows.List.All(x =>
            !string.IsNullOrWhiteSpace(x?.Underlying) && x.Descriptions?.Contains(null) != true),
        GateStockOptionPage<GateStockOptionContract> page => page.Total is not < 0 && page.TotalPages is not < 0 &&
            page.List.All(x => !string.IsNullOrWhiteSpace(x?.Symbol) && x.OptionType != GateStockOptionType.All
                && (x.ExpirationDate == null || IsDate(x.ExpirationDate)) && (x.SettlementDate == null || IsDate(x.SettlementDate))),
        GateStockOptionExpirations dates => dates.List?.All(x => IsDate(x?.ExpirationDate)) == true,
        GateStockOptionChain chain => (chain.ExpirationDate == null || IsDate(chain.ExpirationDate)) &&
            chain.List?.All(x => !string.IsNullOrWhiteSpace(x?.Symbol) && x.OptionType != GateStockOptionType.All) == true,
        GateStockOptionOrderBook book => ValidSide(book.Bids) && ValidSide(book.Asks),
        GateStockOptionPositions positions => positions.List?.All(x => !string.IsNullOrWhiteSpace(x?.Symbol)) == true,
        GateStockOptionList<GateStockOptionOrder> orders => orders.List.All(x =>
            x?.Status is GateStockOptionOrderStatus.New or GateStockOptionOrderStatus.PartiallyFilled),
        GateStockOptionPage<GateStockOptionOrderDetail> history => history.Total is not < 0 && history.TotalPages is not < 0 &&
            history.List.All(x => x?.Status is GateStockOptionOrderStatus.Filled or GateStockOptionOrderStatus.Canceled or GateStockOptionOrderStatus.Rejected),
        GateStockOptionOrderDetail detail => detail.Status.HasValue,
        _ => value != null,
    };

    private static bool ValidSide(List<GateStockOptionPriceLevel> side)
        => side != null && (side.Count == 0 || side.Count == 1 && side[0]?.Price != null);

    private async Task<RestCallResult<GateStockOptionResponse<T>>> SendAsync<T>(
        string path, HttpMethod method, CancellationToken ct, bool signed = true,
        ParameterCollection query = null, object instruction = null, long? expectedId = null) where T : class
    {
        ParameterCollection body = null;
        if (instruction != null)
        {
            body = new ParameterCollection();
            body.SetBody(instruction);
        }

        var serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
            CheckAdditionalContent = true,
            Converters = { new GateSensitiveEnvelopeConverter() },
        });
        var result = await _client.SendRequestInternal<JToken>(_client.GetUrl("api", "4", "stock_options", path),
            method, ct, signed, query, body, deserializer: serializer).ConfigureAwait(false);
        if (body != null && result.Request != null) result.Request.Body = "[stock option instruction omitted]";
        RestCallResult<GateStockOptionResponse<T>> Invalid() => result.AsError<GateStockOptionResponse<T>>(
            new DeserializeError("Invalid or incomplete stock option response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<GateStockOptionResponse<T>>(null);

        try
        {
            var token = result.Data;
            if (!string.IsNullOrEmpty(result.Raw))
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
                token = serializer.Deserialize<JToken>(reader);
            }
            if (token is not JObject root || root["label"]?.Type != JTokenType.String) return Invalid();
            var label = (string)root["label"];
            if (label != "")
                return result.AsError<GateStockOptionResponse<T>>(new ServerError(0,
                    root["message"]?.Type == JTokenType.String ? (string)root["message"] : label, label));

            if (root["data"] is not JObject { HasValues: true } data || root["timestamp"]?.Type != JTokenType.Integer
                || root.Descendants().OfType<JProperty>().Any(p => p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal)))
                return Invalid();

            // Each write has exactly one acknowledgement: id, order_id or success.
            // Reject contradictory IDs, extra success flags and case aliases before Json.NET binds them.
            if (method != HttpMethod.Get)
            {
                var field = typeof(T) == typeof(GateStockOptionOrderResult) ? "id"
                    : typeof(T) == typeof(GateStockOptionCloseResult) ? "order_id" : "success";
                if (data.Count != 1 || data[field] == null) return Invalid();
            }

            var response = root.ToObject<GateStockOptionResponse<T>>(serializer);
            var value = response.Data;
            if (value is GateStockOptionCancelResult cancel && cancel.Success != true)
                return cancel.Success == null ? Invalid() : result.AsError<GateStockOptionResponse<T>>(
                    new ServerError("Gate did not confirm the cancellation request"));
            if (expectedId.HasValue && (value is GateStockOptionOrderResult action && action.Id != expectedId
                || value is GateStockOptionOrderDetail detail && detail.OrderId != expectedId))
                return new RestCallResult<GateStockOptionResponse<T>>(result.Request, result.Response, response, result.Raw,
                    new DeserializeError("Returned stock option order ID differs from request; reconcile before retrying", null));
            return Valid(value) ? result.As(response) : Invalid();
        }
        catch (JsonException) { return Invalid(); }
        catch (OverflowException) { return Invalid(); }
    }
}

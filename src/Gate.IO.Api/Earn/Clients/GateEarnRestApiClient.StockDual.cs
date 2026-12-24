namespace Gate.IO.Api.Earn;

public partial class GateEarnRestApiClient
{
    private const string StockDual = "dual/stock/";

    private static void ValidateDualEnum<T>(T? value, string parameter) where T : struct, Enum
    {
        if (value.HasValue && !Enum.IsDefined(typeof(T), value.Value))
            throw new ArgumentOutOfRangeException(parameter);
    }

    private static ParameterCollection PlanFilters(long? planId, string coin, GateEarnDualOptionType? type,
        string quoteCurrency, GateEarnDualPlanSort? sort, int? page, int? pageSize)
    {
        if (planId <= 0) throw new ArgumentOutOfRangeException(nameof(planId));
        if (page <= 0) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize));
        ValidateDualEnum(sort, nameof(sort));
        if (quoteCurrency != null && string.IsNullOrWhiteSpace(quoteCurrency))
            throw new ArgumentException("Expected a settlement currency", nameof(quoteCurrency));
        var query = DualFilters(coin, type);
        query.AddOptional("plan_id", planId?.ToString(CultureInfo.InvariantCulture));
        query.AddOptional("quote_currency", quoteCurrency);
        query.AddOptionalEnum("sort", sort);
        AddPageSize(query, page, pageSize);
        return query;
    }

    private static ParameterCollection DualFilters(string coin, GateEarnDualOptionType? type)
    {
        if (coin != null && string.IsNullOrWhiteSpace(coin))
            throw new ArgumentException("Expected a currency", nameof(coin));
        ValidateDualEnum(type, nameof(type));
        var query = new ParameterCollection();
        query.AddOptional("coin", coin);
        query.AddOptionalEnum("type", type);
        return query;
    }

    /// <summary>Public stock dual plans. The server selects the default settlement currency.</summary>
    public Task<RestCallResult<List<GateEarnStockDualPlan>>> GetStockDualInvestmentPlansAsync(
        long? planId = null, string coin = null, GateEarnDualOptionType? type = null, string quoteCurrency = null,
        GateEarnDualPlanSort? sort = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
        => GetStockDualInvestmentPlansAsync(new GateEarnStockDualPlanQueryRequest
        {
            PlanId = planId, Coin = coin, Type = type, QuoteCurrency = quoteCurrency, Sort = sort, Page = page, PageSize = pageSize,
        }, ct);

    /// <summary>Public stock dual plans; no API credentials are transmitted.</summary>
    public Task<RestCallResult<List<GateEarnStockDualPlan>>> GetStockDualInvestmentPlansAsync(
        GateEarnStockDualPlanQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.PageSize > 100) throw new ArgumentOutOfRangeException(nameof(request.PageSize));
        var query = PlanFilters(request.PlanId, request.Coin, request.Type, request.QuoteCurrency, request.Sort, request.Page, request.PageSize);
        return SendDualAsync<List<GateEarnStockDualPlan>>(StockDual + "investment_plan", ct, false, query);
    }

    /// <summary>Public stock recommendations. Only normal and senior modes apply.</summary>
    public Task<RestCallResult<List<GateEarnStockDualRecommendation>>> GetStockDualInvestmentRecommendationsAsync(
        GateEarnDualRecommendationMode? mode = null, string coin = null, GateEarnDualOptionType? type = null,
        IEnumerable<long> historyProductIds = null, CancellationToken ct = default)
        => GetStockDualInvestmentRecommendationsAsync(new GateEarnDualRecommendationRequest
        {
            Mode = mode, Coin = coin, Type = type, HistoryProductIds = historyProductIds,
        }, ct);

    /// <summary>Exclude previously recommended plans using history_pids. No automatic history lookup.</summary>
    public Task<RestCallResult<List<GateEarnStockDualRecommendation>>> GetStockDualInvestmentRecommendationsAsync(
        GateEarnDualRecommendationRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Mode is not (null or GateEarnDualRecommendationMode.Normal or GateEarnDualRecommendationMode.Senior))
            throw new ArgumentOutOfRangeException(nameof(request.Mode));
        var query = DualFilters(request.Coin, request.Type);
        query.AddOptionalEnum("mode", request.Mode);
        if (request.HistoryProductIds != null)
        {
            var ids = request.HistoryProductIds.ToList();
            if (ids.Any(id => id <= 0)) throw new ArgumentOutOfRangeException(nameof(request.HistoryProductIds));
            if (ids.Count > 0) query.Add("history_pids", string.Join(",", ids.Select(id => id.ToString(CultureInfo.InvariantCulture))));
        }
        return SendDualAsync<List<GateEarnStockDualRecommendation>>(StockDual + "project-recommend", ct, false, query);
    }

    /// <summary>Signed stock order history, filtered in Unix seconds.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateEarnStockDualOrder>>> GetStockDualInvestmentOrdersAsync(
        DateTime? from = null, DateTime? to = null, GateEarnDualOptionType? type = null, GateEarnDualOrderQueryStatus? status = null,
        string coin = null, int? page = null, int? pageSize = null, int? limit = null, CancellationToken ct = default)
        => GetStockDualInvestmentOrdersAsync(new GateEarnStockDualOrderQueryRequest
        {
            From = from, To = to, Type = type, Status = status, Coin = coin, Page = page, PageSize = pageSize, Limit = limit,
        }, ct);

    /// <summary>Signed stock order history. Gate applies defaults for omitted filters.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateEarnStockDualOrder>>> GetStockDualInvestmentOrdersAsync(
        GateEarnStockDualOrderQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Page <= 0) throw new ArgumentOutOfRangeException(nameof(request.Page));
        if (request.PageSize is <= 0 or > 100) throw new ArgumentOutOfRangeException(nameof(request.PageSize));
        if (request.Limit <= 0) throw new ArgumentOutOfRangeException(nameof(request.Limit));
        ValidateDualEnum(request.Status, nameof(request.Status));
        var query = DualFilters(request.Coin, request.Type);
        query.AddOptionalEnum("status", request.Status);
        GateHistoryTime.AddRange(query, request.From, request.To, "from", "to", nameof(request.From));
        AddPageSize(query, request.Page, request.PageSize);
        query.AddOptional("limit", request.Limit);
        return SendDualAsync<List<GateEarnStockDualOrder>>(StockDual + "orders", ct, true, query);
    }

    /// <summary>Signed USDT and BTC equivalents for stock dual assets and interest.</summary>
    public Task<RestCallResult<GateEarnStockDualBalance>> GetStockDualInvestmentBalanceAsync(CancellationToken ct = default)
        => SendDualAsync<GateEarnStockDualBalance>(StockDual + "balance", ct, true);

    /// <summary>Preview only. Review the settlement, fee and matching order before requesting redemption.</summary>
    public async Task<RestCallResult<GateEarnStockDualRefundPreview>> GetStockDualInvestmentRefundPreviewAsync(
        long orderId, CancellationToken ct = default)
    {
        if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
        var query = new ParameterCollection { { "order_id", orderId.ToString(CultureInfo.InvariantCulture) } };
        var result = await SendDualAsync<GateEarnStockDualRefundPreview>(StockDual + "order-refund-preview", ct, true, query).ConfigureAwait(false);
        if (result.Success && (result.Data.OrderId != orderId || string.IsNullOrWhiteSpace(result.Data.RequestId)))
            return result.AsError<GateEarnStockDualRefundPreview>(new DeserializeError("Unverified stock dual redemption preview", null));
        return result;
    }

    /// <summary>Subscribe without selecting additional funding accounts. Use the request overload for put funding.</summary>
    public Task<RestCallResult<GateEarnStockDualOrder>> PlaceStockDualInvestmentOrderAsync(
        long planId, decimal amount, string text = null, CancellationToken ct = default)
        => PlaceStockDualInvestmentOrderAsync(new GateEarnStockDualOrderRequest { PlanId = planId, Amount = amount, Text = text }, ct);

    /// <summary>Subscribe to a stock plan. Funding selections are for put products only. Never retries or looks up the plan.</summary>
    public async Task<RestCallResult<GateEarnStockDualOrder>> PlaceStockDualInvestmentOrderAsync(
        GateEarnStockDualOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.PlanId <= 0) throw new ArgumentOutOfRangeException(nameof(request.PlanId));
        if (request.Amount <= 0) throw new ArgumentOutOfRangeException(nameof(request.Amount));
        if (request.Text != null && !Regex.IsMatch(request.Text, @"\At-[A-Za-z0-9_.-]{1,28}\z"))
            throw new ArgumentException("Expected t- plus 1 to 28 ASCII identifier characters", nameof(request.Text));

        var planId = request.PlanId;
        var body = new ParameterCollection();
        body.SetBody(request);
        var result = await SendDualAsync<GateEarnStockDualOrder>(StockDual + "orders", ct, true, body: body).ConfigureAwait(false);
        if (!result.Success) return result;
        var order = result.Data;
        if (order.Id is not > 0 || order.PlanId != planId)
            return result.AsError<GateEarnStockDualOrder>(new DeserializeError("Unverified stock dual order identity", null));
        if (order.Status is "CANCELED" or "FAILED")
            return new RestCallResult<GateEarnStockDualOrder>(result.Request, result.Response, order, result.Raw,
                new ServerError("Stock dual order " + order.Status));
        if (order.Status is not ("INIT" or "SETTLEMENT_PROCESSING" or "SETTLEMENT_SUCCESS"))
            return new RestCallResult<GateEarnStockDualOrder>(result.Request, result.Response, order, result.Raw,
                new DeserializeError("Unverified stock dual order state", null));
        return result;
    }

    /// <summary>Redeem a stock order using the exact req_id from the matching preview. No automatic retry.</summary>
    public Task<RestCallResult<object>> RefundStockDualInvestmentOrderAsync(long orderId, string requestId, CancellationToken ct = default)
        => RefundStockDualInvestmentOrderAsync(new GateEarnStockDualRefundRequest { OrderId = orderId, RequestId = requestId }, ct);

    /// <summary>Redeem a stock order. Gate documents HTTP 200 with no response schema.</summary>
    public Task<RestCallResult<object>> RefundStockDualInvestmentOrderAsync(GateEarnStockDualRefundRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.OrderId <= 0) throw new ArgumentOutOfRangeException(nameof(request.OrderId));
        if (string.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Preview req_id is required", nameof(request.RequestId));
        return SendStockActionAsync("order-refund", request, ct);
    }

    /// <summary>Enable or disable reinvestment on one order only. Duration is in seconds.</summary>
    public Task<RestCallResult<object>> UpdateStockDualInvestmentReinvestAsync(
        long orderId, bool enabled, long? effectiveTimeDuration = null, CancellationToken ct = default)
        => UpdateStockDualInvestmentReinvestAsync(new GateEarnStockDualReinvestUpdateRequest
        {
            OrderId = orderId, Enabled = enabled, EffectiveTimeDuration = effectiveTimeDuration,
        }, ct);

    /// <summary>Always specify an order and an explicit decision. Omit duration to use Gate's default.</summary>
    public Task<RestCallResult<object>> UpdateStockDualInvestmentReinvestAsync(
        GateEarnStockDualReinvestUpdateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.OrderId <= 0) throw new ArgumentOutOfRangeException(nameof(request.OrderId));
        if (!request.Enabled.HasValue) throw new ArgumentException("Choose on or off explicitly", nameof(request.Enabled));
        if (request.EffectiveTimeDuration <= 0) throw new ArgumentOutOfRangeException(nameof(request.EffectiveTimeDuration));
        return SendStockActionAsync("modify-order-reinvest", request, ct);
    }

    private async Task<RestCallResult<object>> SendStockActionAsync(string endpoint, object request, CancellationToken ct)
    {
        var body = new ParameterCollection();
        body.SetBody(request);
        var result = await _.SendRequestInternal<object>(_.GetUrl(api, v4, earn, StockDual + endpoint),
            HttpMethod.Post, ct, true, bodyParameters: body,
            deserializer: JsonSerializer.Create(new JsonSerializerSettings { CheckAdditionalContent = true })).ConfigureAwait(false);
        if (result.Request != null) result.Request.Body = "[stock dual instruction omitted]";
        // ApiSharp's raw-response path tries to parse the documented empty HTTP 200 as JSON.
        if (_.ClientOptions.RawResponse && result.Response?.StatusCode == System.Net.HttpStatusCode.OK
            && result.Error is DeserializeError && result.Raw == "")
            return new RestCallResult<object>(result.Request, result.Response, null, result.Raw, null);
        if (result.Error is DeserializeError)
            return result.AsError<object>(new DeserializeError("Invalid stock dual acknowledgement", null));
        if (result.Success && result.Data is not (null or JObject { HasValues: false }))
            return result.AsError<object>(new DeserializeError("Unexpected stock dual acknowledgement; verify the order", null));
        return result;
    }

    private async Task<RestCallResult<T>> SendDualAsync<T>(string endpoint, CancellationToken ct, bool signed,
        ParameterCollection query = null, ParameterCollection body = null) where T : class
    {
        // Plan strike prices are JSON numbers. Keep the raw and streamed readers on decimal.
        var serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            FloatParseHandling = FloatParseHandling.Decimal, DateParseHandling = DateParseHandling.None,
            CheckAdditionalContent = true,
            Converters = { new GateSensitiveEnvelopeConverter() },
        });
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, earn, endpoint),
            body == null ? HttpMethod.Get : HttpMethod.Post, ct, signed, query, body, deserializer: serializer).ConfigureAwait(false);
        if (body != null && result.Request != null) result.Request.Body = "[stock dual instruction omitted]";
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid dual investment response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        try
        {
            var token = result.Data;
            if (!string.IsNullOrEmpty(result.Raw))
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
                token = serializer.Deserialize<JToken>(reader);
            }
            if (token is not (JArray or JObject) || token is JObject obj && (!obj.HasValues || obj["label"] != null))
                return Invalid();
            // A case alias must not replace a failed status, order ID or refund preview token.
            if (token is JObject fields && (body != null || typeof(T) == typeof(GateEarnStockDualRefundPreview))
                && fields.Properties().Any(p => p.Name.Any(char.IsUpper) || p.Name.StartsWith("$", StringComparison.Ordinal)))
                return Invalid();
            if (token is JArray rows && endpoint.EndsWith("/investment_plan", StringComparison.Ordinal)
                && rows.Any(row => row is not JObject || row["exercise_price"]?.Type is not (null or JTokenType.Integer or JTokenType.Float)))
                return Invalid();
            // Enforce exact string amounts only on the wire, not on saved crypto plan snapshots.
            if (typeof(T) == typeof(List<GateEarnDualPlan>))
                serializer.Converters.Add(new GateFuturesOrderDecimalStringConverter());
            var data = token.ToObject<T>(serializer);
            if (data is List<GateEarnDualPlan> plans && plans.Any(x => x == null || x.Id <= 0 || x.Type == 0)
                || data is List<GateEarnStockDualPlan> stocks && stocks.Any(x => x?.Id is not > 0)
                || data is List<GateEarnStockDualRecommendation> picks && picks.Any(x => x?.Id is not > 0)
                || data is List<GateEarnStockDualOrder> orders && orders.Any(x => x?.Id is not > 0 || x.PlanId is not > 0)
                || data is GateEarnStockDualBalance balance && balance.UserAssetUsdt == null && balance.UserAssetBtc == null
                    && balance.UserTotalInterestUsdt == null && balance.UserTotalInterestBtc == null)
                return Invalid();
            return result.As(data);
        }
        catch (JsonException) { return Invalid(); }
        catch (OverflowException) { return Invalid(); }
    }
}

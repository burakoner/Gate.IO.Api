namespace Gate.IO.Api.Bot;

/// <summary>
/// Gate.IO Bot REST API Client
/// </summary>
public class GateBotRestApiClient
{
    // Api
    private const string api = "api";
    private const string v4 = "4";
    private const string bot = "bot";

    // Root Client
    internal GateRestApiClient _ { get; }

    // Constructor
    internal GateBotRestApiClient(GateRestApiClient root) => _ = root;

    private static Dictionary<string, string> CreateHeaders(GateBotRequestHeaders request)
    {
        var headers = new Dictionary<string, string>();
        AddOptional(headers, "X-Gate-Service-Id", request.ServiceId);
        AddOptional(headers, "X-Gate-AppLang", request.AppLanguage);
        AddOptional(headers, "X-Request-Id", request.RequestId);
        AddOptional(headers, "X-Trace-Id", request.TraceId);

        return headers.Count == 0 ? null : headers;
    }

    private static void AddOptional(Dictionary<string, string> parameters, string key, string value)
    {
        if (value == null) return;
        RequireValue(value, key);
        parameters.Add(key, value);
    }

    private static void RequireValue(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsControl) || value != value.Trim())
            throw new ArgumentException("Expected a nonblank Bot value without padding", name);
    }

    private static void ValidateEnum<T>(T value, string name) where T : struct, Enum
    {
        if (!Enum.IsDefined(typeof(T), value)) throw new ArgumentOutOfRangeException(name);
    }

    private static void ValidateGrid(decimal money, decimal low, decimal high, int count, GateBotGridPriceType priceType)
    {
        if (money <= 0 || low <= 0 || high <= low || count < 1)
            throw new ArgumentException("Supply a positive investment, increasing positive prices and at least one grid");
        ValidateEnum(priceType, nameof(priceType));
    }

    private static void ValidateMartingale(decimal budget, decimal deviation, int orders, decimal takeProfit)
    {
        if (budget <= 0 || deviation <= 0 || orders < 1 || takeProfit <= 0)
            throw new ArgumentException("Supply a positive budget, deviation, additional entry count and take-profit ratio");
    }

    private static bool ExcessScale(decimal value, int scale) => ((decimal.GetBits(value)[3] >> 16) & 255) > scale;

    private static ParameterCollection CreateStrategyBody(GateBotStrategyType strategyType, string market, object createParameters)
    {
        RequireValue(market, nameof(market));
        var parameters = new ParameterCollection
        {
            { "market", market },
            { "create_params", createParameters },
        };
        parameters.AddEnum("strategy_type", strategyType);

        return parameters;
    }

    private static GateBotSpotGridCreateParameters Validated(GateBotSpotGridCreateParameters request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateGrid(request.Money, request.LowPrice, request.HighPrice, request.GridNumber, request.PriceType);
        return request;
    }

    private static GateBotMarginGridCreateParameters Validated(GateBotMarginGridCreateParameters request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateGrid(request.Money, request.LowPrice, request.HighPrice, request.GridNumber, request.PriceType);
        if (request.Leverage <= 0) throw new ArgumentOutOfRangeException(nameof(request.Leverage));
        if (request.Direction.HasValue) ValidateEnum(request.Direction.Value, nameof(request.Direction));
        return request;
    }

    private static GateBotInfiniteGridCreateParameters Validated(GateBotInfiniteGridCreateParameters request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        if (request.Money <= 0 || request.PriceFloor <= 0 || request.ProfitPerGrid <= 0 || request.GridNumber < 1)
            throw new ArgumentException("Invalid infinite grid parameters", nameof(request));
        if (request.PriceType.HasValue) ValidateEnum(request.PriceType.Value, nameof(request.PriceType));
        return request;
    }

    private static GateBotSpotMartingaleCreateParameters Validated(GateBotSpotMartingaleCreateParameters request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateMartingale(request.InvestAmount, request.PriceDeviation, request.MaxOrders, request.TakeProfitRatio);
        return request;
    }

    private static GateBotContractMartingaleCreateParameters Validated(GateBotContractMartingaleCreateParameters request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        ValidateMartingale(request.InvestAmount, request.PriceDeviation, request.MaxOrders, request.TakeProfitRatio);
        if (request.Leverage <= 0) throw new ArgumentOutOfRangeException(nameof(request.Leverage));
        if (request.StopLossPrice.HasValue != request.StopLossPriceType.HasValue || request.StopLossPrice <= 0)
            throw new ArgumentException("A fixed stop requires both a positive price and an explicit basis", nameof(request));
        if (request.StopLossPriceType.HasValue) ValidateEnum(request.StopLossPriceType.Value, nameof(request.StopLossPriceType));
        ValidateEnum(request.Direction, nameof(request.Direction));
        return request;
    }

    private static void ValidatePortfolio(decimal amount, string currency, string period, decimal? threshold, bool smart)
    {
        if (amount <= 0 || currency != "USDT") throw new ArgumentException("A positive USDT investment is required");
        if ((period != null) == threshold.HasValue)
            throw new ArgumentException("Supply exactly one of period or threshold");
        if (threshold.HasValue)
        {
            if (smart ? threshold <= 0 || threshold >= 1 || ExcessScale(threshold.Value, 4) : threshold < 0.01m || threshold > 0.50m)
                throw new ArgumentOutOfRangeException(nameof(threshold));
        }
        else if (smart)
        {
            var interval = Regex.Match(period, @"\A([1-9][0-9]{0,4})([mhd])\z");
            if (!interval.Success || int.Parse(interval.Groups[1].Value, CultureInfo.InvariantCulture)
                * (interval.Groups[2].Value switch { "d" => 1440, "h" => 60, _ => 1 }) > 28 * 1440)
                throw new ArgumentException("Expected an interval from 1m to 28d", nameof(period));
        }
        else if (period is not ("30m" or "1h" or "4h" or "8h" or "12h" or "1d" or "3d" or "7d" or "14d" or "28d"))
            throw new ArgumentException("Unsupported futures-combo period", nameof(period));
    }

    private static void ValidateWeights(IEnumerable<decimal> rates)
    {
        decimal total = 0;
        foreach (var rate in rates)
        {
            if (rate is < 0.01m or > 1m || rate % 0.01m != 0)
                throw new ArgumentException("Portfolio weights must be in 0.01 increments");
            total += rate;
        }
        if (total != 1m) throw new ArgumentException("Portfolio weights must add up to one");
    }

    private Task<RestCallResult<GateBotCreateResult>> CreatePortfolioAsync(string endpoint, GateBotStrategyType type,
        object parameters, GateBotRequestHeaders headers, CancellationToken ct)
    {
        var body = new ParameterCollection { { "create_params", parameters } };
        body.AddEnum("strategy_type", type);
        return SendBotDataRequestAsync<GateBotCreateResult>(endpoint, HttpMethod.Post, ct, headers, bodyParameters: body);
    }

    /// <summary>Create a USDT smart position with explicit spot assets and target weights.</summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateSmartPositionAsync(GateBotSmartPositionCreateRequest request, CancellationToken ct = default)
    {
        if (request?.CreateParameters == null) throw new ArgumentNullException(nameof(request.CreateParameters));
        var p = request.CreateParameters with { };
        ValidatePortfolio(p.BeginMoneyAmount, p.BeginMoneyCurrency, p.Period, p.Threshold, true);
        if (p.CloseFlag is not (null or 0 or 1)) throw new ArgumentOutOfRangeException(nameof(p.CloseFlag));
        if (p.AssetInfo?.Count is not (>= 2 and <= 10)) throw new ArgumentException("Supply two to ten assets", nameof(p.AssetInfo));

        var assets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        p.AssetInfo = p.AssetInfo.Select(item =>
        {
            if (item == null) throw new ArgumentException("Missing asset", nameof(p.AssetInfo));
            var member = item with { };
            RequireValue(member.Asset, nameof(member.Asset));
            if (!assets.Add(member.Asset)) throw new ArgumentException("Duplicate asset", nameof(p.AssetInfo));
            return member;
        }).ToList();
        ValidateWeights(p.AssetInfo.Select(x => x.Rate));
        foreach (var member in p.AssetInfo)
            member.Rate = decimal.Round(member.Rate, 2) + 0.00m; // Exact hundredths validated above; preserve two digits.
        return CreatePortfolioAsync("smart-position/create", GateBotStrategyType.SmartPosition, p, request, ct);
    }

    /// <summary>Create a USDT futures portfolio. Stopping it closes and settles the entire portfolio.</summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateFuturesComboAsync(GateBotFuturesComboCreateRequest request, CancellationToken ct = default)
    {
        if (request?.CreateParameters == null) throw new ArgumentNullException(nameof(request.CreateParameters));
        var p = request.CreateParameters with { };
        ValidatePortfolio(p.BeginMoneyAmount, p.BeginMoneyCurrency, p.Period, p.Threshold, false);
        if (p.Leverage is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(p.Leverage));
        if (p.AssetInfo?.Count is not (>= 2 and <= 10)) throw new ArgumentException("Supply two to ten members", nameof(p.AssetInfo));
        p.AssetInfo = p.AssetInfo.Select(item =>
        {
            if (item == null) throw new ArgumentException("Missing member", nameof(p.AssetInfo));
            var member = item with { };
            RequireValue(member.Market, nameof(member.Market));
            ValidateEnum(member.Side, nameof(member.Side));
            return member;
        }).ToList();
        ValidateWeights(p.AssetInfo.Select(x => x.Rate));
        return CreatePortfolioAsync("futures-combo/create", GateBotStrategyType.FuturesCombo, p, request, ct);
    }

    private static void ValidateRecommendationId(string id, bool exclusion)
    {
        RequireValue(id, nameof(id));
        var parts = id.Split('|');
        if (parts.Length < (exclusion ? 3 : 2) || parts.Any(string.IsNullOrWhiteSpace)
            || parts[0] is "contract_martingale" or "futures_combo")
            throw new ArgumentException("Supply a valid returned recommendation ID", nameof(id));
    }

    private async Task<RestCallResult<T>> SendBotDataRequestAsync<T>(
        string endpoint,
        HttpMethod method,
        CancellationToken ct,
        GateBotRequestHeaders request,
        ParameterCollection queryParameters = null,
        ParameterCollection bodyParameters = null) where T : GateBotResponse
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var serializer = GateSensitiveEnvelopeConverter.CreateSerializer();
        serializer.FloatParseHandling = FloatParseHandling.Decimal;
        serializer.Converters.Add(new GateBotStringConverter());
        var result = await _.SendRequestInternal<JToken>(_.GetUrl(api, v4, bot, endpoint), method,
            ct, true, queryParameters, bodyParameters, CreateHeaders(request), deserializer: serializer).ConfigureAwait(false);
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid or incomplete Bot response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        GateBotBusinessError error = null;
        try
        {
            var root = GateSensitiveEnvelopeConverter.ReadObject(result, serializer);
            if (root == null || GateSensitiveEnvelopeConverter.HasUnexpectedNames(root)
                || root["code"]?.Type != JTokenType.Integer || !int.TryParse(root["code"].ToString(), out var code))
                return Invalid();

            string Text(string key) => root[key]?.Type == JTokenType.String ? (string)root[key] : null;
            var message = Text("message");
            var label = Text("label");
            var trace = Text("trace_id");
            // Decode the business outcome before touching data. Failed writes can return real partial facts.
            if (code != 200)
                error = new GateBotBusinessError(code, message ?? "Bot request failed", label, trace);
            else if (message == null)
                return Invalid();

            if (error != null && method != HttpMethod.Post) return result.AsError<T>(error);
            if (root["data"] is not JObject payload
                || payload.DescendantsAndSelf().OfType<JObject>().Any(obj =>
                    GateSensitiveEnvelopeConverter.HasUnexpectedNames(obj)
                    && !obj.Ancestors().OfType<JProperty>().Any(p => p.Name is "configuration" or "strategy_params_preview")))
                return error != null ? result.AsError<T>(error) : Invalid();
            var data = payload.ToObject<T>(serializer);
            if (data == null) return error != null ? result.AsError<T>(error) : Invalid();

            if (data is GateBotPortfolioDetail detail) detail.ReadConfiguration(serializer);

            data.Code = code;
            data.Message = message;
            data.Label = label;
            data.TraceId = trace;
            if (error == null && (data is GateBotStopResult { OperationStatus: "rejected" }
                || data is GateBotCreateResult { OperationStatus: "rejected" }))
                error = new GateBotBusinessError(code, message, label, trace);

            if (error == null && !ValidData(data, queryParameters, bodyParameters))
            {
                // Missing identity cannot confirm the write. Keep explicit recovery facts; never copy an ID from the request.
                if (data is GateBotCreateResult { StrategyId: null } or GateBotStopResult { StrategyId: null })
                    return new RestCallResult<T>(result.Request, result.Response, data, result.Raw,
                        new DeserializeError("Bot write has no verified strategy ID", null));
                return Invalid();
            }

            return new RestCallResult<T>(result.Request, result.Response, data, result.Raw, error);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException)
        {
            return error != null ? result.AsError<T>(error) : Invalid();
        }
    }

    private static bool ValidData(GateBotResponse data, ParameterCollection query, ParameterCollection body)
    {
        static bool Members(List<string> members) => members == null || members.All(x => !string.IsNullOrWhiteSpace(x));
        static bool HasId(string id) => !string.IsNullOrWhiteSpace(id);
        static bool Matches(GateBotStrategyType? type, ParameterCollection sent)
            => !type.HasValue || MapConverter.GetString(type.Value) == (string)sent["strategy_type"];

        return data switch
        {
            GateBotRecommendationResult r => r.Recommendations.All(x => HasId(x?.RecommendationId))
                && r.UnsupportedFilters.All(x => x != null),
            GateBotRunningStrategiesPage p => p.Items.All(x => HasId(x?.StrategyId) && Members(x.Assets) && Members(x.Markets)),
            GateBotPortfolioDetail d => d.StrategyId == (string)query["strategy_id"] && Matches(d.StrategyType, query)
                && Members(d.Assets) && Members(d.Markets) && d.Positions?.Any(x => x == null) != true,
            GateBotCreateResult c => HasId(c.StrategyId) && Matches(c.StrategyType, body)
                && (c.Market == null || !body.ContainsKey("market") || c.Market == (string)body["market"]),
            GateBotStopResult s => s.StrategyId == (string)body["strategy_id"] && Matches(s.StrategyType, body),
            _ => false,
        };
    }

    /// <summary>
    /// Get AIHub strategy recommendations
    /// </summary>
    public Task<RestCallResult<GateBotRecommendationResult>> GetStrategyRecommendationsAsync(
        string market = null,
        GateBotStrategyType? strategyType = null,
        GateBotRecommendationDirection? direction = null,
        decimal? investAmount = null,
        GateBotDiscoverScene? scene = null,
        string refreshRecommendationId = null,
        int? limit = null,
        decimal? maxDrawdownLessThanOrEqual = null,
        decimal? backtestAprGreaterThanOrEqual = null,
        CancellationToken ct = default)
        => GetStrategyRecommendationsAsync(new GateBotRecommendationRequest
        {
            Market = market,
            StrategyType = strategyType,
            Direction = direction,
            InvestAmount = investAmount,
            Scene = scene,
            RefreshRecommendationId = refreshRecommendationId,
            Limit = limit,
            MaxDrawdownLessThanOrEqual = maxDrawdownLessThanOrEqual,
            BacktestAprGreaterThanOrEqual = backtestAprGreaterThanOrEqual,
        }, ct);

    /// <summary>
    /// Get AIHub strategy recommendations
    /// </summary>
    public Task<RestCallResult<GateBotRecommendationResult>> GetStrategyRecommendationsAsync(GateBotRecommendationRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.StrategyType.HasValue)
        {
            ValidateEnum(request.StrategyType.Value, nameof(request.StrategyType));
            if (request.StrategyType is GateBotStrategyType.ContractMartingale or GateBotStrategyType.FuturesCombo)
                throw new ArgumentException("This strategy is manual only", nameof(request.StrategyType));
        }
        if (request.Direction.HasValue) ValidateEnum(request.Direction.Value, nameof(request.Direction));
        if (request.Scene.HasValue) ValidateEnum(request.Scene.Value, nameof(request.Scene));
        if (request.Limit is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(request.Limit));
        if (request.Market != null) RequireValue(request.Market, nameof(request.Market));
        if (request.RefreshRecommendationId != null)
            ValidateRecommendationId(request.RefreshRecommendationId, false);
        if (request.ExcludeRecommendationId != null)
        {
            if (request.Scene != GateBotDiscoverScene.Refresh && !(request.Scene == null && request.RefreshRecommendationId != null))
                throw new ArgumentException("Exclusion requires a refresh", nameof(request.ExcludeRecommendationId));
            ValidateRecommendationId(request.ExcludeRecommendationId, true);
        }
        var parameters = new ParameterCollection();
        parameters.AddOptional("market", request.Market);
        parameters.AddOptionalEnum("strategy_type", request.StrategyType);
        parameters.AddOptionalEnum("direction", request.Direction);
        parameters.AddOptionalString("invest_amount", request.InvestAmount);
        parameters.AddOptionalEnum("scene", request.Scene);
        parameters.AddOptional("refresh_recommendation_id", request.RefreshRecommendationId);
        parameters.AddOptional("exclude_recommendation_id", request.ExcludeRecommendationId);
        parameters.AddOptional("limit", request.Limit);
        parameters.AddOptionalString("max_drawdown_lte", request.MaxDrawdownLessThanOrEqual);
        parameters.AddOptionalString("backtest_apr_gte", request.BacktestAprGreaterThanOrEqual);

        return SendBotDataRequestAsync<GateBotRecommendationResult>("strategy/recommend", HttpMethod.Get, ct, request, parameters);
    }

    /// <summary>
    /// Create a spot grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateSpotGridAsync(string market, GateBotSpotGridCreateParameters createParameters, CancellationToken ct = default)
        => CreateSpotGridAsync(new GateBotSpotGridCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create a spot grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateSpotGridAsync(GateBotSpotGridCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.SpotGrid, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("spot-grid/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Create a margin grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateMarginGridAsync(string market, GateBotMarginGridCreateParameters createParameters, CancellationToken ct = default)
        => CreateMarginGridAsync(new GateBotMarginGridCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create a margin grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateMarginGridAsync(GateBotMarginGridCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.MarginGrid, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("margin-grid/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Create an infinite grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateInfiniteGridAsync(string market, GateBotInfiniteGridCreateParameters createParameters, CancellationToken ct = default)
        => CreateInfiniteGridAsync(new GateBotInfiniteGridCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create an infinite grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateInfiniteGridAsync(GateBotInfiniteGridCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.InfiniteGrid, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("infinite-grid/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Create a futures grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateFuturesGridAsync(string market, GateBotFuturesGridCreateParameters createParameters, CancellationToken ct = default)
        => CreateFuturesGridAsync(new GateBotFuturesGridCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create a futures grid strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateFuturesGridAsync(GateBotFuturesGridCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.FuturesGrid, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("futures-grid/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Create a spot martingale strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateSpotMartingaleAsync(string market, GateBotSpotMartingaleCreateParameters createParameters, CancellationToken ct = default)
        => CreateSpotMartingaleAsync(new GateBotSpotMartingaleCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create a spot martingale strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateSpotMartingaleAsync(GateBotSpotMartingaleCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.SpotMartingale, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("spot-martingale/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Create a contract martingale strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateContractMartingaleAsync(string market, GateBotContractMartingaleCreateParameters createParameters, CancellationToken ct = default)
        => CreateContractMartingaleAsync(new GateBotContractMartingaleCreateRequest { Market = market, CreateParameters = createParameters }, ct);

    /// <summary>
    /// Create a contract martingale strategy
    /// </summary>
    public Task<RestCallResult<GateBotCreateResult>> CreateContractMartingaleAsync(GateBotContractMartingaleCreateRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var body = CreateStrategyBody(GateBotStrategyType.ContractMartingale, request.Market, Validated(request.CreateParameters));
        return SendBotDataRequestAsync<GateBotCreateResult>("contract-martingale/create", HttpMethod.Post, ct, request, bodyParameters: body);
    }

    /// <summary>
    /// Query running bot strategies
    /// </summary>
    public Task<RestCallResult<GateBotRunningStrategiesPage>> GetRunningPortfoliosAsync(GateBotStrategyType? strategyType = null, string market = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
        => GetRunningPortfoliosAsync(new GateBotRunningPortfolioQueryRequest { StrategyType = strategyType, Market = market, Page = page, PageSize = pageSize }, ct);

    /// <summary>
    /// Query running bot strategies
    /// </summary>
    public Task<RestCallResult<GateBotRunningStrategiesPage>> GetRunningPortfoliosAsync(GateBotRunningPortfolioQueryRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.StrategyType.HasValue) ValidateEnum(request.StrategyType.Value, nameof(request.StrategyType));
        if (request.Market != null) RequireValue(request.Market, nameof(request.Market));
        if (request.Page < 1) throw new ArgumentOutOfRangeException(nameof(request.Page));
        if (request.PageSize is < 1 or > 50) throw new ArgumentOutOfRangeException(nameof(request.PageSize));
        var parameters = new ParameterCollection();
        parameters.AddOptionalEnum("strategy_type", request.StrategyType);
        parameters.AddOptional("market", request.Market);
        parameters.AddOptional("page", request.Page);
        parameters.AddOptional("page_size", request.PageSize);

        return SendBotDataRequestAsync<GateBotRunningStrategiesPage>("portfolio/running", HttpMethod.Get, ct, request, parameters);
    }

    /// <summary>
    /// Query bot strategy details
    /// </summary>
    public Task<RestCallResult<GateBotPortfolioDetail>> GetPortfolioDetailAsync(string strategyId, GateBotStrategyType strategyType, CancellationToken ct = default)
        => GetPortfolioDetailAsync(new GateBotPortfolioDetailRequest { StrategyId = strategyId, StrategyType = strategyType }, ct);

    /// <summary>
    /// Query bot strategy details
    /// </summary>
    public Task<RestCallResult<GateBotPortfolioDetail>> GetPortfolioDetailAsync(GateBotPortfolioDetailRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        RequireValue(request.StrategyId, nameof(request.StrategyId));
        ValidateEnum(request.StrategyType, nameof(request.StrategyType));
        var parameters = new ParameterCollection
        {
            { "strategy_id", request.StrategyId },
        };
        parameters.AddEnum("strategy_type", request.StrategyType);

        return SendBotDataRequestAsync<GateBotPortfolioDetail>("portfolio/detail", HttpMethod.Get, ct, request, parameters);
    }

    /// <summary>
    /// Stop a running bot strategy
    /// </summary>
    public Task<RestCallResult<GateBotStopResult>> StopPortfolioAsync(string strategyId, GateBotStrategyType strategyType, CancellationToken ct = default)
        => StopPortfolioAsync(new GateBotPortfolioStopRequest { StrategyId = strategyId, StrategyType = strategyType }, ct);

    /// <summary>
    /// Stop a running bot strategy
    /// </summary>
    public Task<RestCallResult<GateBotStopResult>> StopPortfolioAsync(GateBotPortfolioStopRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        request = request with { };
        RequireValue(request.StrategyId, nameof(request.StrategyId));
        ValidateEnum(request.StrategyType, nameof(request.StrategyType));
        var parameters = new ParameterCollection
        {
            { "strategy_id", request.StrategyId },
        };
        parameters.AddEnum("strategy_type", request.StrategyType);

        if (request.StrategyType == GateBotStrategyType.SmartPosition)
        {
            if (!request.StopMode.HasValue) throw new ArgumentException("Specify a smart-position exit mode", nameof(request.StopMode));
            ValidateEnum(request.StopMode.Value, nameof(request.StopMode));
            parameters.AddEnum("stop_mode", request.StopMode.Value);
            if (request.StopMode == GateBotStopMode.Limit)
            {
                if (request.StopOptions == null) throw new ArgumentException("Limit exits require price and expiration", nameof(request.StopOptions));
                var options = request.StopOptions with { };
                RequireValue(options.Price, nameof(options.Price));
                if (options.Expiration < 1) throw new ArgumentOutOfRangeException(nameof(options.Expiration));
                if (options.Slip.HasValue && (options.Slip is < 0.001m or > 0.05m || ExcessScale(options.Slip.Value, 6)))
                    throw new ArgumentOutOfRangeException(nameof(options.Slip));
                parameters.Add("stop_options", options);
            }
            else if (request.StopOptions != null) throw new ArgumentException("Options only apply to limit exits", nameof(request.StopOptions));
        }
        else if (request.StopMode.HasValue || request.StopOptions != null)
            throw new ArgumentException("Only smart-position exits support custom instructions", nameof(request));

        return SendBotDataRequestAsync<GateBotStopResult>("portfolio/stop", HttpMethod.Post, ct, request, bodyParameters: parameters);
    }
}

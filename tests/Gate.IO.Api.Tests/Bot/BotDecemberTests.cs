using Gate.IO.Api.Bot;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.Bot;

[Trait("Category", "Contract")]
public class BotDecemberTests
{
    private static RecordingHttpMessageHandler Handler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static string Success(string data) => """{"code":200,"message":"ok","trace_id":"t1","data":""" + data + "}";

    private static void Signed(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var hash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(request.Content))).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{Uri.UnescapeDataString(request.RequestUri.Query.TrimStart('?'))}\n{hash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Business_failures_keep_actual_partial_write_facts_and_never_retry(bool raw)
    {
        const string json = """
        {"code":409,"message":"verify","trace_id":"trace","label":"CHECK_RESULT",
         "data":{"strategy_id":"9007199254740993","operation_status":"pending","recovery_required":true}}
        """;
        var handler = Handler(json);
        using var client = Client(handler, raw);
        var stop = await client.Bot.StopPortfolioAsync("9007199254740993", GateBotStrategyType.FuturesCombo);
        Assert.False(stop.Success);
        var error = Assert.IsType<GateBotBusinessError>(stop.Error);
        Assert.Equal(409, error.Code);
        Assert.Equal("CHECK_RESULT", error.Data);
        Assert.Equal("trace", error.TraceId);
        Assert.Equal(HttpStatusCode.OK, stop.Response!.StatusCode);
        if (raw) Assert.Equal(json, stop.Raw);
        else Assert.True(string.IsNullOrEmpty(stop.Raw));
        Assert.Equal("9007199254740993", stop.Data.StrategyId);
        Assert.True(stop.Data.RecoveryRequired);
        Assert.Equal("pending", stop.Data.OperationStatus);
        Assert.Null(stop.Data.Status);
        Assert.Null(stop.Data.StrategyType);
        Assert.Equal(409, stop.Data.Code);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData(""","data":null""")]
    [InlineData(""","data":{"strategy_type":"new_strategy","recovery_required":"bad"}""")]
    public async Task Business_code_precedes_missing_or_malformed_data(string suffix)
    {
        var handler = Handler("""{"code":40012,"message":"denied","label":"BOT_REJECTED" """ + suffix + "}");
        using var client = Client(handler);
        var stop = await client.Bot.StopPortfolioAsync("id", GateBotStrategyType.SpotGrid);
        Assert.False(stop.Success);
        Assert.Equal(40012, stop.Error!.Code);
        Assert.Equal("BOT_REJECTED", stop.Error.Data);
        var running = await client.Bot.GetRunningPortfoliosAsync();
        Assert.False(running.Success);
        Assert.Equal(40012, running.Error!.Code);
        Assert.Null(running.Data);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"code":200,"message":"ok"}""")]
    [InlineData("""{"code":"200","message":"ok","data":{"strategy_id":"id"}}""")]
    [InlineData("""{"code":200.1,"message":"ok","data":{"strategy_id":"id"}}""")]
    [InlineData("""{"code":200,"data":{"strategy_id":"id"}}""")]
    [InlineData("""{"code":200,"message":"ok","data":{}}""")]
    [InlineData("""{"code":200,"message":"ok","data":{"strategy_id":"other"}}""")]
    [InlineData("""{"code":200,"message":"ok","data":{"strategy_id":"id","strategy_type":"margin_grid"}}""")]
    [InlineData("""{"code":200,"message":"ok","data":{"strategy_id":"id","operation_status":"rejected"}}""")]
    public async Task Invalid_or_rejected_acknowledgements_never_report_success(string json)
    {
        var handler = Handler(json);
        using var client = Client(handler);
        var result = await client.Bot.StopPortfolioAsync("id", GateBotStrategyType.SpotGrid);
        Assert.False(result.Success);
        Assert.Single(handler.Requests);
    }

    private static GateBotSmartPositionCreateParameters Smart() => new()
    {
        BeginMoneyAmount = 150.000000000000000001m, BeginMoneyCurrency = "USDT",
        AssetInfo = [new() { Asset = "BTC", Rate = 0.6m }, new() { Asset = "ETH", Rate = 0.4m }],
        Period = "1m", CloseFlag = 0, IsUseBase = false, StopProfit = 0.20m, StopLoss = 0.05m,
    };

    private static GateBotFuturesComboCreateParameters Combo() => new()
    {
        BeginMoneyAmount = 110m, BeginMoneyCurrency = "USDT", Leverage = 100, Threshold = 0.50m,
        AssetInfo = [
            new() { Market = "BTC_USDT", Side = GateBotFuturesComboSide.Buy, Rate = 0.01m },
            new() { Market = "ETH_USDT", Side = GateBotFuturesComboSide.Sell, Rate = 0.99m },
        ],
    };

    [Fact]
    public async Task Smart_position_sends_an_exact_two_decimal_allocation_no_top_level_market_and_all_headers()
    {
        var handler = Handler(Success("""{"strategy_id":"s","strategy_type":"smart_position","status":"starting","recovery_required":false}"""));
        using var client = Client(handler);
        var request = new GateBotSmartPositionCreateRequest
        {
            CreateParameters = Smart(), RequestId = "req", AppLanguage = "tr-TR", TraceId = "client", ServiceId = "svc",
        };
        var saved = JsonConvert.DeserializeObject<GateBotSmartPositionCreateRequest>(JsonConvert.SerializeObject(request));
        var result = await client.Bot.CreateSmartPositionAsync(saved!);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.False(result.Data.RecoveryRequired);
        Assert.Equal("starting", result.Data.Status);
        Assert.Equal("t1", result.Data.TraceId);
        Assert.Equal(GateBotStrategyType.SmartPosition, result.Data.StrategyType);
        var sent = Assert.Single(handler.Requests);
        Signed(sent);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/v4/bot/smart-position/create", sent.RequestUri.AbsolutePath);
        Assert.Equal("req", Assert.Single(sent.Headers["X-Request-Id"]));
        Assert.Equal("client", Assert.Single(sent.Headers["X-Trace-Id"]));
        Assert.Equal("svc", Assert.Single(sent.Headers["X-Gate-Service-Id"]));
        Assert.Equal("tr-TR", Assert.Single(sent.Headers["X-Gate-AppLang"]));
        var body = JObject.Parse(sent.Content);
        Assert.Equal(2, body.Count);
        Assert.Equal("smart_position", (string?)body["strategy_type"]);
        var p = body["create_params"]!;
        Assert.Equal("150.000000000000000001", (string?)p["begin_money_amount"]);
        Assert.Equal("USDT", (string?)p["begin_money_currency"]);
        Assert.Equal("1m", (string?)p["period"]);
        Assert.Equal(JTokenType.Integer, p["close_flag"]!.Type);
        Assert.Equal(0, (int)p["close_flag"]!);
        Assert.False((bool)p["is_use_base"]!);
        Assert.Null(p["threshold"]);
        Assert.Equal("0.20", (string?)p["stop_profit"]);
        Assert.Equal("0.05", (string?)p["stop_loss"]);
        Assert.Equal("BTC", (string?)p["asset_info"]![0]!["asset"]);
        Assert.Equal("0.60", (string?)p["asset_info"]![0]!["rate"]);
        Assert.Equal("0.40", (string?)p["asset_info"]![1]!["rate"]);
    }

    [Fact]
    public async Task Futures_combo_is_signed_and_preserves_partial_failure_identity_without_fabricating_members()
    {
        var handler = Handler("""{"code":503,"message":"check","data":{"strategy_id":"combo","operation_status":"pending","recovery_required":true}}""");
        using var client = Client(handler);
        var result = await client.Bot.CreateFuturesComboAsync(new() { CreateParameters = Combo() });
        Assert.False(result.Success);
        Assert.Equal(503, result.Error!.Code);
        Assert.Equal("combo", result.Data.StrategyId);
        Assert.Null(result.Data.StrategyType);
        Assert.True(result.Data.RecoveryRequired);
        var sent = Assert.Single(handler.Requests);
        Signed(sent);
        Assert.Equal("/api/v4/bot/futures-combo/create", sent.RequestUri.AbsolutePath);
        var body = JObject.Parse(sent.Content);
        Assert.Equal(2, body.Count);
        Assert.Equal("futures_combo", (string?)body["strategy_type"]);
        var p = body["create_params"]!;
        Assert.Null(p["period"]);
        Assert.Null(p["stop_loss"]);
        Assert.Null(p["stop_profit"]);
        Assert.Equal(100, (int)p["leverage"]!);
        Assert.Equal("0.50", (string?)p["threshold"]);
        Assert.Equal("buy", (string?)p["asset_info"]![0]!["side"]);
        Assert.Equal("sell", (string?)p["asset_info"]![1]!["side"]);
        Assert.Equal("0.99", (string?)p["asset_info"]![1]!["rate"]);
        Assert.Equal("ETH_USDT", (string?)p["asset_info"]![1]!["market"]);
    }

    [Fact]
    public async Task Invalid_portfolio_instructions_do_not_reach_http()
    {
        var handler = Handler();
        using var client = Client(handler);
        var smart = Smart();
        var first = smart.AssetInfo[0];
        var last = smart.AssetInfo[1];
        foreach (var p in new[]
        {
            smart with { BeginMoneyCurrency = "USDC" }, smart with { BeginMoneyAmount = 0 }, smart with { CloseFlag = 2 },
            smart with { Period = null }, smart with { Threshold = 0.1m }, smart with { Period = "29d" },
            smart with { Period = "0m" }, smart with { Period = null, Threshold = 0.12345m },
            smart with { Period = null, Threshold = 1 }, smart with { AssetInfo = [first] },
            smart with { AssetInfo = [first, null!] }, smart with { AssetInfo = [first, last with { Asset = "btc" }] },
            smart with { AssetInfo = [first with { Rate = 0.599m }, last with { Rate = 0.401m }] },
            smart with { AssetInfo = [first, last with { Rate = 0.39m }] },
            smart with { AssetInfo = Enumerable.Repeat(first, 11).ToList() },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.CreateSmartPositionAsync(new() { CreateParameters = p }));
        var combo = Combo();
        foreach (var p in new[]
        {
            combo with { Leverage = 0 }, combo with { Leverage = 101 }, combo with { Threshold = 0.009m },
            combo with { Threshold = 0.51m }, combo with { Threshold = null, Period = "2h" },
            combo with { Period = "30m" }, combo with { AssetInfo = [] },
            combo with { AssetInfo = [combo.AssetInfo[0] with { Side = default }, combo.AssetInfo[1]] },
            combo with { AssetInfo = [combo.AssetInfo[0] with { Rate = 0.02m }, combo.AssetInfo[1]] },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.CreateFuturesComboAsync(new() { CreateParameters = p }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(GateBotStopMode.Market, "market")]
    [InlineData(GateBotStopMode.NoClose, "no_close")]
    [InlineData(GateBotStopMode.Limit, "limit")]
    public async Task Smart_position_stop_uses_only_the_explicit_exit(GateBotStopMode mode, string wire)
    {
        var handler = Handler(Success("""{"strategy_id":"id","strategy_type":"smart_position","status":"stopping"}"""));
        using var client = Client(handler);
        var result = await client.Bot.StopPortfolioAsync(new()
        {
            StrategyId = "id", StrategyType = GateBotStrategyType.SmartPosition, StopMode = mode,
            StopOptions = mode == GateBotStopMode.Limit ? new() { Price = "102.25", Expiration = 9007199254740993, Slip = 0.001001m } : null,
        });
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Null(result.Data.RecoveryRequired);
        var request = Assert.Single(handler.Requests);
        Signed(request);
        var body = JObject.Parse(request.Content);
        Assert.Equal(wire, (string?)body["stop_mode"]);
        if (mode == GateBotStopMode.Limit)
        {
            var options = body["stop_options"]!;
            Assert.Equal("102.25", (string?)options["price"]);
            Assert.Equal(9007199254740993, (long)options["expiration"]!);
            Assert.Equal("0.001001", (string?)options["slip"]);
        }
        else Assert.Null(body["stop_options"]);
    }

    [Fact]
    public async Task Stops_cannot_fall_back_to_a_different_exit_or_silently_drop_options()
    {
        var handler = Handler(Success("""{"strategy_id":"combo","strategy_type":"futures_combo"}"""));
        using var client = Client(handler);
        var stop = new GateBotPortfolioStopRequest { StrategyId = "id", StrategyType = GateBotStrategyType.SmartPosition };
        var options = new GateBotStopOptions { Price = "1", Expiration = 1 };
        var limit = stop with { StopMode = GateBotStopMode.Limit };
        foreach (var item in new[]
        {
            stop, limit, stop with { StopMode = (GateBotStopMode)99 },
            stop with { StopMode = GateBotStopMode.NoClose, StopOptions = options },
            stop with { StopMode = GateBotStopMode.Market, StopOptions = options },
            limit with { StopOptions = options with { Expiration = 0 } },
            limit with { StopOptions = options with { Price = " " } },
            limit with { StopOptions = options with { Slip = 0.0009m } },
            limit with { StopOptions = options with { Slip = 0.051m } },
            limit with { StopOptions = options with { Slip = 0.0010001m } },
            stop with { StrategyType = GateBotStrategyType.FuturesCombo, StopMode = GateBotStopMode.NoClose },
            stop with { StrategyType = GateBotStrategyType.SpotGrid, StopOptions = options },
            stop with { StrategyType = default }, stop with { StrategyType = GateBotStrategyType.MarginGrid, StrategyId = " " },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.StopPortfolioAsync(item));
        Assert.Empty(handler.Requests);
        Assert.True((await client.Bot.StopPortfolioAsync("combo", GateBotStrategyType.FuturesCombo)).Success);
        var body = JObject.Parse(Assert.Single(handler.Requests).Content);
        Assert.Equal(2, body.Count);
        Assert.Equal("futures_combo", (string?)body["strategy_type"]);
    }

    private static GateBotContractMartingaleCreateParameters Martingale() => new()
    {
        InvestAmount = 100.01m, PriceDeviation = 0.02m, MaxOrders = 1, TakeProfitRatio = 0.01m,
        Direction = GateBotContractMartingaleDirection.Buy, Leverage = 3,
    };

    [Theory]
    [InlineData(null, null)]
    [InlineData(GateBotStopLossPriceType.Last, "last")]
    [InlineData(GateBotStopLossPriceType.Index, "index")]
    [InlineData(GateBotStopLossPriceType.Mark, "mark")]
    public async Task Fixed_stop_basis_is_never_inferred(GateBotStopLossPriceType? basis, string? key)
    {
        var handler = Handler(Success("""{"strategy_id":"id","strategy_type":"contract_martingale"}"""));
        using var client = Client(handler);
        var p = Martingale() with { StopLossPrice = basis == null ? null : 20.5m, StopLossPriceType = basis };
        var result = await client.Bot.CreateContractMartingaleAsync("BTC_USDT", p);
        Assert.True(result.Success, result.Error?.ToString());
        var request = Assert.Single(handler.Requests);
        Signed(request);
        var wire = JObject.Parse(request.Content)["create_params"]!;
        Assert.Equal("100.01", (string?)wire["invest_amount"]);
        Assert.Equal(1, (int)wire["max_orders"]!);
        Assert.Equal(key, (string?)wire["stop_loss_price_type"]);
        if (basis == null) Assert.Null(wire["stop_loss_price"]);
        else Assert.Equal("20.5", (string?)wire["stop_loss_price"]);
    }

    [Fact]
    public async Task All_six_legacy_creates_validate_before_http()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.Bot;
        var p = Martingale();
        foreach (var bad in new[]
        {
            p with { StopLossPrice = 20 }, p with { StopLossPriceType = GateBotStopLossPriceType.Index },
            p with { StopLossPrice = 0, StopLossPriceType = GateBotStopLossPriceType.Last },
            p with { StopLossPrice = 10, StopLossPriceType = (GateBotStopLossPriceType)99 },
            p with { MaxOrders = 0 }, p with { Direction = default }, p with { InvestAmount = 0 },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateContractMartingaleAsync("BTC_USDT", bad));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateSpotGridAsync("BTC_USDT", new() { Money = 5, LowPrice = 1, HighPrice = 2, GridNumber = 0 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateMarginGridAsync("BTC_USDT", new() { Money = 5, LowPrice = 1, HighPrice = 2, GridNumber = 1 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFuturesGridAsync("BTC_USDT", new() { Money = 5, LowPrice = 1, HighPrice = 2, GridNumber = 1, Leverage = 10, PriceType = (GateBotGridPriceType)2 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateInfiniteGridAsync("BTC_USDT", new() { Money = 5, PriceFloor = 1, ProfitPerGrid = 0.05m, GridNumber = 0 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateSpotMartingaleAsync("BTC_USDT", new() { InvestAmount = 5, MaxOrders = 0, PriceDeviation = 0.1m, TakeProfitRatio = 0.1m }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateContractMartingaleAsync("  ", p));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_recommendation_refresh_preserves_encoded_preview_and_distinct_ids(bool raw)
    {
        var fixture = JsonFixture.Parse("Docs/Bot/recommend.success.json");
        var row = fixture["data"]!["recommendations"]![0]!;
        row["strategy_params_preview"] = """{"weight":0.1234567890123456789,"id":"2026-01-01T00:00:00Z"}""";
        row["strategy_type"] = "smart_position";
        var handler = Handler(fixture.ToString());
        using var client = Client(handler, raw);
        var request = new GateBotRecommendationRequest
        {
            StrategyType = GateBotStrategyType.SmartPosition, RefreshRecommendationId = "smart_position|BTC_USDT",
            ExcludeRecommendationId = "smart_position|BTC_USDT|bt-1|a1", Limit = 10,
        };
        var result = await client.Bot.GetStrategyRecommendationsAsync(request);
        Assert.True(result.Success, result.Error?.ToString());
        var recommendation = Assert.Single(result.Data.Recommendations);
        Assert.Equal(GateBotStrategyType.SmartPosition, recommendation.StrategyType);
        Assert.Equal(0.1234567890123456789m, (decimal)recommendation.StrategyParametersPreview["weight"]!);
        Assert.Equal(JTokenType.String, recommendation.StrategyParametersPreview["id"]!.Type);
        Assert.Equal(JTokenType.String, JObject.FromObject(recommendation)["strategy_params_preview"]!.Type);
        var sent = Assert.Single(handler.Requests);
        Signed(sent);
        var query = Uri.UnescapeDataString(sent.RequestUri.Query);
        Assert.Contains("exclude_recommendation_id=smart_position|BTC_USDT|bt-1|a1", query);
        Assert.Contains("refresh_recommendation_id=smart_position|BTC_USDT", query);
        Assert.Contains("strategy_type=smart_position", query);
        Assert.DoesNotContain("scene=", query);
    }

    [Fact]
    public async Task Discovery_rejects_manual_types_and_invalid_exclusions_but_allows_empty_results()
    {
        var handler = Handler(Success("""{"scene":"refresh","recommendations":[],"unsupported_filters":["invest_amount"]}"""));
        using var client = Client(handler);
        var r = new GateBotRecommendationRequest { Scene = GateBotDiscoverScene.Refresh, RefreshRecommendationId = "spot_grid|BTC_USDT" };
        foreach (var invalid in new[]
        {
            r with { Limit = 0 }, r with { Limit = 11 }, r with { StrategyType = GateBotStrategyType.ContractMartingale },
            r with { StrategyType = GateBotStrategyType.FuturesCombo }, r with { RefreshRecommendationId = "bad" },
            r with { ExcludeRecommendationId = "spot_grid|BTC_USDT" },
            r with { Scene = GateBotDiscoverScene.Bundle, ExcludeRecommendationId = "spot_grid|BTC_USDT|id" },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.GetStrategyRecommendationsAsync(invalid));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.GetRunningPortfoliosAsync(pageSize: 51));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.GetRunningPortfoliosAsync(page: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Bot.GetPortfolioDetailAsync("", GateBotStrategyType.SmartPosition));
        Assert.Empty(handler.Requests);
        var result = await client.Bot.GetStrategyRecommendationsAsync(r with { Limit = 1 });
        Assert.Empty(result.Data.Recommendations);
        Assert.Equal("invest_amount", Assert.Single(result.Data.UnsupportedFilters));
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Portfolio_details_preserve_unverified_facts_and_int64_metrics(bool raw)
    {
        var fixture = JsonFixture.Parse("Docs/Bot/detail.success.json");
        var row = fixture["data"]!;
        row["market"] = "";
        row["strategy_type"] = "futures_combo";
        row["status"] = "finished";
        row["positions_status"] = "partial";
        row["positions"] = JArray.Parse("""[{"market":"BTC_USDT","amount":"-0.001","amount_unit":"BTC","position_value":"80","position_value_unit":"USDT","leverage":"12.5","target_weight":"0.25","side":"sell"}]""");
        row["position"] = null;
        row["assets"] = new JArray();
        row["markets"] = new JArray("BTC_USDT", "ETH_USDT");
        row["configuration"] = JObject.Parse("""{"period":"4h","leverage":5}""");
        row["stop_progress"] = JObject.Parse("""{"trading_finished":true,"funds_returned":false,"refund_amount":"0.0000000000000000001","refund_currency":"USDT"}""");
        row["base_info"]!["created_at"] = "2026-10-27T12:12:12Z";
        foreach (var field in new[] { "arbitrage_count", "grid_count", "finished_rounds" })
            row["metrics"]![field] = 9007199254740993L;
        var handler = Handler(fixture.ToString());
        using var client = Client(handler, raw);
        var result = await client.Bot.GetPortfolioDetailAsync("bot-strategy-001", GateBotStrategyType.FuturesCombo);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("partial", result.Data.PositionsStatus);
        Assert.Null(result.Data.Position);
        Assert.Empty(result.Data.Assets);
        Assert.Equal(2, result.Data.Markets.Count);
        var position = Assert.Single(result.Data.Positions);
        Assert.Equal(-0.001m, position.Amount);
        Assert.Equal("BTC", position.AmountUnit);
        Assert.Equal("USDT", position.PositionValueUnit);
        Assert.Equal(12.5m, position.Leverage);
        Assert.Equal(0.25m, position.TargetWeight);
        Assert.Equal("4h", (string?)result.Data.Configuration["period"]);
        Assert.Null(result.Data.MartingaleConfiguration);
        Assert.True(result.Data.StopProgress.TradingFinished);
        Assert.False(result.Data.StopProgress.FundsReturned);
        Assert.Equal(0.0000000000000000001m, result.Data.StopProgress.RefundAmount);
        Assert.Null(result.Data.StopProgress.AccountReleased);
        Assert.Equal(9007199254740993L, result.Data.Metrics.ArbitrageCount);
        Assert.Equal(9007199254740993L, result.Data.Metrics.GridCount);
        Assert.Equal(9007199254740993L, result.Data.Metrics.FinishedRounds);
        Assert.Equal(2026, result.Data.BaseInfo.CreatedAt!.Value.Year);
        Signed(Assert.Single(handler.Requests));
    }

    [Theory]
    [InlineData("spot_martingale", GateBotStrategyType.SpotMartingale)]
    [InlineData("contract_martingale", GateBotStrategyType.ContractMartingale)]
    public async Task Martingale_configuration_preserves_legacy_values_without_inventing_protection(string wire, GateBotStrategyType type)
    {
        var fixture = JsonFixture.Parse("Docs/Bot/detail.success.json");
        fixture["data"]!["strategy_type"] = wire;
        fixture["data"]!["configuration"] = JObject.Parse(type == GateBotStrategyType.SpotMartingale
            ? """{"max_orders":5,"stop_loss_per_cycle":"-0.02","trigger_price":"111.02"}"""
            : """{"max_orders":9007199254740993,"first_order_size":"","stop_loss_price_rule":{"price":"0","price_type":"42","is_gte":false}}""");
        using var client = Client(Handler(fixture.ToString()));
        var data = (await client.Bot.GetPortfolioDetailAsync("bot-strategy-001", type)).Data;
        Assert.Null(data.StopProgress);
        Assert.Null(data.Positions);
        var settings = data.MartingaleConfiguration;
        if (type == GateBotStrategyType.SpotMartingale)
        {
            Assert.Equal(-0.02m, settings.StopLossPerCycle);
            Assert.Null(settings.StopLossPriceRule);
        }
        else
        {
            Assert.Equal(9007199254740993L, settings.MaxOrders);
            Assert.Equal("", settings.FirstOrderSize);
            Assert.Equal("42", settings.StopLossPriceRule.PriceType);
            Assert.False(settings.StopLossPriceRule.IsGreaterThanOrEqual);
        }
    }

    [Fact]
    public async Task Saved_instructions_preserve_the_exact_basis_and_reject_legacy_or_rounded_input()
    {
        var order = new GateBotContractMartingaleCreateRequest
        {
            Market = "BTC_USDT", CreateParameters = Martingale() with
            {
                StopLossPrice = 1.00000000000000000001m, StopLossPriceType = GateBotStopLossPriceType.Index,
            },
        };
        var json = JsonConvert.SerializeObject(order);
        var saved = JsonConvert.DeserializeObject<GateBotContractMartingaleCreateRequest>(json);
        var handler = Handler(Success("""{"strategy_id":"ok"}"""));
        using var client = Client(handler);
        Assert.True((await client.Bot.CreateContractMartingaleAsync(saved!)).Success);
        var body = JObject.Parse(Assert.Single(handler.Requests).Content);
        Assert.True(JToken.DeepEquals(JObject.Parse(json), body));
        Assert.Equal("1.00000000000000000001", (string?)body["create_params"]!["stop_loss_price"]);
        foreach (var invalid in new[]
        {
            json.Replace("stop_loss_price_type", "StopLossPriceType"),
            json.Replace("contract_martingale", "spot_martingale"),
            json.Replace("\"index\"", "2"),
            json.Replace("\"1.00000000000000000001\"", "1.00000000000000000001"),
            json.Replace("\"max_orders\":1", "\"max_orders\":1.5"),
            """{"Market":"BTC_USDT","CreateParameters":{"StopLossPrice":1.25}}""",
        }) Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateBotContractMartingaleCreateRequest>(invalid));
        var stop = """{"strategy_type":"smart_position","strategy_id":"abc","stop_mode":"limit","stop_options":{"price":"10","expiration":1}}""";
        var parsed = JsonConvert.DeserializeObject<GateBotPortfolioStopRequest>(stop);
        Assert.Equal(GateBotStopMode.Limit, parsed!.StopMode);
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateBotPortfolioStopRequest>(stop.Replace(":1}", ":1.6}")));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateBotPortfolioStopRequest>(stop.Replace("stop_mode", "StopMode")));
    }

    [Fact]
    public async Task Missing_required_collections_and_flags_do_not_turn_into_defaults()
    {
        var running = JsonFixture.Parse("Docs/Bot/running.success.json");
        ((JObject)running["data"]!).Remove("items");
        using var list = Client(Handler(running.ToString()));
        Assert.False((await list.Bot.GetRunningPortfoliosAsync()).Success);

        var recommendation = JsonFixture.Parse("Docs/Bot/recommend.success.json");
        ((JObject)recommendation["data"]!).Remove("unsupported_filters");
        using var discovery = Client(Handler(recommendation.ToString()));
        Assert.False((await discovery.Bot.GetStrategyRecommendationsAsync()).Success);

        var detail = JsonFixture.Parse("Docs/Bot/detail.success.json");
        ((JObject)detail["data"]!).Remove("stop_supported");
        using var one = Client(Handler(detail.ToString()));
        Assert.False((await one.Bot.GetPortfolioDetailAsync("bot-strategy-001", GateBotStrategyType.SpotGrid)).Success);
    }

    [Fact]
    public async Task Running_portfolios_distinguish_assets_and_markets_without_assuming_a_pair()
    {
        var fixture = JsonFixture.Parse("Docs/Bot/running.success.json");
        var item = fixture["data"]!["items"]![0]!;
        item["market"] = "";
        item["assets"] = new JArray("BTC", "ETH");
        item["strategy_type"] = "smart_position";
        var handler = Handler(fixture.ToString());
        using var client = Client(handler);
        var response = await client.Bot.GetRunningPortfoliosAsync(GateBotStrategyType.SmartPosition, pageSize: 50);
        var row = Assert.Single(response.Data.Items);
        Assert.Equal("", row.Market);
        Assert.Equal(["BTC", "ETH"], row.Assets);
        Assert.Null(row.Markets);
        var request = Assert.Single(handler.Requests);
        Assert.Contains("strategy_type=smart_position", request.RequestUri.Query);
        Signed(request);
    }

    [Fact]
    public async Task Invalid_stop_data_does_not_throw_or_create_verified_protection()
    {
        var detail = JsonFixture.Parse("Docs/Bot/detail.success.json");
        detail["data"]!["strategy_type"] = "contract_martingale";
        detail["data"]!["configuration"] = JObject.Parse("""{"stop_loss_price_rule":{"price_type":"last","price":true,"is_gte":1}}""");
        using var client = Client(Handler(detail.ToString()));
        var result = await client.Bot.GetPortfolioDetailAsync("bot-strategy-001", GateBotStrategyType.ContractMartingale);
        Assert.False(result.Success);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task Http_error_keeps_label_and_never_repeats_the_write()
    {
        var handler = Handler("""{"label":"FORBIDDEN","message":"denied"}""", HttpStatusCode.Forbidden);
        using var client = Client(handler);
        var result = await client.Bot.CreateFuturesComboAsync(new() { CreateParameters = Combo() });
        Assert.False(result.Success);
        Assert.Equal("FORBIDDEN", result.Error!.Data);
        Assert.Equal(HttpStatusCode.Forbidden, result.Response!.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("1m", "30m")]
    [InlineData("28d", "28d")]
    [InlineData("4h", "14d")]
    public async Task Rebalance_alternatives_and_boundaries_send_only_the_chosen_rule(string interval, string comboPeriod)
    {
        var handler = Handler(Success("""{"strategy_id":"created"}"""));
        using var client = Client(handler);
        var p = Smart() with { Period = interval, CloseFlag = null, IsUseBase = null, StopProfit = null, StopLoss = null };
        Assert.True((await client.Bot.CreateSmartPositionAsync(new() { CreateParameters = p })).Success);
        Assert.True((await client.Bot.CreateSmartPositionAsync(new() { CreateParameters = p with { Period = null, Threshold = 0.0001m } })).Success);
        var futures = Combo() with { Threshold = null, Period = comboPeriod, Leverage = 1 };
        Assert.True((await client.Bot.CreateFuturesComboAsync(new() { CreateParameters = futures })).Success);
        var bodies = handler.Requests.Select(r => JObject.Parse(r.Content)["create_params"]!).ToList();
        Assert.Equal(interval, (string?)bodies[0]["period"]);
        Assert.Null(bodies[0]["close_flag"]);
        Assert.Null(bodies[0]["is_use_base"]);
        Assert.Null(bodies[1]["period"]);
        Assert.Equal("0.0001", (string?)bodies[1]["threshold"]);
        Assert.Null(bodies[2]["threshold"]);
        Assert.Equal(comboPeriod, (string?)bodies[2]["period"]);
    }

    [Fact]
    public async Task Missing_identity_retains_pending_recovery_but_never_claims_success()
    {
        var handler = Handler(Success("""{"operation_status":"pending","recovery_required":true}"""));
        using var client = Client(handler);
        var stop = await client.Bot.StopPortfolioAsync("not-an-echo", GateBotStrategyType.SpotGrid);
        Assert.False(stop.Success);
        Assert.True(stop.Data.RecoveryRequired);
        Assert.Null(stop.Data.StrategyId);
        Assert.Equal("pending", stop.Data.OperationStatus);
        Assert.Equal("t1", stop.Data.TraceId);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AmbiguousWriteAcknowledgement_IsNotSuccess(bool raw)
    {
        var handler = Handler("""{"code":409,"code":200,"message":"ok","data":{"strategy_id":"id"}}""");
        using var client = Client(handler, raw);
        var result = await client.Bot.StopPortfolioAsync("id", GateBotStrategyType.SpotGrid);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Single(handler.Requests);
    }
}

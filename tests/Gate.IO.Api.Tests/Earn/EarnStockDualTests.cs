using Gate.IO.Api.Earn;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.Earn;

[Trait("Category", "Contract")]
public class EarnStockDualTests
{
    private static RecordingHttpMessageHandler Handler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Signed(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var hash = Convert.ToHexString(SHA512.HashData(request.ContentBytes)).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{Uri.UnescapeDataString(request.RequestUri.Query.TrimStart('?'))}\n{hash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }


    private const long Id = 9007199254740993;
    private const string Plan = """
        [{"id":9007199254740993,"instrument_name":"SAMPLE","type":"put","invest_currency":"USDT",
          "exercise_currency":"TEST","exercise_price":123.45678901234567890123456,"delivery_time":1700208000,
          "start_time":0,"end_time":1697685172,"status":"ONGOING","apy_display":"0.0114000000","min_amount":"1"}]
        """;
    private const string Order = """
        {"id":9007199254740993,"plan_id":176,"invest_amount":"1.0000000000000000000000001",
         "create_time":1697685172,"status":"INIT","invest_currency":"USDT","exercise_currency":"TEST",
         "exercise_price":"24500.0000000000","delivery_time":1700208000,"apy_display":"0.68","text":"t-tag"}
        """;
    private const string Preview = """
        {"create_timest":1775027285,"delivery_timest":1775289600,"exercise_price":"71303.44279",
         "invest_amount":"1","invest_currency":"TEST","name":"TEST-C","order_id":9007199254740993,
         "req_id":"2026-12-24T00:00:00Z","refund_service_charge":12345678900,"settle_price":"68781.0063",
         "settlement_amount":"0.99486528","settlement_currency":"TEST","settlement_interest":"0",
         "settlement_principle":"0.99486528","type":"call","money_back_timest":1775027958}
        """;

    private static RecordedHttpRequest Sent(RecordingHttpMessageHandler handler, string route, bool post = false, bool signed = true)
    {
        var wire = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/earn/dual/" + route, wire.RequestUri.AbsolutePath);
        Assert.Equal(post ? HttpMethod.Post : HttpMethod.Get, wire.Method);
        if (signed) Signed(wire);
        else
        {
            Assert.DoesNotContain("KEY", wire.Headers.Keys);
            Assert.DoesNotContain("SIGN", wire.Headers.Keys);
            Assert.DoesNotContain("Timestamp", wire.Headers.Keys);
        }
        return wire;
    }

    private static Dictionary<string, string> Query(RecordedHttpRequest wire)
        => wire.RequestUri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('=', 2)).ToDictionary(x => x[0], x => WebUtility.UrlDecode(x[1]));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task NoSchemaActions_SignExplicitValuesAndAcceptEmptyHttp200(bool raw, bool refund)
    {
        var handler = Handler("");
        using var client = Client(handler, raw);
        var result = refund
            ? await client.Earn.RefundStockDualInvestmentOrderAsync(Id, "2026-12-24T00:00:00Z")
            : await client.Earn.UpdateStockDualInvestmentReinvestAsync(Id, false);
        var body = JObject.Parse(Sent(handler, refund ? "stock/order-refund" : "stock/modify-order-reinvest", true).Content);
        Assert.Equal(2, body.Count);
        Assert.Equal(refund ? JTokenType.String : JTokenType.Integer, body["order_id"]!.Type);
        Assert.Equal(Id.ToString(), body["order_id"]!.ToString());
        if (refund)
        {
            Assert.Contains("2026-12-24T00:00:00Z", handler.Requests[0].Content);
            Assert.DoesNotContain("2026-12-24", result.Request!.Body);
        }
        else
        {
            Assert.Equal(JTokenType.Integer, body["status"]!.Type);
            Assert.Equal(0, (int)body["status"]!);
            Assert.Null(body["effective_time_duration"]);
        }
        Assert.True(result.Success, result.Error?.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Plans_UsePublicRoutesAndReadNumericStrikesAsDecimal(bool raw)
    {
        var handler = Handler(Plan);
        using var client = Client(handler, raw);
        var result = await client.Earn.GetStockDualInvestmentPlansAsync(Id, "TEST", GateEarnDualOptionType.Put, "USDT",
            GateEarnDualPlanSort.ShortPeriod, 2, 100);
        var query = Query(Sent(handler, "stock/investment_plan", signed: false));
        Assert.Equal(7, query.Count);
        Assert.Equal(Id.ToString(), query["plan_id"]);
        Assert.Equal("TEST", query["coin"]);
        Assert.Equal("put", query["type"]);
        Assert.Equal("USDT", query["quote_currency"]);
        Assert.Equal("short-period", query["sort"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("100", query["page_size"]);
        Assert.True(result.Success, result.Error?.ToString());
        var plan = Assert.Single(result.Data);
        Assert.Equal(Id, plan.Id);
        Assert.Equal(123.45678901234567890123456m, plan.ExercisePrice);
        Assert.Equal(0.0114m, plan.ApyDisplay);
        Assert.Equal(DateTime.UnixEpoch, plan.StartTime);
        Assert.Equal(GateEarnDualOptionType.Put, plan.Type);
        Assert.Equal(GateEarnDualPlanStatus.Ongoing, plan.Status);
        if (raw) Assert.Equal(Plan, result.Raw);
        else Assert.True(string.IsNullOrEmpty(result.Raw));

        var second = Handler(Plan.Replace("put", "call"));
        using var crypto = Client(second, raw);
        var standard = await crypto.Earn.GetDualInvestmentPlansAsync(pageSize: 101);
        Assert.True(standard.Success, standard.Error?.ToString());
        Assert.Equal("101", Query(Sent(second, "investment_plan", signed: false))["page_size"]);
        Assert.Equal(GateEarnDualOptionType.Call, Assert.Single(standard.Data).Type);
        Assert.Equal(plan.ExercisePrice, standard.Data[0].ExercisePrice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task NoSchemaActions_NeverTurnMalformedBodiesIntoSuccess(bool raw)
    {
        var handler = Handler("{");
        using var client = Client(handler, raw);
        var result = await client.Earn.UpdateStockDualInvestmentReinvestAsync(Id, true, 7200);
        Assert.False(result.Success);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(GateEarnDualRecommendationMode.Normal, "normal")]
    [InlineData(GateEarnDualRecommendationMode.Senior, "senior")]
    public async Task Recommendations_ExcludeExactLongIdsWithoutSendingCredentials(GateEarnDualRecommendationMode mode, string wireMode)
    {
        var handler = Handler("""
            [{"id":9007199254740993,"category":1,"type":"call","invest_currency":"TEST","exercise_currency":"USDT",
              "apy_display":"2.60","exercise_price":"71303.44279","delivery_timest":1775289600,"min_amount":"1","max_amount":"100000",
              "min_copies":1,"max_copies":100000,"invest_days":2,"invest_hours":"70.43458031"}]
            """);
        using var client = Client(handler);
        var result = await client.Earn.GetStockDualInvestmentRecommendationsAsync(mode, "TEST", GateEarnDualOptionType.Call, [123, Id]);
        Assert.True(result.Success, result.Error?.ToString());
        var wire = Sent(handler, "stock/project-recommend", signed: false);
        var query = Query(wire);
        Assert.Equal(4, query.Count);
        Assert.Equal($"123,{Id}", query["history_pids"]);
        Assert.Equal("call", query["type"]);
        Assert.Equal("TEST", query["coin"]);
        Assert.Equal(wireMode, query["mode"]);
        var item = Assert.Single(result.Data);
        Assert.Equal(Id, item.Id);
        Assert.Equal(70.43458031m, item.InvestHours);
        Assert.Equal(2.60m, item.ApyDisplay);
        Assert.Equal(100000, item.MaxCopies);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1775289600).UtcDateTime, item.DeliveryTime);
    }

    [Fact]
    public async Task StockHistory_SendsAllFiltersInSecondsAndKeepsNonActiveOrders()
    {
        var handler = Handler("[" + Order.Replace("INIT", "CANCELED") + "]");
        using var client = Client(handler);
        var result = await client.Earn.GetStockDualInvestmentOrdersAsync(new GateEarnStockDualOrderQueryRequest
        {
            Coin = "TEST", Page = 2, PageSize = 100, Limit = 35, Type = GateEarnDualOptionType.Call,
            Status = GateEarnDualOrderQueryStatus.SettlementProcessing,
            From = DateTime.UnixEpoch.AddSeconds(1700000000), To = DateTime.UnixEpoch.AddSeconds(1700000030),
        });
        Assert.True(result.Success, result.Error?.ToString());
        var query = Query(Sent(handler, "stock/orders"));
        Assert.Equal(8, query.Count);
        Assert.Equal("2", query["page"]);
        Assert.Equal("100", query["page_size"]);
        Assert.Equal("35", query["limit"]);
        Assert.Equal("call", query["type"]);
        Assert.Equal("TEST", query["coin"]);
        Assert.Equal("SETTLEMENT_PROCESSING", query["status"]);
        Assert.Equal("1700000000", query["from"]);
        Assert.Equal("1700000030", query["to"]);
        var order = Assert.Single(result.Data);
        Assert.Equal("CANCELED", order.Status);
        Assert.Null(order.SettlementAmount);
        Assert.Null(order.CompleteTime);
        Assert.Equal(1.0000000000000000000000001m, order.InvestAmount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StockPlacement_UsesExactTextAndOnlyExplicitFunding(bool raw)
    {
        var handler = Handler(Order);
        using var client = Client(handler, raw);
        var input = new GateEarnStockDualOrderRequest
        {
            PlanId = 176, Amount = 1.0000000000000000000000001m, Text = "t-tag",
            HitSpot = true, HitStock = false, HitSimple = true,
        };
        var saved = JsonConvert.SerializeObject(input);
        var copy = JsonConvert.DeserializeObject<GateEarnStockDualOrderRequest>(saved);
        Assert.Equal(input, copy);
        var result = await client.Earn.PlaceStockDualInvestmentOrderAsync(copy!);
        Assert.True(result.Success, result.Error?.ToString());
        var request = Sent(handler, "stock/orders", true);
        var body = JObject.Parse(request.Content);
        Assert.Equal(6, body.Count);
        Assert.Equal(saved, request.Content);
        Assert.Equal(JTokenType.String, body["plan_id"]!.Type);
        Assert.Equal("176", (string?)body["plan_id"]);
        Assert.Equal("1.0000000000000000000000001", (string?)body["amount"]);
        Assert.Equal("t-tag", (string?)body["text"]);
        foreach (var field in new[] { "hit_spot", "hit_stock", "hit_simple" })
        {
            Assert.Equal(JTokenType.Integer, body[field]!.Type);
            Assert.Equal(field == "hit_stock" ? 0 : 1, (int)body[field]!);
        }
        Assert.Equal(Id, result.Data.Id);
        var second = Handler(Order);
        using var minimal = Client(second);
        Assert.True((await minimal.Earn.PlaceStockDualInvestmentOrderAsync(176, 1)).Success);
        Assert.Equal(2, JObject.Parse(Sent(second, "stock/orders", true).Content).Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BalanceAndPreview_UseSignedStockRoutesAndDoNotInitiateARefund(bool raw)
    {
        var handler = Handler("""{"user_asset_usdt":"30.13","user_asset_btc":"0.00032798","user_total_interest_usdt":"581.19003892","user_total_interest_btc":"0.00632655"}""");
        using var client = Client(handler, raw);
        var balance = await client.Earn.GetStockDualInvestmentBalanceAsync();
        Assert.True(balance.Success, balance.Error?.ToString());
        Assert.Empty(Sent(handler, "stock/balance").RequestUri.Query);
        Assert.Equal(30.13m, balance.Data.UserAssetUsdt);
        Assert.Equal(0.00032798m, balance.Data.UserAssetBtc);
        Assert.Equal(581.19003892m, balance.Data.UserTotalInterestUsdt);
        Assert.Equal(0.00632655m, balance.Data.UserTotalInterestBtc);

        var second = Handler(Preview);
        using var previewClient = Client(second, raw);
        var preview = await previewClient.Earn.GetStockDualInvestmentRefundPreviewAsync(Id);
        Assert.True(preview.Success, preview.Error?.ToString());
        Assert.Equal("?order_id=" + Id, Sent(second, "stock/order-refund-preview").RequestUri.Query);
        Assert.Equal(Id, preview.Data.OrderId);
        Assert.Equal("2026-12-24T00:00:00Z", preview.Data.RequestId);
        Assert.Equal(12345678900, preview.Data.RefundServiceCharge);
        Assert.Equal(0.99486528m, preview.Data.SettlementPrincipal);
        Assert.Equal(0m, preview.Data.SettlementInterest);
        Assert.Equal(68781.0063m, preview.Data.SettlePrice);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1775027958).UtcDateTime, preview.Data.MoneyBackTime);
        Assert.Equal(GateEarnDualOptionType.Call, preview.Data.Type);

        var refund = new GateEarnStockDualRefundRequest { OrderId = Id, RequestId = preview.Data.RequestId };
        Assert.Equal(refund, JsonConvert.DeserializeObject<GateEarnStockDualRefundRequest>(JsonConvert.SerializeObject(refund)));
    }

    [Fact]
    public async Task Reinvestment_PreservesExplicitEnableAndDuration()
    {
        var handler = Handler("");
        using var client = Client(handler);
        var input = new GateEarnStockDualReinvestUpdateRequest { OrderId = Id, Enabled = true, EffectiveTimeDuration = 43200 };
        var saved = JsonConvert.SerializeObject(input);
        Assert.Equal(input, JsonConvert.DeserializeObject<GateEarnStockDualReinvestUpdateRequest>(saved));
        var result = await client.Earn.UpdateStockDualInvestmentReinvestAsync(input);
        Assert.True(result.Success, result.Error?.ToString());
        var request = Sent(handler, "stock/modify-order-reinvest", true);
        Assert.Equal(saved, request.Content);
        var body = JObject.Parse(request.Content);
        Assert.Equal(1, (int)body["status"]!);
        Assert.Equal(43200, (long)body["effective_time_duration"]!);
        Assert.Equal(JTokenType.Integer, body["effective_time_duration"]!.Type);
    }

    [Theory]
    [InlineData("CANCELED", false)]
    [InlineData("FAILED", false)]
    [InlineData("NEW_STATUS", false)]
    [InlineData("SETTLEMENT_PROCESSING", true)]
    [InlineData("SETTLEMENT_SUCCESS", true)]
    public async Task Placement_SeparateOrderIdentityFromOutcome(string state, bool success)
    {
        var handler = Handler(Order.Replace("INIT", state));
        using var client = Client(handler);
        var result = await client.Earn.PlaceStockDualInvestmentOrderAsync(176, 1m);
        Assert.Equal(success, result.Success);
        Assert.Equal(Id, result.Data.Id);
        Assert.Equal(state, result.Data.Status);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InvalidAcknowledgements_NeverConfirmOrRetry(bool raw)
    {
        foreach (var response in new[] { "{}", "[]", "null", "{", """{"id":2,"status":"INIT"}""",
            """{"id":2,"plan_id":176,"status":"FAILED","Status":"INIT"}""", Order + "{}",
            """{"id":2,"id":3,"plan_id":176,"status":"INIT"}""", """{"id":1.3,"plan_id":176,"status":"INIT"}""",
            """{"id":2,"plan_id":176,"status":"INIT","invest_amount":"1.00000000000000000000000000001"}""",
            """{"id":2,"plan_id":175,"status":"INIT"}""", """{"id":2,"plan_id":176,"status":"INIT","text":1}""" })
        {
            var handler = Handler(response);
            using var client = Client(handler, raw);
            var result = await client.Earn.PlaceStockDualInvestmentOrderAsync(176, 1m);
            Assert.False(result.Success, response);
            Assert.Null(result.Error!.Data);
            Assert.Single(handler.Requests);
        }

        foreach (var response in new[] { "{}", """{"order_id":1,"req_id":"token"}""", """{"order_id":9007199254740993}""",
            """{"order_id":9007199254740993,"req_id":"x","Req_Id":"y"}""",
            """{"order_id":9007199254740993,"req_id":true}""", """{"order_id":9007199254740993,"req_id":" "}""" })
        {
            var handler = Handler(response);
            using var client = Client(handler, raw);
            var result = await client.Earn.GetStockDualInvestmentRefundPreviewAsync(Id);
            Assert.False(result.Success, response);
            Assert.Null(result.Data);
            Assert.Single(handler.Requests);
        }
    }

    [Fact]
    public async Task InvalidFinancialInstructions_FailBeforeHttp()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.Earn;
        await Assert.ThrowsAsync<ArgumentNullException>(() => api.PlaceStockDualInvestmentOrderAsync(null!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceStockDualInvestmentOrderAsync(0, 1m));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceStockDualInvestmentOrderAsync(1, -1m));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceStockDualInvestmentOrderAsync(1, 0m));
        foreach (var text in new[] { "", "tag", "t-ç", "t-a\n", "t- ", "t-a+b", "t-" + new string('b', 29) })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceStockDualInvestmentOrderAsync(1, 1m, text));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentRefundPreviewAsync(0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.RefundStockDualInvestmentOrderAsync(-1, "token"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.RefundStockDualInvestmentOrderAsync(1, " "));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateStockDualInvestmentReinvestAsync(0, false));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateStockDualInvestmentReinvestAsync(new GateEarnStockDualReinvestUpdateRequest { OrderId = Id }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateStockDualInvestmentReinvestAsync(1, true, -1));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task InvalidStockFiltersAndCryptoOnlyModes_AreNotForwarded()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.Earn;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentPlansAsync(planId: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentPlansAsync(pageSize: 101));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentPlansAsync(sort: (GateEarnDualPlanSort)70));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentPlansAsync(type: (GateEarnDualOptionType)0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentPlansAsync(quoteCurrency: " "));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetDualInvestmentPlansAsync(quoteCurrency: (GateEarnDualQuoteCurrency)99));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentRecommendationsAsync(GateEarnDualRecommendationMode.ApyAscending));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentRecommendationsAsync(historyProductIds: [1, 0]));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentOrdersAsync(page: -1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentOrdersAsync(limit: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentOrdersAsync(pageSize: 101));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentOrdersAsync(from: DateTime.UnixEpoch.AddDays(1), to: DateTime.UnixEpoch));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetStockDualInvestmentOrdersAsync(status: (GateEarnDualOrderQueryStatus)0));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{"plan_id":"1","amount":"1","hit_spot":2}""")]
    [InlineData("""{"plan_id":"1","amount":"1","hit_stock":true}""")]
    [InlineData("""{"plan_id":"1","amount":"1","hit_simple":"1"}""")]
    [InlineData("""{"plan_id":"1","amount":"1","hit_spot":0,"hit_spot":1}""")]
    [InlineData("""{"plan_id":"1","amount":"1","hit_spot":0,"HIT_SPOT":1}""")]
    [InlineData("""{"plan_id":"1","amount":"1","hit_simpel":0}""")]
    [InlineData("""{"plan_id":"1","amount":1.0}""")]
    [InlineData("""{"plan_id":"1","amount":"0.12345678901234567890123456789"}""")]
    [InlineData("""{"plan_id":1,"amount":"1"}""")]
    [InlineData("""{"plan_id":"9223372036854775808","amount":"1"}""")]
    [InlineData("""{"plan_id":"1","amount":"1","text":1}""")]
    public void SavedStockOrders_RejectAmbiguity(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateEarnStockDualOrderRequest>(json));

    [Theory]
    [InlineData("""{"order_id":1}""")]
    [InlineData("""{"status":1}""")]
    [InlineData("""{"order_id":"1","status":1}""")]
    [InlineData("""{"order_id":1,"status":null}""")]
    [InlineData("""{"order_id":1,"status":1.2}""")]
    [InlineData("""{"order_id":1,"status":0,"effective_time_duration":1.5}""")]
    public void SavedReinvestment_NeedsExplicitDecisionAndOrder(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateEarnStockDualReinvestUpdateRequest>(json));

    [Fact]
    public void ExistingCryptoPlanSnapshots_KeepNumericAmounts()
    {
        var json = """{"id":1,"type":"call","apy_display":0.125,"min_amount":0.025,"exercise_price":125.125,"status":"ENDED"}""";
        var plan = JsonConvert.DeserializeObject<GateEarnDualPlan>(json)!;
        Assert.Equal(0.125m, plan.ApyDisplay);
        Assert.Equal(0.025m, plan.MinAmount);
        var saved = JObject.FromObject(plan);
        Assert.Equal(JTokenType.Float, saved["apy_display"]!.Type);
        Assert.Equal(JTokenType.Float, saved["min_amount"]!.Type);
        Assert.Equal("call", (string?)saved["type"]);
    }

    [Theory]
    [InlineData("false")]
    [InlineData("[]")]
    [InlineData("""{"label":"REFUSED","message":"refused"}""")]
    [InlineData("""{"code":123}""")]
    [InlineData("""{}{"label":"REFUSED"}""")]
    public async Task UnexpectedActionResponses_AreNotConfirmed(string json)
    {
        foreach (var raw in new[] { true, false })
        {
            var handler = Handler(json);
            using var client = Client(handler, raw);
            var result = await client.Earn.RefundStockDualInvestmentOrderAsync(123, "preview");
            Assert.False(result.Success);
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task HttpRejections_RetainStatusAndLabelWithoutRetries(HttpStatusCode status)
    {
        foreach (var action in new[] { "refund", "reinvest", "place" })
        {
            var handler = Handler("""{"label":"REJECTED","message":"refused"}""", status);
            using var client = Client(handler);
            if (action == "place")
            {
                var order = await client.Earn.PlaceStockDualInvestmentOrderAsync(Id, 1m);
                Assert.False(order.Success);
                Assert.Equal(status, order.Response!.StatusCode);
                Assert.Equal("REJECTED", order.Error!.Data);
            }
            else
            {
                var result = action == "refund" ? await client.Earn.RefundStockDualInvestmentOrderAsync(Id, "preview")
                    : await client.Earn.UpdateStockDualInvestmentReinvestAsync(Id, false);
                Assert.False(result.Success);
                Assert.Equal(status, result.Response!.StatusCode);
                Assert.Equal("REJECTED", result.Error!.Data);
            }
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("""[{"id":1,"type":"PUT"}]""")]
    [InlineData("""[{"id":1,"type":"put","exercise_price":true}]""")]
    [InlineData("""[{"id":1,"type":"put","min_amount":"0.12345678901234567890123456789"}]""")]
    [InlineData("""[{"id":1,"type":"put","status":"NEW"}]""")]
    [InlineData("""[{"id":1,"id":2,"type":"call"}]""")]
    public async Task InvalidPlans_AreNotTradableRows(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.Earn.GetStockDualInvestmentPlansAsync()).Success);
        Assert.False((await client.Earn.GetDualInvestmentPlansAsync()).Success);
    }

    [Fact]
    public async Task OmittedStockFiltersAndOptionalData_AreNotDefaulted()
    {
        var handler = Handler("""[{"id":1}]""");
        using var client = Client(handler);
        var plan = Assert.Single((await client.Earn.GetStockDualInvestmentPlansAsync()).Data);
        Assert.Null(plan.MinAmount);
        Assert.Null(plan.ExercisePrice);
        Assert.Null(plan.Type);
        Assert.Empty(Sent(handler, "stock/investment_plan", signed: false).RequestUri.Query);

        var second = Handler("[]");
        using var recommendations = Client(second);
        Assert.Empty((await recommendations.Earn.GetStockDualInvestmentRecommendationsAsync()).Data);
        Assert.Empty(Sent(second, "stock/project-recommend", signed: false).RequestUri.Query);
        var third = Handler("[]");
        using var orders = Client(third);
        Assert.Empty((await orders.Earn.GetStockDualInvestmentOrdersAsync()).Data);
        Assert.Empty(Sent(third, "stock/orders").RequestUri.Query);
    }

    [Fact]
    public void Saved_stock_dual_choices_and_counters_round_trip_through_jobject()
    {
        var instruction = new GateEarnStockDualOrderRequest { PlanId = Id, Amount = 1.5m, HitStock = false, HitSpot = true };
        Assert.Equal(instruction, JObject.FromObject(instruction).ToObject<GateEarnStockDualOrderRequest>());
        var plan = new GateEarnStockDualRecommendation { Id = Id, Category = 1 };
        Assert.Equal(plan, JObject.FromObject(plan).ToObject<GateEarnStockDualRecommendation>());
    }
}

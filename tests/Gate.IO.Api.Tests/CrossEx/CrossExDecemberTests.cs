using Gate.IO.Api.CrossEx;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.CrossEx;

[Trait("Category", "Contract")]
public class CrossExDecemberTests
{
    private const string Action = """{"order_id":"9007199254740993","text":"ref"}""";
    private static HttpResponseMessage Response(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static RecordingHttpMessageHandler Handler(string json) => new(_ => Response(json));

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Capacity_is_public_and_never_round_trips_through_double(bool raw)
    {
        var handler = Handler("""[{"symbol":"ASTER_FUTURE_BTC_USDT","position_side":"LONG","available_to_open_notional":390.62500000000000000001},{"symbol":"ASTER_FUTURE_BTC_USDT","position_side":"SHORT","available_to_open_notional":0}]""");
        using var client = Client(handler, raw);
        var result = await client.CrossEx.GetOpenCapacityAsync();
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(390.62500000000000000001m, result.Data[0].AvailableToOpenNotional);
        Assert.Equal(GateCrossExPositionSide.Short, result.Data[1].PositionSide);
        Assert.Equal(0m, result.Data[1].AvailableToOpenNotional);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/crossex/rule/open_capacity", request.RequestUri.AbsolutePath);
        Assert.DoesNotContain("KEY", request.Headers.Keys);
        Assert.DoesNotContain("SIGN", request.Headers.Keys);
    }

    [Theory]
    [InlineData("""[{"symbol":"X","position_side":"NONE","available_to_open_notional":12}]""")]
    [InlineData("""[{"symbol":"X","position_side":"SHORT"}]""")]
    [InlineData("""[{"symbol":"X","position_side":"LONG","available_to_open_notional":true}]""")]
    [InlineData("""[null]""")]
    public async Task Invalid_capacity_is_not_a_zero_limit(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.CrossEx.GetOpenCapacityAsync()).Success);
    }

    [Theory]
    [InlineData("US_STOCK_AAPL_USDT", GateCrossExExchangeType.US, "US")]
    [InlineData("HK_STOCK_00700_USDT", GateCrossExExchangeType.HK, "HK")]
    [InlineData("KR_ETF_123456_USDT", GateCrossExExchangeType.KR, "KR")]
    [InlineData("JP_STOCK_7203_USDT", GateCrossExExchangeType.JP, "JP")]
    public async Task Securities_use_signed_native_prices_and_quantities(string symbol, GateCrossExExchangeType market, string wire)
    {
        var handler = new RecordingHttpMessageHandler(r => Response(r.Method == HttpMethod.Post ? Action :
            """[{"user_id":"9007199254740993","symbol":"SYMBOL","price":"424.8","entry_price":"428","diluted_cost_price":"428","upnl":"-0.032","position_qty":"0.01","position_value":"4.248"}]""".Replace("SYMBOL", symbol)));
        using var client = Client(handler);
        var position = Assert.Single((await client.CrossEx.GetSecurityPositionsAsync(symbol, market)).Data);
        Assert.Equal(9007199254740993, position.UserId);
        Assert.Equal(-0.032m, position.UnrealizedPnl);
        Assert.Equal(4.248m, position.PositionValue);
        Assert.Equal(symbol, position.Symbol);
        var query = handler.Requests[0].RequestUri;
        Assert.Equal("/api/v4/crossex/security_positions", query.AbsolutePath);
        Assert.Contains("exchange_type=" + wire, query.Query);
        Assert.Contains("symbol=" + symbol, query.Query);

        var order = new GateCrossExOrderRequest
        {
            Symbol = symbol, Side = GateCrossExOrderSide.Buy, Quantity = 0.01m, Price = 424.8m,
            TimeInForce = GateCrossExTimeInForce.GoodTillCancelled,
        };
        Assert.True((await client.CrossEx.PlaceOrderAsync(order)).Success);
        var body = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal(symbol, (string?)body["symbol"]);
        Assert.Equal("0.01", (string?)body["qty"]);
        Assert.Equal("424.8", (string?)body["price"]);
        Assert.Equal("GTC", (string?)body["time_in_force"]);
        Assert.Null(body["quote_qty"]);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.PlaceOrderAsync(order with { QuoteQuantity = 5 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.PlaceOrderAsync(order with { TimeInForce = GateCrossExTimeInForce.FillOrKill }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.GetAccountAsync(market));
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, AssertSignature);
    }

    [Theory]
    [InlineData("HYPERLIQUID_FUTURE_xyz:XYZ100_USDC")]
    [InlineData("ASTER_FUTURE_BTC_USDT")]
    [InlineData("LIGHTER_FUTURE_BTC_USDC")]
    public async Task Derivatives_preserve_full_symbols_and_disallow_fok(string symbol)
    {
        var handler = Handler(Action);
        using var client = Client(handler);
        var order = new GateCrossExOrderRequest { Symbol = symbol, Side = GateCrossExOrderSide.Buy, Price = 10, Quantity = 1 };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.PlaceOrderAsync(order with { TimeInForce = GateCrossExTimeInForce.FillOrKill }));
        Assert.True((await client.CrossEx.PlaceOrderAsync(order)).Success);
        Assert.Equal(symbol, (string?)JObject.Parse(Assert.Single(handler.Requests).Content)["symbol"]);
    }

    [Theory]
    [InlineData(GateCrossExTransferAccountType.CrossExFund, "CROSSEX_FUND", "USDC", "USDT")]
    [InlineData(GateCrossExTransferAccountType.CrossExAster, "CROSSEX_ASTER", "USDT", "USDC")]
    public async Task Special_transfers_use_spot_in_either_direction_only(GateCrossExTransferAccountType account,
        string wire, string coin, string wrong)
    {
        var handler = Handler("""{"tx_id":"10","text":""}""");
        using var client = Client(handler);
        const GateCrossExTransferAccountType spot = GateCrossExTransferAccountType.Spot;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.TransferAsync(wrong, 1, spot, account));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.TransferAsync(coin, 1, account, GateCrossExTransferAccountType.CrossExGate));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.TransferAsync(coin, 0, account, spot));
        Assert.Empty(handler.Requests);
        Assert.True((await client.CrossEx.TransferAsync(coin, 1, spot, account)).Success);
        Assert.True((await client.CrossEx.TransferAsync(coin, 1, account, spot)).Success);
        var incoming = JObject.Parse(handler.Requests[0].Content);
        var outgoing = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal(wire, (string?)incoming["to"]);
        Assert.Equal("SPOT", (string?)incoming["from"]);
        Assert.Equal(wire, (string?)outgoing["from"]);
        Assert.Equal("SPOT", (string?)outgoing["to"]);
        Assert.All(handler.Requests, AssertSignature);
    }

    [Fact]
    public async Task Amendments_allow_zero_as_a_sentinel_but_never_as_the_only_change()
    {
        var handler = Handler(Action);
        using var client = Client(handler);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.UpdateOrderAsync("ref"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.UpdateOrderAsync("ref", 0, 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.UpdateOrderAsync("ref", -1, 2));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.UpdateOrderAsync("../accounts", 1));
        Assert.Empty(handler.Requests);
        Assert.True((await client.CrossEx.UpdateOrderAsync("ref", 0.00m, 0.1234567890123456789m)).Success);
        Assert.True((await client.CrossEx.UpdateOrderAsync("ref", 1)).Success);
        var first = JObject.Parse(handler.Requests[0].Content);
        Assert.Equal("0", (string?)first["qty"]);
        Assert.Equal("0.1234567890123456789", (string?)first["price"]);
        Assert.Null(JObject.Parse(handler.Requests[1].Content)["price"]);
        Assert.All(handler.Requests, AssertSignature);
    }

    [Fact]
    public async Task Rebase_error_survives_without_automatic_retry()
    {
        var handler = new RecordingHttpMessageHandler(_ => Response("""{"label":"TRADE_REBASE_TASK_STARTED","message":"rebase"}""", HttpStatusCode.UnprocessableEntity));
        using var client = Client(handler);
        var result = await client.CrossEx.UpdateOrderAsync("ref", price: 10);
        Assert.False(result.Success);
        Assert.Equal("TRADE_REBASE_TASK_STARTED", result.Error!.Data);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, result.Response!.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Order_history_combines_both_ids_and_rebase_while_fills_keep_optional_fx()
    {
        var handler = new RecordingHttpMessageHandler(r => Response(r.RequestUri.AbsolutePath.EndsWith("history_orders")
            ? JsonFixture.Read("Docs/CrossEx/orders.success.json").Replace("COMMON", "REBASE")
            : """[{"order_id":"9007199254740993","fx_rate":"0.01234567890123456789"},{"order_id":"2"}]"""));
        using var client = Client(handler);
        var filter = new GateCrossExHistoryQueryRequest { OrderId = 9007199254740993, Text = "ref", Attributes = [GateCrossExOrderAttribute.Rebase] };
        Assert.Equal("REBASE", Assert.Single((await client.CrossEx.GetHistoricalOrdersAsync(filter)).Data).Attribute);
        var query = handler.Requests[0].RequestUri.Query;
        Assert.Contains("attributes=REBASE", query);
        Assert.Contains("text=ref", query);
        var trades = (await client.CrossEx.GetTradeHistoryAsync(filter with { Text = null, Attributes = null })).Data;
        Assert.Equal(filter.OrderId, trades[0].OrderId);
        Assert.Equal(0.01234567890123456789m, trades[0].FxRate);
        Assert.Null(trades[1].FxRate);
        Assert.All(handler.Requests, r => { Assert.Contains("order_id=9007199254740993", r.RequestUri.Query); AssertSignature(r); });
    }

    [Fact]
    public async Task Current_prediction_routes_are_all_signed_including_market_rules()
    {
        const string prefix = "/api/v4/crossex/";
        var responses = new Dictionary<(HttpMethod, string), string>
        {
            [(HttpMethod.Get, "prediction/rule/symbols")] = """[{"symbol":"POLYMARKET_123","yes_asset_id":"12345678901234567890123456","min_size":"5","tick_size":"0.01"}]""",
            [(HttpMethod.Get, "fund_accounts")] = """{"user_id":9007199254740993,"assets":[{"coin":"USDC","balance":"5","available_balance":"4.123456789012345678"}]}""",
            [(HttpMethod.Post, "prediction/orders")] = Action,
            [(HttpMethod.Delete, "prediction/orders/ref")] = Action,
            [(HttpMethod.Get, "prediction/orders/ref")] = """{"order_id":9007199254740993,"text":"ref","outcome":"YES","state":"OPEN"}""",
            [(HttpMethod.Get, "prediction/open_orders")] = """[{"order_id":9007199254740993,"price":"0.52"}]""",
            [(HttpMethod.Get, "prediction/positions")] = """[{"position_id":9223372036854775807,"upnl":"0.14","position_qty":"7"}]""",
            [(HttpMethod.Get, "prediction/history_orders")] = """[{"attribute":"PREDICTION_SETTLEMENT","executed_avg_price":"0.52"}]""",
            [(HttpMethod.Get, "prediction/history_trades")] = """[{"transaction_id":9007199254740993,"fee":"0.02","qty":"10"}]""",
            [(HttpMethod.Get, "prediction/history_positions")] = """[{"closed_type":"PARTIAL_CLOSED","closed_qty":"3"}]""",
            [(HttpMethod.Get, "fund_account_book")] = """[{"coin":"USDC","change":"-5.2","create_time":1797292800000}]""",
        };
        var handler = new RecordingHttpMessageHandler(r => Response(responses[(r.Method, r.RequestUri.AbsolutePath[prefix.Length..])]));
        using var client = Client(handler);
        var api = client.CrossEx;
        const string symbol = "POLYMARKET_123";
        var rules = Assert.Single((await api.GetPredictionSymbolsAsync([symbol, "POLYMARKET_124"])).Data);
        Assert.Equal("12345678901234567890123456", rules.YesAssetId);
        Assert.Equal(0.01m, rules.TickSize);
        Assert.Equal(4.123456789012345678m, Assert.Single((await api.GetFundAccountAsync()).Data.Assets).AvailableBalance);
        Assert.True((await api.PlacePredictionOrderAsync(Limit())).Success);
        Assert.True((await api.CancelPredictionOrderAsync("ref")).Success);
        Assert.Equal(9007199254740993, (await api.GetPredictionOrderAsync("ref")).Data.OrderId);
        Assert.Equal(0.52m, Assert.Single((await api.GetPredictionOpenOrdersAsync(symbol, "POLYMARKET")).Data).Price);
        Assert.Equal(long.MaxValue, Assert.Single((await api.GetPredictionPositionsAsync(symbol, "POLYMARKET")).Data).PositionId);
        var start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var range = new GateCrossExPredictionHistoryQueryRequest { Symbol = symbol, Page = 1, Limit = 25, From = start.ToLocalTime(), To = start.AddMilliseconds(123) };
        var order = range with { OrderId = 9007199254740993, Text = "ref", Attributes = ["COMMON", "PREDICTION_SETTLEMENT"] };
        Assert.Equal("PREDICTION_SETTLEMENT", Assert.Single((await api.GetPredictionHistoricalOrdersAsync(order)).Data).Attribute);
        Assert.Equal(order.OrderId, Assert.Single((await api.GetPredictionTradeHistoryAsync(range with { OrderId = order.OrderId })).Data).TransactionId);
        Assert.Equal(3m, Assert.Single((await api.GetPredictionHistoricalPositionsAsync(range)).Data).ClosedQuantity);
        var ledger = new GateCrossExAccountBookQueryRequest { Coin = "USDC", StatementType = "TRANSACTION", From = start, To = range.To, Page = 1, Limit = 25 };
        Assert.Equal(-5.2m, Assert.Single((await api.GetFundAccountBookAsync(ledger)).Data).Change);
        Assert.Equal(11, handler.Requests.Count);
        Assert.All(handler.Requests, r => { Assert.StartsWith(prefix, r.RequestUri.AbsolutePath); AssertSignature(r); });
        string Query(int index) => Uri.UnescapeDataString(handler.Requests[index].RequestUri.Query);
        Assert.Contains("symbols=POLYMARKET_123,POLYMARKET_124", Query(0));
        Assert.Contains("exchange_type=POLYMARKET", Query(5));
        Assert.Contains("symbol=POLYMARKET_123", Query(6));
        Assert.Contains("attributes=COMMON,PREDICTION_SETTLEMENT", Query(7));
        Assert.Contains("text=ref", Query(7));
        Assert.Contains("order_id=9007199254740993", Query(7));
        Assert.Contains("order_id=9007199254740993", Query(8));
        Assert.Contains("statement_type=TRANSACTION", Query(10));
        Assert.Contains("coin=USDC", Query(10));
        for (var i = 7; i <= 10; i++)
        {
            Assert.Contains("from=1735689600000", Query(i));
            Assert.Contains("to=1735689600123", Query(i));
            Assert.Contains("page=1", Query(i));
            Assert.Contains("limit=25", Query(i));
        }
    }

    private static GateCrossExPredictionOrderRequest Limit() => new()
    {
        Symbol = "POLYMARKET_123", Side = GateCrossExOrderSide.Buy, Outcome = GateCrossExPredictionOutcome.Yes,
        Type = GateCrossExOrderType.Limit, TimeInForce = GateCrossExTimeInForce.GoodTillCancelled, Quantity = 10, Price = 0.52m, Text = "ref",
    };

    [Theory]
    [InlineData(true, "IOC", "YES", "BUY")]
    [InlineData(false, "FOK", "NO", "SELL")]
    public async Task Prediction_market_buy_and_sell_use_distinct_units(bool buy, string tif, string outcome, string side)
    {
        var handler = Handler(Action);
        using var client = Client(handler);
        var order = Limit() with
        {
            Side = buy ? GateCrossExOrderSide.Buy : GateCrossExOrderSide.Sell,
            Outcome = buy ? GateCrossExPredictionOutcome.Yes : GateCrossExPredictionOutcome.No,
            TimeInForce = buy ? GateCrossExTimeInForce.ImmediateOrCancelled : GateCrossExTimeInForce.FillOrKill,
            Type = GateCrossExOrderType.Market, Price = null, Quantity = buy ? null : 0.01m,
            QuoteQuantity = buy ? 1.23m : null,
        };
        var saved = JsonConvert.DeserializeObject<GateCrossExPredictionOrderRequest>(JsonConvert.SerializeObject(order));
        Assert.True((await client.CrossEx.PlacePredictionOrderAsync(saved!)).Success);
        var request = Assert.Single(handler.Requests);
        var body = JObject.Parse(request.Content);
        Assert.Equal(tif, (string?)body["time_in_force"]);
        Assert.Equal(outcome, (string?)body["outcome"]);
        Assert.Equal(side, (string?)body["side"]);
        Assert.Equal("MARKET", (string?)body["type"]);
        Assert.Equal(buy ? "1.23" : "0.01", (string?)body[buy ? "quote_qty" : "qty"]);
        Assert.Null(body[buy ? "qty" : "quote_qty"]);
        Assert.Null(body["price"]);
        AssertSignature(request);
    }

    [Fact]
    public async Task Prediction_validation_blocks_ambiguous_writes_before_http()
    {
        var handler = Handler(Action);
        using var client = Client(handler);
        var api = client.CrossEx;
        var limit = Limit();
        var market = limit with { Type = GateCrossExOrderType.Market, Quantity = null, Price = null, TimeInForce = GateCrossExTimeInForce.ImmediateOrCancelled };
        foreach (var order in new[]
        {
            limit with { Quantity = 0 }, limit with { Quantity = 1000001 }, limit with { Quantity = null },
            limit with { QuoteQuantity = 1 }, limit with { Price = 0 }, limit with { Price = 1 },
            limit with { TimeInForce = GateCrossExTimeInForce.ImmediateOrCancelled }, limit with { Outcome = default },
            limit with { Side = default }, limit with { Text = "bad id" }, limit with { Text = new string('A', 65) },
            market with { QuoteQuantity = 0.099m }, market with { QuoteQuantity = 1000001 },
            market with { QuoteQuantity = 1, Price = 0.5m }, market with { QuoteQuantity = 1, Quantity = 1 },
            market with { QuoteQuantity = 1, TimeInForce = GateCrossExTimeInForce.GoodTillCancelled },
            market with { Side = GateCrossExOrderSide.Sell, QuoteQuantity = 1 },
        }) await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlacePredictionOrderAsync(order));
        foreach (var bad in new[] { "", "..", "a/b", "x?y", "123#x", "a%2fb", "x\ny" })
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CancelPredictionOrderAsync(bad));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionOrderAsync(bad));
        }
        var history = new GateCrossExPredictionHistoryQueryRequest();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionTradeHistoryAsync(history with { Page = 0 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionTradeHistoryAsync(history with { Text = "ref" }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionHistoricalPositionsAsync(history with { OrderId = 123 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionHistoricalOrdersAsync(history with { Attributes = ["REBASE"] }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetPredictionHistoricalOrdersAsync(history with { To = DateTime.UnixEpoch }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFundAccountBookAsync(new() { From = new DateTime(2026, 2, 1), To = new DateTime(2026, 1, 1) }));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Rest_order_snapshots_must_be_complete_but_socket_models_can_be_partial()
    {
        var order = (JObject)JsonFixture.Parse("Docs/CrossEx/order.success.json");
        order.Remove("executed_qty");
        Assert.Null(order.ToObject<GateCrossExOrder>()!.ExecutedQuantity);
        using var single = Client(Handler(order.ToString()));
        Assert.False((await single.CrossEx.GetOrderAsync("123")).Success);
        using var list = Client(Handler(new JArray(order).ToString()));
        Assert.False((await list.CrossEx.GetHistoricalOrdersAsync(new())).Success);
        Assert.False((await list.CrossEx.GetOpenOrdersAsync(new GateCrossExOpenOrdersQueryRequest())).Success);
    }

    [Fact]
    public async Task Transfer_filters_and_fees_keep_unavailable_receipts_distinct_from_zero()
    {
        var history = JsonFixture.Parse("Docs/CrossEx/transfer_history.success.json");
        history[0]!["status"] = "PENDING";
        history[0]!["actual_receive"] = "";
        var handler = new RecordingHttpMessageHandler(r => Response(r.RequestUri.AbsolutePath.EndsWith("/coin")
            ? """[{"coin":"USDT","min_trans_amount":"0.00000001","est_fee":"0.10000000000000000001","precision":8,"is_disabled":0}]"""
            : history.ToString()));
        using var client = Client(handler);
        var query = new GateCrossExTransferHistoryQueryRequest { Status = GateCrossExTransferStatus.Pending };
        var record = Assert.Single((await client.CrossEx.GetTransferHistoryAsync(query)).Data);
        Assert.Null(record.ActualReceive);
        Assert.Contains("status=PENDING", handler.Requests[0].RequestUri.Query);
        AssertSignature(handler.Requests[0]);
        var coin = Assert.Single((await client.CrossEx.GetTransferCoinsAsync("USDT")).Data);
        Assert.Equal(0.00000001m, coin.MinimumTransferAmount);
        Assert.Equal(0.10000000000000000001m, coin.EstimatedFee);
        Assert.DoesNotContain("SIGN", handler.Requests[1].Headers.Keys);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.CrossEx.GetTransferHistoryAsync(query with { Limit = 1001 }));
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Account_price_and_position_specific_risk_tiers_preserve_decimal_values()
    {
        var account = JsonFixture.Parse("Docs/CrossEx/account.success.json");
        account["assets"]![0]!["price"] = "1.00000000000000000001";
        var handler = new RecordingHttpMessageHandler(r => Response(r.RequestUri.AbsolutePath.EndsWith("/accounts")
            ? account.ToString()
            : """
            [{"isolated_margin":"5.12","margin_mode":"ISOLATED","liq_price":"21.97","risk_limits":[
                {"symbol":"ASTER_FUTURE_BTC_USDT","tiers":[{"tier":1,"min_risk_limit_value":"0","max_risk_limit_value":"100",
                "quick_cal_amount":"1","leverage_max":"12.5","maintenance_rate":"0.004"}]}]},
             {"risk_limits":[]},{"symbol":"ASTER_FUTURE_BTC_USDT"}]
            """));
        using var client = Client(handler);
        var result = await client.CrossEx.GetAccountAsync(GateCrossExExchangeType.Aster);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(1.00000000000000000001m, result.Data.Assets[0].Price);
        var positions = (await client.CrossEx.GetPositionsAsync(exchangeType: GateCrossExExchangeType.Aster)).Data;
        Assert.Equal(5.12m, positions[0].IsolatedMargin);
        Assert.Equal(21.97m, positions[0].LiquidationPrice);
        Assert.Equal("ISOLATED", positions[0].MarginMode);
        var tier = Assert.Single(Assert.Single(positions[0].RiskLimits).Tiers);
        Assert.Equal(12.5m, tier.MaximumLeverage);
        Assert.Equal(0.004m, tier.MaintenanceRate);
        Assert.Empty(positions[1].RiskLimits);
        Assert.Null(positions[2].RiskLimits);
        Assert.All(handler.Requests, r => { AssertSignature(r); Assert.Contains("exchange_type=ASTER", r.RequestUri.Query); });
    }

    [Theory]
    [InlineData("""[{"risk_limits":[null]}]""")]
    [InlineData("""[{"risk_limits":[{"symbol":"X","tiers":[null]}]}]""")]
    [InlineData("""[{"risk_limits":[{"symbol":"X","tiers":[{"tier":1}]}]}]""")]
    public async Task Invalid_risk_tiers_do_not_turn_into_zero_margins(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.CrossEx.GetPositionsAsync()).Success);
    }

    [Theory]
    [InlineData("SECURITY_DIVIDEND")]
    [InlineData("SECURITY_CORPORATE_ACTION")]
    public async Task Securities_ledger_preserves_event_type_and_amount(string type)
    {
        var handler = Handler(JsonFixture.Read("Docs/CrossEx/account_book.success.json").Replace("FUNDING_FEE", type));
        using var client = Client(handler);
        var row = Assert.Single((await client.CrossEx.GetAccountBookAsync(new() { StatementType = type })).Data);
        Assert.Equal(type, row.StatementType);
        Assert.Equal(-0.002m, row.Change);
        var request = Assert.Single(handler.Requests);
        Assert.Contains("statement_type=" + type, request.RequestUri.Query);
        AssertSignature(request);
    }

    [Theory]
    [InlineData("""{"Quantity":"0.015","Price":"12.0001"}""")]
    [InlineData("""{"qty":"0.015","price":"12.0001"}""")]
    public void Saved_amendments_preserve_legacy_quantity_and_write_the_wire_names(string json)
    {
        var request = JsonConvert.DeserializeObject<GateCrossExOrderUpdateRequest>(json);
        Assert.Equal(0.015m, request!.Quantity);
        Assert.Equal(12.0001m, request.Price);
        var saved = JObject.FromObject(request);
        Assert.Equal("0.015", (string?)saved["qty"]);
        Assert.Equal("12.0001", (string?)saved["price"]);
        Assert.Null(saved["Quantity"]);
    }

    [Fact]
    public void Transfer_receipts_reject_rounding_and_distinguish_zero_from_missing()
    {
        var record = JsonFixture.Parse("Docs/CrossEx/transfer_history.success.json")[0]!;
        record["actual_receive"] = "0";
        Assert.Equal(0m, record.ToObject<GateCrossExTransferRecord>()!.ActualReceive);
        record["actual_receive"] = null;
        Assert.Null(record.ToObject<GateCrossExTransferRecord>()!.ActualReceive);
        record["actual_receive"] = "0.00000000000000000000000000001";
        Assert.ThrowsAny<JsonException>(() => record.ToObject<GateCrossExTransferRecord>());
    }

    [Fact]
    public async Task Listing_markets_are_not_valid_futures_account_mode_targets()
    {
        var handler = new RecordingHttpMessageHandler(_ => Response("""{"position_mode":"SINGLE","exchange_type":"ASTER"}""", HttpStatusCode.Accepted));
        using var client = Client(handler);
        var api = client.CrossEx;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateAccountAsync());
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateAccountAsync(accountMode: (GateCrossExAccountMode)99));
        foreach (var market in new[] { GateCrossExExchangeType.US, GateCrossExExchangeType.HK, GateCrossExExchangeType.KR, GateCrossExExchangeType.JP })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateAccountAsync(GateCrossExPositionMode.Single, exchangeType: market));
        Assert.Empty(handler.Requests);
        var result = await api.UpdateAccountAsync(GateCrossExPositionMode.Single, exchangeType: GateCrossExExchangeType.Aster);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal("ASTER", result.Data.ExchangeType);
        var request = Assert.Single(handler.Requests);
        AssertSignature(request);
        var body = JObject.Parse(request.Content);
        Assert.Equal("ASTER", (string?)body["exchange_type"]);
        Assert.Equal("SINGLE", (string?)body["position_mode"]);
        Assert.Null(body["account_mode"]);
    }

    private static void AssertSignature(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var bodyHash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(request.Content))).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{Uri.UnescapeDataString(request.RequestUri.Query.TrimStart('?'))}\n{bodyHash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AmbiguousWriteAcknowledgement_IsNotSuccess(bool raw)
    {
        var handler = Handler("""{"order_id":"12","order_id":"13","text":"ref"}""");
        using var client = Client(handler, raw);
        var result = await client.CrossEx.PlacePredictionOrderAsync(Limit());
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Single(handler.Requests);
    }
}

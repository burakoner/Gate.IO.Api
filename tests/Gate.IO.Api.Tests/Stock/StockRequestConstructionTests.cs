using ApiSharp.Models;
using System.Security.Cryptography;
using System.Text;
using Gate.IO.Api.Stock;
using Gate.IO.Api.Tests.Infrastructure;

namespace Gate.IO.Api.Tests.Stock;

[Trait("Category", TestCategories.Unit)]
public class StockRequestConstructionTests
{
    [Fact]
    public async Task Public_stock_market_requests_target_documented_routes_and_include_gateway_timestamp()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/symbols.success.json"),
            JsonFixture.Read("Docs/Stock/symbol_details.success.json"),
            JsonFixture.Read("Docs/Stock/orderbook.success.json"),
            JsonFixture.Read("Docs/Stock/fee_rates.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateClient(handler);

        var symbols = await client.Stock.GetSymbolsAsync(new GateStockSymbolQueryRequest
        {
            Symbols = [" AAPL ", "MSFT"],
            Exchange = GateStockExchange.UnitedStates,
            IncludeLocalizedDescriptions = true,
            Page = 2,
            PageSize = 50,
        });
        var details = await client.Stock.GetSymbolDetailsAsync(new GateStockSymbolDetailsQueryRequest
        {
            Symbols = ["AAPL"],
            Exchange = GateStockExchange.UnitedStates,
            Page = 1,
            PageSize = 10,
        });
        var orderBook = await client.Stock.GetOrderBookAsync("AAPL");
        var fees = await client.Stock.GetFeeRatesAsync();

        Assert.True(symbols.Success, symbols.Error?.ToString());
        Assert.True(details.Success, details.Error?.ToString());
        Assert.True(orderBook.Success, orderBook.Error?.ToString());
        Assert.True(fees.Success, fees.Error?.ToString());
        Assert.Equal(4, handler.Requests.Count);

        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/symbols", signed: false);
        var symbolsQuery = ParseQuery(handler.Requests[0].RequestUri);
        Assert.Equal("AAPL,MSFT", symbolsQuery["symbols"]);
        Assert.Equal("us", symbolsQuery["exchange"]);
        Assert.Equal("true", symbolsQuery["with_desc_i18n"]);
        Assert.Equal("2", symbolsQuery["page"]);
        Assert.Equal("50", symbolsQuery["page_size"]);

        AssertRequest(handler.Requests[1], HttpMethod.Get, "/api/v4/stock/symbols/detail", signed: false);
        Assert.Equal("AAPL", ParseQuery(handler.Requests[1].RequestUri)["symbols"]);
        AssertRequest(handler.Requests[2], HttpMethod.Get, "/api/v4/stock/market/AAPL/orderbook", signed: false);
        AssertRequest(handler.Requests[3], HttpMethod.Get, "/api/v4/stock/fee-rate", signed: false);
    }

    [Fact]
    public async Task Signed_stock_asset_request_serializes_pnl_filters()
    {
        var handler = FixtureHandler("Docs/Stock/assets.success.json");
        var client = CreateSignedClient(handler);

        var result = await client.Stock.GetAssetsAsync(GateStockPnlCalculationType.DilutedCost, GateStockPnlPriceType.ExtendedHours);

        Assert.True(result.Success, result.Error?.ToString());
        var request = Assert.Single(handler.Requests);
        AssertRequest(request, HttpMethod.Get, "/api/v4/stock/users/assets", signed: true);
        var query = ParseQuery(request.RequestUri);
        Assert.Equal("2", query["pnl_calc_type"]);
        Assert.Equal("2", query["pnl_calc_price"]);
    }

    [Fact]
    public async Task Signed_stock_order_collection_requests_match_current_contract()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/orders.success.json"),
            JsonFixture.Read("Docs/Stock/order_id.success.json"),
            JsonFixture.Read("Docs/Stock/empty.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateSignedClient(handler);

        var orders = await client.Stock.GetOrdersAsync("AAPL");
        var created = await client.Stock.PlaceOrderAsync(new GateStockOrderRequest
        {
            Volume = 10m,
            Symbol = "AAPL",
            Side = GateStockOrderSide.Buy,
            PriceType = GateStockOrderPriceType.Limit,
            TradingSession = GateStockTradingSession.All,
            TimeInForce = GateStockTimeInForce.Day,
            Price = 200.12m,
            ClientOrderId = "client-202607070001",
        });
        var cancelled = await client.Stock.CancelAllOrdersAsync();

        Assert.True(orders.Success, orders.Error?.ToString());
        Assert.True(created.Success, created.Error?.ToString());
        Assert.True(cancelled.Success, cancelled.Error?.ToString());
        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/orders", signed: true);
        Assert.Equal("AAPL", ParseQuery(handler.Requests[0].RequestUri)["symbol"]);
        AssertRequest(handler.Requests[1], HttpMethod.Post, "/api/v4/stock/orders", signed: true);
        var body = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal("10", body["volume"]!.ToString());
        Assert.Equal(JTokenType.String, body["volume"]!.Type);
        Assert.Equal("AAPL", body["symbol"]!.ToString());
        Assert.Equal(2, body["side"]!.Value<int>());
        Assert.Equal("limit", body["price_type"]!.ToString());
        Assert.Equal("all", body["trading_session"]!.ToString());
        Assert.Equal("day", body["time_in_force"]!.ToString());
        Assert.Equal("200.12", body["price"]!.ToString());
        Assert.Equal(JTokenType.String, body["price"]!.Type);
        Assert.Equal("client-202607070001", body["client_order_id"]!.ToString());
        AssertRequest(handler.Requests[2], HttpMethod.Delete, "/api/v4/stock/orders", signed: true);
    }

    [Fact]
    public async Task Signed_stock_order_resource_requests_serialize_filters_and_body()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/order_history.success.json"),
            JsonFixture.Read("Docs/Stock/order_update.success.json"),
            JsonFixture.Read("Docs/Stock/empty.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateSignedClient(handler);

        var history = await client.Stock.GetOrderHistoryAsync(new GateStockOrderHistoryQueryRequest
        {
            Symbol = "AAPL",
            OrderIds = [123456, 123457],
            BeginTime = DateTimeOffset.FromUnixTimeSeconds(1769378400).UtcDateTime,
            EndTime = DateTimeOffset.FromUnixTimeSeconds(1769378500).UtcDateTime,
            Side = GateStockOrderSide.Buy,
            Page = 1,
            PageSize = 20,
        });
        var updated = await client.Stock.UpdateOrderAsync(123456, new GateStockOrderUpdateRequest { Volume = 8m, Price = 201.23m });
        var cancelled = await client.Stock.CancelOrderAsync(123456);

        Assert.True(history.Success, history.Error?.ToString());
        Assert.True(updated.Success, updated.Error?.ToString());
        Assert.True(cancelled.Success, cancelled.Error?.ToString());
        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/orders/history", signed: true);
        var query = ParseQuery(handler.Requests[0].RequestUri);
        Assert.Equal("123456,123457", query["order_ids"]);
        Assert.Equal("1769378400", query["begin_time"]);
        Assert.Equal("1769378500", query["end_time"]);
        Assert.Equal("2", query["side"]);
        Assert.Equal("20", query["page_size"]);
        AssertRequest(handler.Requests[1], HttpMethod.Put, "/api/v4/stock/orders/123456", signed: true);
        var body = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal("8", body["volume"]!.ToString());
        Assert.Equal("201.23", body["price"]!.ToString());
        AssertRequest(handler.Requests[2], HttpMethod.Delete, "/api/v4/stock/orders/123456", signed: true);
    }

    [Fact]
    public async Task Signed_stock_position_requests_match_current_contract()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/positions.success.json"),
            JsonFixture.Read("Docs/Stock/position_close.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateSignedClient(handler);

        var positions = await client.Stock.GetPositionsAsync(new GateStockPositionQueryRequest
        {
            PnlCalculationType = GateStockPnlCalculationType.AverageCost,
            PnlPriceType = GateStockPnlPriceType.Intraday,
            Symbol = "AAPL",
            Exchange = GateStockExchange.UnitedStates,
        });
        var close = await client.Stock.ClosePositionAsync(new GateStockClosePositionRequest
        {
            Symbol = "AAPL",
            CloseType = GateStockPositionCloseType.Partial,
            CloseVolume = 2m,
        });

        Assert.True(positions.Success, positions.Error?.ToString());
        Assert.True(close.Success, close.Error?.ToString());
        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/positions", signed: true);
        var query = ParseQuery(handler.Requests[0].RequestUri);
        Assert.Equal("1", query["pnl_calc_type"]);
        Assert.Equal("1", query["pnl_calc_price"]);
        Assert.Equal("AAPL", query["symbol"]);
        Assert.Equal("us", query["exchange"]);
        AssertRequest(handler.Requests[1], HttpMethod.Post, "/api/v4/stock/positions/close", signed: true);
        var body = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal("AAPL", body["symbol"]!.ToString());
        Assert.Equal("2", body["close_volume"]!.ToString());
        Assert.Equal(1, body["close_type"]!.Value<int>());
    }

    [Fact]
    public async Task Signed_stock_transaction_requests_apply_reference_precedence_and_serialize_transfer()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/transactions.success.json"),
            JsonFixture.Read("Docs/Stock/empty.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateSignedClient(handler);

        var transactions = await client.Stock.GetTransactionsAsync(new GateStockTransactionQueryRequest
        {
            ReferenceId = "transfer-202607070001",
            BeginTime = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Type = GateStockTransactionType.Deposit,
            Page = 0,
            PageSize = 501,
        });
        var transfer = await client.Stock.CreateTransactionAsync(new GateStockTransferRequest
        {
            Asset = "usdt",
            Change = 100m,
            Type = GateStockTransferType.Deposit,
            ReferenceId = "transfer-202607070001",
        });

        Assert.True(transactions.Success, transactions.Error?.ToString());
        Assert.True(transfer.Success, transfer.Error?.ToString());
        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/transactions", signed: true);
        var query = ParseQuery(handler.Requests[0].RequestUri);
        Assert.Single(query);
        Assert.Equal("transfer-202607070001", query["ref_id"]);
        AssertRequest(handler.Requests[1], HttpMethod.Post, "/api/v4/stock/transactions", signed: true);
        var body = JObject.Parse(handler.Requests[1].Content);
        Assert.Equal("USDT", body["asset"]!.ToString());
        Assert.Equal("100", body["change"]!.ToString());
        Assert.Equal("deposit", body["type"]!.ToString());
        Assert.Equal("transfer-202607070001", body["ref_id"]!.ToString());
    }

    [Fact]
    public async Task Stock_exchange_request_is_signed_to_match_current_production_gateway()
    {
        var handler = FixtureHandler("Docs/Stock/exchanges.success.json");
        var client = CreateSignedClient(handler);

        var result = await client.Stock.GetExchangesAsync();

        Assert.True(result.Success, result.Error?.ToString());
        AssertRequest(Assert.Single(handler.Requests), HttpMethod.Get, "/api/v4/stock/exchanges", signed: true);
    }

    [Fact]
    public async Task Stock_order_validation_rejects_unsafe_or_unsupported_combinations_before_io()
    {
        var handler = FixtureHandler("Docs/Stock/order_id.success.json");
        var client = CreateSignedClient(handler);

        await Assert.ThrowsAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync(new GateStockOrderRequest
        {
            Symbol = "AAPL",
            Volume = 1,
            Side = GateStockOrderSide.Buy,
            PriceType = GateStockOrderPriceType.Limit,
            TradingSession = GateStockTradingSession.Regular,
            Price = 200m,
        }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync(new GateStockOrderRequest
        {
            Symbol = "AAPL",
            Volume = 1,
            Side = GateStockOrderSide.Buy,
            PriceType = GateStockOrderPriceType.Market,
            TradingSession = GateStockTradingSession.All,
        }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Stock.PlaceOrderAsync(new GateStockOrderRequest
        {
            Symbol = "AAPL",
            Volume = 1,
            Side = GateStockOrderSide.Buy,
            PriceType = GateStockOrderPriceType.Market,
            TradingSession = GateStockTradingSession.Regular,
            TimeInForce = (GateStockTimeInForce)int.MaxValue,
        }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Stock.ClosePositionAsync(new GateStockClosePositionRequest
        {
            Symbol = "AAPL",
            CloseType = GateStockPositionCloseType.Partial,
        }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Stock.GetOrderHistoryAsync(new GateStockOrderHistoryQueryRequest
        {
            BeginTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            EndTime = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc),
        }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stock_lead_trading_context_is_captured_at_construction_and_excludes_both_transaction_operations(bool enabled)
    {
        var responses = new Queue<string>(new[]
        {
            "assets", "symbols", "symbol_details", "orderbook", "orders", "order_id", "empty", "order_history",
            "order_update", "empty", "positions", "position_close", "transactions", "empty", "exchanges", "fee_rates",
        }.Select(name => JsonFixture.Read($"Docs/Stock/{name}.success.json")));
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var options = new GateRestApiClientOptions { HttpClient = new HttpClient(handler), StockLeadTrading = enabled };
        var client = new GateRestApiClient(options);
        client.SetApiCredentials("key", "secret");
        options.StockLeadTrading = !enabled;

        async Task Verify<T>(Task<RestCallResult<T>> operation, HttpMethod method, string endpoint, bool signed = true, bool leadEligible = true)
        {
            var result = await operation;
            Assert.True(result.Success, result.Error?.ToString());
            AssertRequest(handler.Requests.Last(), method, $"/api/v4/stock/{endpoint}", signed, enabled && leadEligible);
        }

        await Verify(client.Stock.GetAssetsAsync(), HttpMethod.Get, "users/assets");
        await Verify(client.Stock.GetSymbolsAsync(), HttpMethod.Get, "symbols", signed: false);
        await Verify(client.Stock.GetSymbolDetailsAsync(), HttpMethod.Get, "symbols/detail", signed: false);
        await Verify(client.Stock.GetOrderBookAsync("AAPL"), HttpMethod.Get, "market/AAPL/orderbook", signed: false);
        await Verify(client.Stock.GetOrdersAsync(), HttpMethod.Get, "orders");
        await Verify(client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Buy, 1m, GateStockOrderPriceType.Limit, GateStockTradingSession.All, 200m), HttpMethod.Post, "orders");
        await Verify(client.Stock.CancelAllOrdersAsync(), HttpMethod.Delete, "orders");
        await Verify(client.Stock.GetOrderHistoryAsync(), HttpMethod.Get, "orders/history");
        await Verify(client.Stock.UpdateOrderAsync(123456, 1m, 200m), HttpMethod.Put, "orders/123456");
        await Verify(client.Stock.CancelOrderAsync(123456), HttpMethod.Delete, "orders/123456");
        await Verify(client.Stock.GetPositionsAsync(), HttpMethod.Get, "positions");
        await Verify(client.Stock.ClosePositionAsync(new GateStockClosePositionRequest { Symbol = "AAPL", CloseType = GateStockPositionCloseType.All }), HttpMethod.Post, "positions/close");
        await Verify(client.Stock.GetTransactionsAsync(), HttpMethod.Get, "transactions", leadEligible: false);
        await Verify(client.Stock.CreateTransactionAsync(new GateStockTransferRequest { Asset = "USDT", Change = 100m, ReferenceId = "transfer-1", Type = GateStockTransferType.Deposit }), HttpMethod.Post, "transactions", leadEligible: false);
        await Verify(client.Stock.GetExchangesAsync(), HttpMethod.Get, "exchanges");
        await Verify(client.Stock.GetFeeRatesAsync(), HttpMethod.Get, "fee-rate", signed: false);
        Assert.Equal(16, handler.Requests.Count);
        Assert.Empty(responses);
    }

    [Fact]
    public async Task Stock_lead_header_does_not_leak_to_other_clients_or_modules_using_the_same_http_client()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/assets.success.json"),
            "[]",
            JsonFixture.Read("Docs/TradFi/categories.success.json"),
            JsonFixture.Read("Docs/Stock/assets.success.json"),
            JsonFixture.Read("Docs/Stock/assets.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var httpClient = new HttpClient(handler);
        var leadClient = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = httpClient, StockLeadTrading = true });
        var personalClient = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = httpClient });
        leadClient.SetApiCredentials("key", "secret");
        personalClient.SetApiCredentials("key", "secret");

        Assert.True((await leadClient.Stock.GetAssetsAsync()).Success);
        Assert.True((await leadClient.Spot.GetCurrenciesAsync()).Success);
        Assert.True((await leadClient.TradFi.GetSymbolCategoriesAsync()).Success);
        Assert.True((await personalClient.Stock.GetAssetsAsync()).Success);
        Assert.True((await leadClient.Stock.GetAssetsAsync()).Success);

        Assert.Equal(5, handler.Requests.Count);
        Assert.Equal("stock_copy", Assert.Single(handler.Requests[0].Headers["x-gate-trader-copy-type"]));
        foreach (var request in handler.Requests.Skip(1).Take(3))
            Assert.DoesNotContain("x-gate-trader-copy-type", request.Headers.Keys);
        Assert.Equal("stock_copy", Assert.Single(handler.Requests[4].Headers["x-gate-trader-copy-type"]));
        Assert.False(httpClient.DefaultRequestHeaders.Contains("x-gate-trader-copy-type"));
    }

    [Fact]
    public async Task Japanese_exchange_filter_is_serialized_on_all_three_supported_queries()
    {
        var responses = new Queue<string>([
            JsonFixture.Read("Docs/Stock/symbols.success.json"),
            JsonFixture.Read("Docs/Stock/symbol_details.success.json"),
            JsonFixture.Read("Docs/Stock/positions.success.json"),
        ]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(responses.Dequeue()));
        var client = CreateSignedClient(handler);

        Assert.True((await client.Stock.GetSymbolsAsync(new GateStockSymbolQueryRequest { Exchange = GateStockExchange.Japan })).Success);
        Assert.True((await client.Stock.GetSymbolDetailsAsync(new GateStockSymbolDetailsQueryRequest { Exchange = GateStockExchange.Japan })).Success);
        Assert.True((await client.Stock.GetPositionsAsync(new GateStockPositionQueryRequest { Exchange = GateStockExchange.Japan })).Success);

        Assert.Equal(3, handler.Requests.Count);
        Assert.All(handler.Requests, request => Assert.Equal("jp", Assert.Single(ParseQuery(request.RequestUri)).Value));
    }

    [Theory]
    [InlineData(GateStockOrderSide.Buy)]
    [InlineData(GateStockOrderSide.Sell)]
    public async Task Stock_market_orders_use_regular_session_and_omit_optional_price_and_client_id(GateStockOrderSide side)
    {
        var handler = FixtureHandler("Docs/Stock/order_id.success.json");
        var client = CreateSignedClient(handler);

        var result = await client.Stock.PlaceOrderAsync("AAPL", side, 1.25m, GateStockOrderPriceType.Market, GateStockTradingSession.Regular);

        Assert.True(result.Success, result.Error?.ToString());
        var request = Assert.Single(handler.Requests);
        AssertRequest(request, HttpMethod.Post, "/api/v4/stock/orders", signed: true);
        Assert.Empty(request.RequestUri.Query);
        var body = JObject.Parse(request.Content);
        Assert.Equal(6, body.Count);
        Assert.Equal(JTokenType.String, body["volume"]!.Type);
        Assert.Equal("1.25", body["volume"]!.ToString());
        Assert.Equal((int)side, body["side"]!.Value<int>());
        Assert.Equal("market", body["price_type"]!.ToString());
        Assert.Equal("regular", body["trading_session"]!.ToString());
        Assert.Equal("day", body["time_in_force"]!.ToString());
        Assert.Null(body["price"]);
        Assert.Null(body["client_order_id"]);
    }

    [Fact]
    public async Task Documented_stock_error_is_not_reported_as_a_successful_cancellation()
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{\"label\":\"INVALID_ARGUMENT\",\"message\":\"invalid argument\",\"data\":null,\"timestamp\":1783411200000}", Encoding.UTF8, "application/json"),
        });
        var client = CreateSignedClient(handler);

        var result = await client.Stock.CancelOrderAsync(123456);

        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.Error);
        Assert.Equal("invalid argument", result.Error.Message);
        Assert.Contains("INVALID_ARGUMENT", result.Error.ToString());
        AssertRequest(Assert.Single(handler.Requests), HttpMethod.Delete, "/api/v4/stock/orders/123456", signed: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Overnight_is_a_response_status_on_all_four_routes(bool raw)
    {
        var handler = new RecordingHttpMessageHandler(request =>
        {
            var name = request.RequestUri!.AbsolutePath.Split('/').Last();
            var fixture = JsonFixture.Parse($"Docs/Stock/{(name == "detail" ? "symbol_details" : name)}.success.json");
            var row = (JObject)fixture["data"]!["list"]![0]!;
            row["trade_status"] = "night_market";
            if (name == "detail") row["status"] = "open"; // Historical example, not the session field.
            if (name == "positions") row["extended_last_price"] = null;
            return JsonResponse(fixture.ToString(Formatting.None));
        });
        using var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        var symbols = await client.Stock.GetSymbolsAsync();
        var details = await client.Stock.GetSymbolDetailsAsync();
        var orders = await client.Stock.GetOrdersAsync();
        var positions = await client.Stock.GetPositionsAsync();
        Assert.True(symbols.Success, symbols.Error?.ToString());
        Assert.True(details.Success, details.Error?.ToString());
        Assert.True(orders.Success, orders.Error?.ToString());
        Assert.True(positions.Success, positions.Error?.ToString());
        Assert.Equal(GateStockTradingStatus.NightMarket, Assert.Single(symbols.Data.List).TradingStatus);
        var detail = Assert.Single(details.Data.List);
        Assert.Equal(GateStockTradingStatus.NightMarket, detail.TradingStatus);
        Assert.Equal("open", detail.Status);
        var order = Assert.Single(orders.Data);
        Assert.Equal(GateStockTradingStatus.NightMarket, order.TradingStatus);
        Assert.Equal(GateStockTradeMode.Unknown, order.TradeMode);
        var position = Assert.Single(positions.Data);
        Assert.Equal(GateStockTradingStatus.NightMarket, position.TradingStatus);
        Assert.Null(position.ExtendedLastPrice);
        Assert.Equal(4, handler.Requests.Count);
        AssertRequest(handler.Requests[0], HttpMethod.Get, "/api/v4/stock/symbols", false);
        AssertRequest(handler.Requests[1], HttpMethod.Get, "/api/v4/stock/symbols/detail", false);
        AssertRequest(handler.Requests[2], HttpMethod.Get, "/api/v4/stock/orders", true);
        AssertRequest(handler.Requests[3], HttpMethod.Get, "/api/v4/stock/positions", true);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("ç")]
    [InlineData("🚀")]
    public async Task Both_overloads_count_client_ids_as_unicode_characters(string unit)
    {
        var handler = FixtureHandler("Docs/Stock/order_id.success.json");
        using var client = CreateSignedClient(handler);
        var id = string.Concat(Enumerable.Repeat(unit, 30));
        var order = new GateStockOrderRequest
        {
            Symbol = "AAPL", Volume = 1.25m, Side = GateStockOrderSide.Buy, PriceType = GateStockOrderPriceType.Limit,
            Price = 200.12m, TradingSession = GateStockTradingSession.All, ClientOrderId = id,
        };
        Assert.True((await client.Stock.PlaceOrderAsync(order)).Success);
        Assert.True((await client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Sell, 1m,
            GateStockOrderPriceType.Market, GateStockTradingSession.Regular, clientOrderId: id)).Success);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync(order with { ClientOrderId = id + unit }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Sell,
            1m, GateStockOrderPriceType.Market, GateStockTradingSession.Regular, clientOrderId: id + unit));
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, wire =>
        {
            AssertRequest(wire, HttpMethod.Post, "/api/v4/stock/orders", true);
            Assert.Equal(id, (string?)JObject.Parse(wire.Content)["client_order_id"]);
        });
    }

    [Fact]
    public async Task Invalid_client_ids_and_priced_market_orders_fail_before_io()
    {
        var handler = FixtureHandler("Docs/Stock/order_id.success.json");
        using var client = CreateSignedClient(handler);
        var order = new GateStockOrderRequest
        {
            Symbol = "AAPL", Side = GateStockOrderSide.Buy, Volume = 1m,
            PriceType = GateStockOrderPriceType.Market, TradingSession = GateStockTradingSession.Regular,
        };
        foreach (var id in new[] { " id", "id ", "\tid", "id\u00a0", "id\ud800", "\udc00x", "\ud800x" })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync(order with { ClientOrderId = id }));
        foreach (var price in new[] { 0m, 1m, -1m })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.PlaceOrderAsync(order with { Price = price }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a b")]
    public async Task Blank_client_ids_are_omitted_and_internal_spaces_preserved(string? id)
    {
        var handler = FixtureHandler("Docs/Stock/order_id.success.json");
        using var client = CreateSignedClient(handler);
        var result = await client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Buy, 0.000000000000000000001m,
            GateStockOrderPriceType.Limit, GateStockTradingSession.All, 10.0000000000000000000000001m, id);
        Assert.True(result.Success, result.Error?.ToString());
        var wire = Assert.Single(handler.Requests);
        AssertRequest(wire, HttpMethod.Post, "/api/v4/stock/orders", true);
        var body = JObject.Parse(wire.Content);
        Assert.Equal("0.000000000000000000001", (string?)body["volume"]);
        Assert.Equal("10.0000000000000000000000001", (string?)body["price"]);
        if (string.IsNullOrWhiteSpace(id)) Assert.Null(body["client_order_id"]);
        else Assert.Equal(id, (string?)body["client_order_id"]);
    }

    [Theory]
    [InlineData("""{"data":{"id":""}}""")]
    [InlineData("""{"data":{"id":"  "}}""")]
    [InlineData("""{"data":{"id":123}}""")]
    [InlineData("""{"data":{"id":"A","id":"B"}}""")]
    [InlineData("""{"data":{"id":"A","Id":"B"}}""")]
    [InlineData("""{"data":{"id":"A","success":false}}""")]
    [InlineData("""{"success":false,"data":{"id":"A"}}""")]
    [InlineData("""{"id":"B","data":{"id":"A"}}""")]
    [InlineData("""{"message":"Order rejected","data":{"id":"A"}}""")]
    [InlineData("""{"data":{"id":"A"}}{"label":"INVALID_ARGUMENT"}""")]
    [InlineData("""{"label":"REJECTED","label":"","data":{"id":"A"}}""")]
    [InlineData("""{"label":"REJECTED","data":{"id":"A"}}""")]
    [InlineData("""{"data":null}""")]
    [InlineData("""{"data":{}}""")]
    [InlineData("{}")]
    [InlineData("")]
    public async Task Unconfirmed_stock_placements_never_report_success_or_retry(string response)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = new RecordingHttpMessageHandler(_ => JsonResponse(response));
            using var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
            client.SetApiCredentials("key", "secret");
            var result = await client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Sell, 1m,
                GateStockOrderPriceType.Market, GateStockTradingSession.Regular);
            Assert.False(result.Success, response);
            Assert.Null(result.Data);
            AssertRequest(Assert.Single(handler.Requests), HttpMethod.Post, "/api/v4/stock/orders", true);
        }
    }

    [Theory]
    [InlineData("""{"data":{"list":[]}}""", true)]
    [InlineData("""{"data":{"list":[null]}}""", false)]
    [InlineData("""{"data":{"list":[{}]}}""", false)]
    [InlineData("""{"data":{"list":null}}""", false)]
    [InlineData("""{"data":{}}""", false)]
    [InlineData("""{"data":null}""", false)]
    [InlineData("{}", false)]
    public async Task Empty_stock_lists_are_distinct_from_missing_or_invalid_data(string response, bool expected)
    {
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(response));
        using var client = CreateSignedClient(handler);
        Assert.Equal(expected, (await client.Stock.GetSymbolsAsync()).Success);
        Assert.Equal(expected, (await client.Stock.GetSymbolDetailsAsync()).Success);
        Assert.Equal(expected, (await client.Stock.GetOrdersAsync()).Success);
        Assert.Equal(expected, (await client.Stock.GetPositionsAsync()).Success);
        Assert.Equal(4, handler.Requests.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stock_wire_amounts_must_not_round_or_underflow(bool raw)
    {
        const string valid = """
            {"data":{"list":[{"symbol":"AAPL","volume":"1.0000000000000000000000000001",
              "transfer_out_pending_qty":"0.0000000000000000000000000001","extended_last_price":null}]}}
            """;
        var replies = new Queue<string>([valid, valid.Replace("1.0000000000000000000000000001", "1e-29")]);
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse(replies.Dequeue()));
        using var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        var result = await client.Stock.GetPositionsAsync();
        Assert.True(result.Success, result.Error?.ToString());
        var position = Assert.Single(result.Data);
        Assert.Equal(1.0000000000000000000000000001m, position.Volume);
        Assert.Equal(0.0000000000000000000000000001m, position.TransferOutPendingQuantity);
        Assert.Null(position.ExtendedLastPrice);
        var invalid = await client.Stock.GetPositionsAsync();
        Assert.False(invalid.Success);
        Assert.Null(invalid.Data);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(400)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task Rejected_stock_orders_retain_label_and_status_without_replay(int status)
    {
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage((System.Net.HttpStatusCode)status)
        {
            Content = new StringContent("""{"label":"INVALID_ARGUMENT","message":"rejected","data":null,"timestamp":1783411200000}""",
                Encoding.UTF8, "application/json"),
        });
        using var client = CreateSignedClient(handler);
        var result = await client.Stock.PlaceOrderAsync("AAPL", GateStockOrderSide.Buy, 1m,
            GateStockOrderPriceType.Limit, GateStockTradingSession.All, 100m, "private-id");
        Assert.False(result.Success);
        Assert.Equal("INVALID_ARGUMENT", result.Error!.Data);
        Assert.Equal((System.Net.HttpStatusCode)status, result.Response!.StatusCode);
        Assert.DoesNotContain("private-id", result.Request!.Body);
        AssertRequest(Assert.Single(handler.Requests), HttpMethod.Post, "/api/v4/stock/orders", true);
    }

    [Fact]
    public async Task Invalid_stock_filters_cannot_disappear_from_a_query()
    {
        var handler = FixtureHandler("Docs/Stock/empty.success.json");
        using var client = CreateSignedClient(handler);
        const GateStockExchange unknown = (GateStockExchange)100;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.GetSymbolsAsync(new() { Exchange = unknown }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.GetSymbolDetailsAsync(new() { Exchange = unknown }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.GetPositionsAsync(new() { Exchange = unknown }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.GetPositionsAsync(new() { PnlCalculationType = 0 }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Stock.GetPositionsAsync(new() { PnlPriceType = 0 }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{"order_id":"9007199254740993","trade_mode":3}""", true)]
    [InlineData("""{"order_id":1.5}""", false)]
    [InlineData("""{"order_id":" "}""", false)]
    [InlineData("""{"order_id":"123","order_id":"456"}""", false)]
    public async Task Active_order_identity_must_not_be_coerced(string row, bool expected)
    {
        var handler = new RecordingHttpMessageHandler(_ => JsonResponse("{\"data\":{\"list\":[" + row + "]}}"));
        using var client = CreateSignedClient(handler);
        var orders = await client.Stock.GetOrdersAsync();
        Assert.Equal(expected, orders.Success);
        if (expected) Assert.Equal("9007199254740993", Assert.Single(orders.Data).OrderId);
    }

    private static RecordingHttpMessageHandler FixtureHandler(string path)
        => new(_ => JsonResponse(JsonFixture.Read(path)));

    private static GateRestApiClient CreateClient(RecordingHttpMessageHandler handler)
        => new(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });

    private static GateRestApiClient CreateSignedClient(RecordingHttpMessageHandler handler)
    {
        var client = CreateClient(handler);
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static HttpResponseMessage JsonResponse(string json)
        => new(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private static Dictionary<string, string> ParseQuery(Uri uri)
        => uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split(['='], 2))
            .ToDictionary(
                x => Uri.UnescapeDataString(x[0]),
                x => x.Length == 1 ? string.Empty : Uri.UnescapeDataString(x[1]));

    private static void AssertRequest(RecordedHttpRequest request, HttpMethod method, string path, bool signed, bool leadTrading = false)
    {
        Assert.Equal(method, request.Method);
        Assert.Equal(path, request.RequestUri.AbsolutePath);
        Assert.NotEmpty(Assert.Single(request.Headers["Timestamp"]));
        if (leadTrading)
            Assert.Equal("stock_copy", Assert.Single(request.Headers["x-gate-trader-copy-type"]));
        else
            Assert.DoesNotContain("x-gate-trader-copy-type", request.Headers.Keys);

        if (!signed)
        {
            Assert.DoesNotContain("KEY", request.Headers.Keys);
            Assert.DoesNotContain("SIGN", request.Headers.Keys);
            return;
        }

        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        Assert.NotEmpty(Assert.Single(request.Headers["SIGN"]));
        Assert.True(request.Headers.ContainsKey("X-Gate-Channel-Id"));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var bodyHash = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(request.Content))).ToLowerInvariant();
        var query = System.Net.WebUtility.UrlDecode(request.RequestUri.Query.TrimStart('?'));
        var signatureInput = $"{method.Method}\n{path}\n{query}\n{bodyHash}\n{timestamp}";
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes("secret"));
        var expectedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(signatureInput))).ToLowerInvariant();
        Assert.Equal(expectedSignature, Assert.Single(request.Headers["SIGN"]));
    }
}

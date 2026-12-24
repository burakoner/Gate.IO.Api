using Gate.IO.Api.StockOptions;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.StockOptions;

[Trait("Category", "Contract")]
public class StockOptionsContractTests
{
    private static RecordingHttpMessageHandler Handler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw, StockLeadTrading = true });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Signed(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var hash = Convert.ToHexString(SHA512.HashData(request.ContentBytes)).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{WebUtility.UrlDecode(request.RequestUri.Query.TrimStart('?'))}\n{hash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }

    private const long Id = 9007199254740993;
    private static RecordedHttpRequest Sent(RecordingHttpMessageHandler handler, string route, string method = "GET", bool signed = true)
    {
        var wire = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/stock_options/" + route, wire.RequestUri.AbsolutePath);
        Assert.Equal(method, wire.Method.Method);
        Assert.DoesNotContain("x-gate-trader-copy-type", wire.Headers.Keys);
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

    private const string Symbol = "AAPL260814P00130000";
    private const string Created = """{"id":"9007199254740993"}""";
    private const string Bulk = """{"success":true}""";
    private static string Wrap(string json) => """{"label":"","timestamp":1785919118845,"data":""" + json + "}";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BulkCancel_SignsFiltersInDeleteBodyOnly(bool raw)
    {
        var handler = Handler(Wrap(Bulk));
        using var client = Client(handler, raw);
        var result = await client.StockOptions.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest
        {
            Symbol = Symbol, Underlying = "AAPL", Side = GateStockOptionOrderSide.Sell,
        });
        Assert.True(result.Success, result.Error?.ToString());
        Assert.True(result.Data.Data.Success);
        var wire = Sent(handler, "orders", "DELETE");
        Assert.Empty(wire.RequestUri.Query);
        var body = JObject.Parse(wire.Content);
        Assert.Equal(3, body.Count);
        Assert.Equal("AAPL", (string?)body["underlying"]);
        Assert.Equal(Symbol, (string?)body["symbol"]);
        Assert.Equal(JTokenType.Integer, body["side"]!.Type);
        Assert.Equal(1, (int)body["side"]!);
    }

    [Fact]
    public async Task AllLimitOrders_RequiresSeparateUnfilteredCall()
    {
        var handler = Handler(Wrap(Bulk));
        using var client = Client(handler);
        var result = await client.StockOptions.CancelAllOrdersAsync();
        Assert.True(result.Success, result.Error?.ToString());
        var wire = Sent(handler, "orders", "DELETE");
        Assert.Empty(wire.RequestUri.Query);
        Assert.True(wire.Content is "" or "{}");
    }

    [Fact]
    public async Task FeesAndUnderlyings_ArePublicAndRetainEmptyCaps()
    {
        var first = Handler(Wrap("""{"sec":"0.0000206","min_sec":"0.01","max_sec":"","taf":"0.00279","min_taf":"0.01","max_taf":"9.79","occ":"0.025","orf":"0.012","cat":"0.0003"}"""));
        using var fees = Client(first);
        var result = await fees.StockOptions.GetFeeRatesAsync();
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(1785919118845, result.Data.Timestamp);
        Assert.Equal("", result.Data.Label);
        Assert.Null(result.Data.Data.MaximumSec);
        Assert.Equal(9.79m, result.Data.Data.MaximumTaf);
        Assert.Equal(0.0000206m, result.Data.Data.Sec);
        Assert.Empty(Sent(first, "fee-rate", signed: false).RequestUri.Query);

        var second = Handler(Wrap("""
            {"list":[{"underlying":"AAPL","description":"Apple","descs":[{"lang":"en","value":"Apple Inc."}],
              "icon_link":"https://example.com/a.png","price_precision":2,"min_order_volume":"1","max_order_volume":"1000","step_order_volume":"0.01"}]}
            """));
        using var client = Client(second);
        var rows = await client.StockOptions.GetUnderlyingsAsync("AAPL,TSLA");
        Assert.True(rows.Success, rows.Error?.ToString());
        var item = Assert.Single(rows.Data.Data.List);
        Assert.Equal("Apple Inc.", Assert.Single(item.Descriptions).Value);
        Assert.Equal(0.01m, item.OrderVolumeStep);
        Assert.Equal("AAPL,TSLA", Query(Sent(second, "underlyings", signed: false))["underlyings"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Contracts_UseCalendarDatesAndStringQuantities(bool raw)
    {
        var json = Wrap("""
            {"total":9007199254740993,"total_page":3,"list":[{"symbol":"AAPL260814P00130000","symbol_display":"AAPL-260814-130-P",
             "underlying":"AAPL","exchange":"us","expiration_date":"2026-08-14","settlement_date":"2026-08-15","strike_price":"130.01",
             "option_type":"put","multiplier":"100","open_interest":"123.4567890123456789012345","quote_currency":"USD",
             "settlement_type":"physical","trade_status":"open","trade_mode":4,"price_precision":2,
             "min_order_volume":"1","max_order_volume":"1000","step_order_volume":"0.125"}]}
            """);
        var handler = Handler(json);
        using var client = Client(handler, raw);
        var result = await client.StockOptions.GetContractsAsync("AAPL", "us", "2026-08-14", GateStockOptionType.Put, 2, 1000);
        Assert.True(result.Success, result.Error?.ToString());
        var query = Query(Sent(handler, "contracts", signed: false));
        Assert.Equal(6, query.Count);
        Assert.Equal("AAPL", query["underlying"]);
        Assert.Equal("us", query["exchange"]);
        Assert.Equal("2026-08-14", query["expiration_date"]);
        Assert.Equal("put", query["option_type"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("1000", query["page_size"]);
        Assert.Equal(Id, result.Data.Data.Total);
        Assert.Equal(3, result.Data.Data.TotalPages);
        var contract = Assert.Single(result.Data.Data.List);
        Assert.Equal("2026-08-15", contract.SettlementDate);
        Assert.Equal(123.4567890123456789012345m, contract.OpenInterest);
        Assert.Equal(GateStockOptionTradeMode.BuyAndSell, contract.TradeMode);
        Assert.Equal(GateStockOptionType.Put, contract.OptionType);
        Assert.Equal(0.125m, contract.OrderVolumeStep);
        if (raw) Assert.Equal(json, result.Raw);
        else Assert.True(string.IsNullOrEmpty(result.Raw));
    }

    [Fact]
    public async Task ExpirationsAndChains_KeepUtcInstantsAndGreeks()
    {
        var handler = Handler(Wrap("""{"underlying":"AAPL","list":[{"expiration_date":"2026-08-14","expiration_date_ts":1786665600}]}"""));
        using var client = Client(handler);
        var result = await client.StockOptions.GetExpirationsAsync("AAPL");
        Assert.True(result.Success, result.Error?.ToString());
        var expiry = Assert.Single(result.Data.Data.List);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1786665600).UtcDateTime, expiry.ExpirationTime);
        Assert.Equal("?underlying=AAPL", Sent(handler, "market/expirations", signed: false).RequestUri.Query);

        var quotes = Handler(Wrap("""
            {"underlying":"AAPL","expiration_date":"2026-08-14","expiration_date_ts":1786665600,"index_price":"",
             "list":[{"symbol":"AAPL260814P00130000","strike_price":"130","option_type":"put","bid":"1.1",
              "ask":"1.2","mark_price":"1.15","mark_iv":"0.25","last":"1.18","display_price":"1.15",
              "breakeven_price":"128.85","to_breakeven_pct":"-0.0108","today_change_pct":"0.05","open_interest":"100",
              "position":"0","delta":"-0.45","gamma":"0.03","theta":"-0.02","vega":"0.10","rho":"-0.01","trade_mode":0}]}
            """));
        using var market = Client(quotes);
        var chain = await market.StockOptions.GetChainAsync("AAPL", expiry.ExpirationDate, GateStockOptionType.All);
        Assert.True(chain.Success, chain.Error?.ToString());
        Assert.Null(chain.Data.Data.IndexPrice);
        var quote = Assert.Single(chain.Data.Data.List);
        Assert.Equal(-0.45m, quote.Delta);
        Assert.Equal(-0.0108m, quote.ToBreakevenPercent);
        Assert.Equal(0m, quote.Position);
        Assert.Equal(GateStockOptionTradeMode.Disabled, quote.TradeMode);
        var query = Query(Sent(quotes, "market/chain", signed: false));
        Assert.Equal(3, query.Count);
        Assert.Equal("AAPL", query["underlying"]);
        Assert.Equal("all", query["option_type"]);
        Assert.Equal(expiry.ExpirationDate, query["expiration_date"]);
    }

    [Theory]
    [InlineData("""{"bids":[],"asks":[]}""", true)]
    [InlineData("""{"bids":[{"price":"1.10"}],"asks":[]}""", true)]
    [InlineData("""{"bids":[{"price":"1"},{"price":"2"}],"asks":[]}""", false)]
    [InlineData("""{"bids":[null],"asks":[]}""", false)]
    [InlineData("""{"bids":[],"asks":[{}]}""", false)]
    [InlineData("""{"bids":[],"asks":[{"price":1.12}]}""", false)]
    public async Task OrderBook_HasAtMostOnePricePerSide(string data, bool success)
    {
        var handler = Handler(Wrap(data));
        using var client = Client(handler);
        var result = await client.StockOptions.GetOrderBookAsync(Symbol);
        Assert.Equal(success, result.Success);
        Sent(handler, $"market/{Symbol}/orderbook", signed: false);
        if (success && result.Data.Data.Bids.Count != 0) Assert.Equal(1.10m, Assert.Single(result.Data.Data.Bids).Price);
    }

    [Theory]
    [InlineData("""{"option_type":"put"}""")]
    [InlineData("""{"trade_mode":4}""")]
    [InlineData("""{"open_interest":"123.4567890123456789012345"}""")]
    public void ContractFields_RoundTrip(string json)
    {
        var contract = JsonConvert.DeserializeObject<GateStockOptionContract>(json);
        Assert.Equal(json, JsonConvert.SerializeObject(contract));
    }

    [Fact]
    public async Task Positions_KeepClosedTodayPnlAndUnavailableValues()
    {
        var handler = Handler(Wrap("""
            {"today_pnl":"68.50","list":[{"symbol":"AAPL260814P00130000","underlying":"AAPL","side":"long",
             "open_time":1785919118,"quantity":"2.5","available":"2","frozen":"","avg_entry_price":"10.95",
             "last_price":"0","mark_price":"12.05","previous_close":"","market_value":"2436.00","unrealized_pnl":"246.00",
             "today_pnl":"54","today_buy_qty":"1","today_sell_qty":"0","today_buy_value":"100.00","today_sell_value":"0",
             "trade_status":"open","trade_mode":4,"multiplier":"100","price_precision":2,"min_order_volume":"1",
             "max_order_volume":"1000","step_order_volume":"1"}]}
            """));
        using var client = Client(handler);
        var result = await client.StockOptions.GetPositionsAsync("AAPL", Symbol, GateStockOptionPnlPriceType.Mark);
        Assert.True(result.Success, result.Error?.ToString());
        var query = Query(Sent(handler, "positions"));
        Assert.Equal(3, query.Count);
        Assert.Equal("mark", query["price_type"]);
        Assert.Equal(Symbol, query["symbol"]);
        Assert.Equal("AAPL", query["underlying"]);
        Assert.Equal(68.5m, result.Data.Data.TodayPnl);
        var position = Assert.Single(result.Data.Data.List);
        Assert.Equal(54m, position.TodayPnl);
        Assert.Equal(0m, position.LastPrice);
        Assert.Null(position.Frozen);
        Assert.Null(position.PreviousClose);
        Assert.Equal(2.5m, position.Quantity);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1785919118).UtcDateTime, position.OpenTime);
    }

    private const string Order = """
        {"order_id":"9007199254740993","symbol":"AAPL260814P00130000","symbol_display":"AAPL-260814-130-P",
         "underlying":"AAPL","side":2,"order_type":"limit","status":2,"time_in_force":"day",
         "quantity":"1.5","filled_quantity":"0.5","price":"1.20","time_setup":1785919118}
        """;
    private static string Finished => Order.Replace("\"status\":2", "\"status\":4").TrimEnd('}')
        + ""","avg_fill_price":"1.17","status_desc":"cancelled","fee":"0.025","time_done":1785919120}""";

    [Fact]
    public async Task CurrentOrders_AreUnpaginatedAndSigned()
    {
        var handler = Handler(Wrap("{\"list\":[" + Order + "]}"));
        using var client = Client(handler);
        var result = await client.StockOptions.GetOrdersAsync("AAPL", Symbol, GateStockOptionOrderSide.Buy);
        Assert.True(result.Success, result.Error?.ToString());
        var item = Assert.Single(result.Data.Data.List);
        Assert.Equal(Id, item.OrderId);
        Assert.Equal(GateStockOptionOrderStatus.PartiallyFilled, item.Status);
        Assert.Equal(0.5m, item.FilledQuantity);
        var query = Query(Sent(handler, "orders"));
        Assert.Equal(3, query.Count);
        Assert.Equal("2", query["side"]);
        Assert.Equal("AAPL", query["underlying"]);
        Assert.Equal(Symbol, query["symbol"]);
    }

    [Fact]
    public async Task HistoryAndDetail_RetainCanceledPartialFills()
    {
        var handler = Handler(Wrap("{\"total\":1,\"total_page\":1,\"list\":[" + Finished + "]}"));
        using var client = Client(handler);
        var begin = DateTime.UnixEpoch.AddSeconds(1785919118);
        var result = await client.StockOptions.GetOrderHistoryAsync("AAPL", Symbol, GateStockOptionOrderSide.Sell,
            begin, begin.AddSeconds(10), 2, 100);
        Assert.True(result.Success, result.Error?.ToString());
        var query = Query(Sent(handler, "orders/history"));
        Assert.Equal(7, query.Count);
        Assert.Equal("1", query["side"]);
        Assert.Equal("AAPL", query["underlying"]);
        Assert.Equal(Symbol, query["symbol"]);
        Assert.Equal("1785919118", query["begin_time"]);
        Assert.Equal("1785919128", query["end_time"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("100", query["page_size"]);
        var item = Assert.Single(result.Data.Data.List);
        Assert.Equal(GateStockOptionOrderStatus.Canceled, item.Status);
        Assert.Equal(1.17m, item.AverageFillPrice);
        Assert.Equal(0.025m, item.Fee);
        Assert.Equal(begin.AddSeconds(2), item.FinishTime);

        var detail = Handler(Wrap(Finished));
        using var other = Client(detail);
        var found = await other.StockOptions.GetOrderAsync(Id);
        Assert.True(found.Success, found.Error?.ToString());
        Assert.Equal(item, found.Data.Data);
        Sent(detail, $"orders/{Id}");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Orders_SignExactStringsAndSideIntegers(bool limit)
    {
        var handler = Handler(Wrap(Created));
        using var client = Client(handler, limit);
        var order = new GateStockOptionOrderRequest
        {
            Symbol = Symbol, Side = limit ? GateStockOptionOrderSide.Buy : GateStockOptionOrderSide.Sell,
            OrderType = limit ? GateStockOptionOrderType.Limit : GateStockOptionOrderType.Market,
            TimeInForce = limit ? GateStockOptionTimeInForce.GoodTillCanceled : GateStockOptionTimeInForce.Day,
            Quantity = 1.00000000000000000000000001m, Price = limit ? 0.00000000000000000000001m : null,
            ClientOrderId = limit ? new string('ç', 15) : " ",
        };
        var copy = JsonConvert.DeserializeObject<GateStockOptionOrderRequest>(JsonConvert.SerializeObject(order));
        Assert.Equal(order, copy);
        var result = await client.StockOptions.PlaceOrderAsync(copy!);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(Id, result.Data.Data.Id);
        Assert.DoesNotContain("quantity", result.Request!.Body);
        var body = JObject.Parse(Sent(handler, "orders", "POST").Content);
        Assert.Equal(limit ? 7 : 5, body.Count);
        Assert.Equal(Symbol, (string?)body["symbol"]);
        Assert.Equal(JTokenType.Integer, body["side"]!.Type);
        Assert.Equal(limit ? 2 : 1, (int)body["side"]!);
        Assert.Equal(limit ? "limit" : "market", (string?)body["order_type"]);
        Assert.Equal(limit ? "gtc" : "day", (string?)body["time_in_force"]);
        Assert.Equal(JTokenType.String, body["quantity"]!.Type);
        Assert.Equal("1.00000000000000000000000001", (string?)body["quantity"]);
        if (limit)
        {
            Assert.Equal(JTokenType.String, body["price"]!.Type);
            Assert.Equal("0.00000000000000000000001", (string?)body["price"]);
            Assert.Equal(order.ClientOrderId, (string?)body["client_order_id"]);
        }
        else
        {
            Assert.Null(body["price"]);
            Assert.Null(body["client_order_id"]);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ClosePosition_UsesOrderIdAndDerivesNeitherSideNorDurationLocally(bool limit)
    {
        var handler = Handler(Wrap("""{"order_id":"9007199254740993"}"""));
        using var client = Client(handler);
        var result = await client.StockOptions.ClosePositionAsync(Symbol, 0.25m,
            limit ? GateStockOptionOrderType.Limit : GateStockOptionOrderType.Market, limit ? 1.15m : null, "close-1");
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(Id, result.Data.Data.OrderId);
        var body = JObject.Parse(Sent(handler, "positions/close", "POST").Content);
        Assert.Equal(limit ? 5 : 4, body.Count);
        Assert.Equal(Symbol, (string?)body["symbol"]);
        Assert.Equal("0.25", (string?)body["quantity"]);
        Assert.Equal(limit ? "limit" : "market", (string?)body["order_type"]);
        Assert.Equal(limit ? "1.15" : null, (string?)body["price"]);
        Assert.Equal("close-1", (string?)body["client_order_id"]);
        Assert.Null(body["side"]);
        Assert.Null(body["time_in_force"]);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task ChangeLimitOrder_RetainsUnverifiedIdButDoesNotReportSuccess(bool amend, bool mismatch)
    {
        var handler = Handler(Wrap(Created));
        using var client = Client(handler);
        long target = mismatch ? Id - 1 : Id;
        var result = amend
            ? await client.StockOptions.UpdateOrderAsync(target, 1.25m, 2.75m)
            : await client.StockOptions.CancelOrderAsync(target);
        Assert.Equal(!mismatch, result.Success);
        Assert.Equal(Id, result.Data.Data.Id);
        var wire = Sent(handler, $"orders/{target}", amend ? "PUT" : "DELETE");
        Assert.Empty(wire.RequestUri.Query);
        if (amend)
        {
            var body = JObject.Parse(wire.Content);
            Assert.Equal(2, body.Count);
            Assert.Equal("1.25", (string?)body["price"]);
            Assert.Equal("2.75", (string?)body["quantity"]);
            Assert.All(body.Properties(), p => Assert.Equal(JTokenType.String, p.Value.Type));
        }
        else Assert.Empty(wire.Content);
    }

    [Theory]
    [InlineData("""{"id":9007199254740993}""")]
    [InlineData("""{"id":1.25}""")]
    [InlineData("""{"id":"-1"}""")]
    [InlineData("""{"id":"1\u0000"}""")]
    [InlineData("""{"id":"0"}""")]
    [InlineData("""{"id":"9223372036854775808"}""")]
    [InlineData("""{"id":"3.5"}""")]
    [InlineData("""{"order_id":"1"}""")]
    [InlineData("""{"id":"1","id":"2"}""")]
    [InlineData("""{"id":"1","Id":"2"}""")]
    [InlineData("""{"id":"1","success":false}""")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    public async Task UnconfirmedOrderIds_DoNotSucceed(string data)
    {
        foreach (var raw in new[] { true, false })
        {
            var handler = Handler(Wrap(data));
            using var client = Client(handler, raw);
            var result = await client.StockOptions.PlaceOrderAsync(Symbol, GateStockOptionOrderSide.Buy,
                GateStockOptionOrderType.Market, GateStockOptionTimeInForce.Day, 1);
            Assert.False(result.Success, data);
            Assert.Null(result.Data);
            Assert.Null(result.Error!.Data);
            Sent(handler, "orders", "POST");
        }
    }

    [Theory]
    [InlineData("""{"success":false}""")]
    [InlineData("""{"success":"true"}""")]
    [InlineData("""{"success":1}""")]
    [InlineData("""{"success":false,"Success":true}""")]
    [InlineData("""{"success":null}""")]
    [InlineData("""{"id":"1"}""")]
    public async Task BulkCancellation_RequiresBooleanTrue(string data)
    {
        var handler = Handler(Wrap(data));
        using var client = Client(handler);
        var result = await client.StockOptions.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest { Symbol = Symbol });
        Assert.False(result.Success);
        var body = JObject.Parse(Sent(handler, "orders", "DELETE").Content);
        Assert.Single(body.Properties());
        Assert.Equal(Symbol, (string?)body["symbol"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"label":"","data":{"id":"1"}}""")]
    [InlineData("""{"data":{"id":"1"},"timestamp":1785919118845}""")]
    [InlineData("""{"label":"","timestamp":1.2,"data":{"id":"1"}}""")]
    [InlineData("""{"label":"","timestamp":1,"data":{"id":"1"},"Data":{"id":"2"}}""")]
    [InlineData("""{"label":"DENIED","label":"","timestamp":1,"data":{"id":"1"}}""")]
    [InlineData("""{"label":"","timestamp":1,"data":{"id":"1"}}{"label":"DENIED"}""")]
    [InlineData("""{"label":"","timestamp":1,"data":{"id":"1","order_id":"2"}}""")]
    public async Task IncompleteOrConflictingEnvelope_IsNotAnAcknowledgement(string response)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(response);
            using var client = Client(handler, raw);
            var result = await client.StockOptions.CancelOrderAsync(1);
            Assert.False(result.Success, response);
            Assert.Null(result.Data);
            Sent(handler, "orders/1", "DELETE");
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task BusinessAndHttpErrors_AreNotRetried(HttpStatusCode status)
    {
        var handler = Handler("""{"label":"INVALID_ARGUMENT","message":"invalid argument","data":null,"timestamp":1785919118845}""", status);
        using var client = Client(handler);
        var result = await client.StockOptions.ClosePositionAsync(Symbol, 1, GateStockOptionOrderType.Market);
        Assert.False(result.Success);
        Assert.Equal("INVALID_ARGUMENT", result.Error!.Data);
        Assert.Equal(status, result.Response!.StatusCode);
        Assert.Null(result.Data);
        Sent(handler, "positions/close", "POST");
    }

    [Theory]
    [InlineData("""{"symbol":"ABC","side":1,"side":2}""")]
    [InlineData("""{"symbol":"ABC","Side":2}""")]
    [InlineData("""{"symbol":"ABC","side":"1"}""")]
    [InlineData("""{"symbol":"ABC","underlyng":"AAPL"}""")]
    [InlineData("""{"symbol":123}""")]
    public void SavedCancelFilters_CannotSilentlyChangeScope(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateStockOptionCancelOrdersRequest>(json));

    [Theory]
    [InlineData("""{"symbol":"ABC","quantity":"1"}""")]
    [InlineData("""{"symbol":"ABC","quantity":1,"order_type":"market"}""")]
    [InlineData("""{"symbol":"ABC","quantity":"1e-29","order_type":"market"}""")]
    [InlineData("""{"symbol":"ABC","quantity":"1","order_type":1}""")]
    [InlineData("""{"symbol":"ABC","quantity":"1","order_type":"DAY"}""")]
    public void SavedCloses_RequireExplicitTypeAndExactQuantity(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateStockOptionClosePositionRequest>(json));

    [Fact]
    public async Task InvalidInstructionsAndFilters_NeverReachHttp()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.StockOptions;
        const GateStockOptionOrderSide buy = GateStockOptionOrderSide.Buy;
        const GateStockOptionOrderType market = GateStockOptionOrderType.Market;
        const GateStockOptionOrderType limit = GateStockOptionOrderType.Limit;
        const GateStockOptionTimeInForce day = GateStockOptionTimeInForce.Day;
        foreach (var invalid in new Func<Task>[]
        {
            () => api.PlaceOrderAsync(Symbol, buy, market, day, 1, 1),
            () => api.PlaceOrderAsync(Symbol, buy, market, GateStockOptionTimeInForce.GoodTillCanceled, 1),
            () => api.PlaceOrderAsync(Symbol, buy, market, day, 1, clientOrderId: new string('ç', 16)),
            () => api.PlaceOrderAsync(Symbol, 0, market, day, 1),
            () => api.PlaceOrderAsync(Symbol, buy, limit, day, 1),
            () => api.PlaceOrderAsync(Symbol, buy, limit, day, -1, 1),
            () => api.PlaceOrderAsync(" ", buy, market, day, 1),
            () => api.ClosePositionAsync(Symbol, 1, 0),
            () => api.ClosePositionAsync(Symbol, 1, limit, 0),
            () => api.ClosePositionAsync(Symbol, 1, market, 2),
            () => api.ClosePositionAsync(Symbol, 0, market),
            () => api.CancelOrderAsync(0),
            () => api.GetOrderAsync(-1),
            () => api.UpdateOrderAsync(Id, 1, 0),
            () => api.UpdateOrderAsync(Id, 0, 1),
            () => api.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest()),
            () => api.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest { Underlying = " ", Side = buy }),
            () => api.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest { Symbol = "", Underlying = "AAPL" }),
            () => api.CancelOrdersAsync(new GateStockOptionCancelOrdersRequest { Side = 0 }),
            () => api.GetContractsAsync("AAPL", "hk"),
            () => api.GetContractsAsync("AAPL", pageSize: 1001),
            () => api.GetContractsAsync("AAPL", optionType: GateStockOptionType.All),
            () => api.GetExpirationsAsync("AAPL,TSLA"),
            () => api.GetUnderlyingsAsync("AAPL,"),
            () => api.GetChainAsync("AAPL", "2026-02-29"),
            () => api.GetOrderBookAsync("../orders"),
            () => api.GetOrderBookAsync("%2Forders"),
            () => api.GetOrdersAsync("AAPL,MSFT"),
            () => api.GetPositionsAsync(priceType: 0),
            () => api.GetOrderHistoryAsync(beginTime: DateTime.UnixEpoch.AddSeconds(1), endTime: DateTime.UnixEpoch),
            () => api.GetOrderHistoryAsync(pageSize: 101),
            () => api.GetOrderHistoryAsync(page: 0),
        })
            await Assert.ThrowsAnyAsync<ArgumentException>(invalid);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(0, false, false)]
    [InlineData(1, true, false)]
    [InlineData(2, true, false)]
    [InlineData(3, false, true)]
    [InlineData(4, false, true)]
    [InlineData(5, false, true)]
    [InlineData(6, false, false)]
    public async Task OrderStatus_IsScopedToTheEndpoint(int status, bool current, bool historical)
    {
        var order = Order.Replace("\"status\":2", $"\"status\":{status}");
        var handler = Handler(Wrap("{\"list\":[" + order + "]}"));
        using var client = Client(handler);
        var open = await client.StockOptions.GetOrdersAsync();
        var closed = await client.StockOptions.GetOrderHistoryAsync();
        Assert.Equal(current, open.Success);
        Assert.Equal(historical, closed.Success);
        Assert.All(handler.Requests, wire => Assert.Empty(wire.RequestUri.Query));
        var detail = Handler(Wrap(order));
        using var other = Client(detail);
        var result = await other.StockOptions.GetOrderAsync(Id);
        Assert.Equal(current || historical, result.Success);
    }

    [Theory]
    [InlineData("""{"list":null}""")]
    [InlineData("""{"list":[null]}""")]
    [InlineData("""{"list":[{}]}""")]
    [InlineData("""{"list":[{"order_id":"1","status":1,"Status":2}]}""")]
    [InlineData("""{"list":[{"order_id":"1","status":2,"quantity":"1e-29"}]}""")]
    public async Task MissingOrAmbiguousOrders_AreNotEmptyPortfolios(string data)
    {
        var handler = Handler(Wrap(data));
        using var client = Client(handler);
        var result = await client.StockOptions.GetOrdersAsync();
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Sent(handler, "orders");
    }

    [Fact]
    public async Task NoMatches_EmptyListsRemainSuccessful()
    {
        var handler = Handler(Wrap("""{"list":[]}"""));
        using var client = Client(handler);
        var orders = await client.StockOptions.GetOrdersAsync();
        var positions = await client.StockOptions.GetPositionsAsync();
        var contracts = await client.StockOptions.GetContractsAsync("AAPL");
        Assert.True(orders.Success);
        Assert.True(positions.Success);
        Assert.True(contracts.Success);
        Assert.Empty(orders.Data.Data.List);
        Assert.Empty(positions.Data.Data.List);
        Assert.Null(positions.Data.Data.TodayPnl);
        Assert.Empty(contracts.Data.Data.List);
        Assert.Null(contracts.Data.Data.Total);
        Assert.Equal("?underlying=AAPL", handler.Requests.Last().RequestUri.Query);
    }

    [Fact]
    public void Numeric_side_and_trade_mode_survive_in_memory_json_round_trip()
    {
        var filter = new GateStockOptionCancelOrdersRequest { Side = GateStockOptionOrderSide.Sell, Symbol = Symbol };
        Assert.Equal(filter, JObject.FromObject(filter).ToObject<GateStockOptionCancelOrdersRequest>());
        var contract = new GateStockOptionContract { TradeMode = GateStockOptionTradeMode.BuyAndSell, PricePrecision = 2 };
        Assert.Equal(contract, JObject.FromObject(contract).ToObject<GateStockOptionContract>());
    }
}

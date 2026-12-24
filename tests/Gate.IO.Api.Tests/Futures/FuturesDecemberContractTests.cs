using Gate.IO.Api.Futures;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.Futures;

[Trait("Category", "Contract")]
public class FuturesDecemberContractTests
{
    [Theory]
    [InlineData("{\"code\":\"1034\",\"label\":\"AUTO_ORDER_NOT_FOUND\",\"message\":\"no orderID match\"}")]
    [InlineData("")]
    [InlineData("{}")]
    public async Task Missing_trigger_orders_are_errors_even_when_transport_treats_205_as_success(string body)
    {
        var handler = Handler(body, HttpStatusCode.ResetContent);
        using var client = Client(handler);
        var result = await client.Futures.USDT.GetPriceTriggeredOrderAsync(9007199254740993);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.ResetContent, result.Response!.StatusCode);
        Assert.NotNull(result.Error);
        if (body.Contains("1034"))
        {
            Assert.Equal(1034, result.Error.Code);
            Assert.Equal("AUTO_ORDER_NOT_FOUND", result.Error.Data);
            Assert.Equal("no orderID match", result.Error.Message);
        }
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("\"amount\":\"1,00\"")]
    [InlineData("\"activation_price\":\"1e-60\"")]
    [InlineData("\"trigger_price\":1.12345678901234567890123456789")]
    [InlineData("\"extremum_price\":\"1.12345678901234567890123456789\"")]
    [InlineData("\"amount\":1")]
    public async Task Trail_order_values_require_exact_strings(string field)
    {
        var row = "{\"id\":123," + field + "}";
        var handler = Handler("{\"code\":0,\"data\":{\"order\":" + row + ",\"orders\":[" + row + "]}}");
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var detail = await api.GetTrailOrderAsync(123);
        var list = await api.GetTrailOrdersAsync(new());
        var update = await api.UpdateTrailOrderAsync(new() { OrderId = 123, Amount = 1 });
        Assert.False(detail.Success);
        Assert.False(list.Success);
        Assert.False(update.Success);
        Assert.Null(detail.Data);
        Assert.Null(list.Data);
        Assert.Null(update.Data);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task Trail_update_preserves_exact_signed_quantities_zero_and_unavailable_prices()
    {
        const string order = """
            {"code":0,"data":{"order":{"id":123,"amount":"-0.1234567890123456789012345678",
            "activation_price":"0","trigger_price":null,"extremum_price":"1e-28"}}}
            """;
        var handler = Handler(order);
        using var client = Client(handler);
        var request = new GateFuturesTrailOrderUpdateRequest
        {
            OrderId = 123, Amount = -0.1234567890123456789012345678m, ActivationPrice = 0,
        };
        var result = await client.Futures.USDT.UpdateTrailOrderAsync(request);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(request.Amount, result.Data.Amount);
        Assert.Equal(0m, result.Data.ActivationPrice);
        Assert.Null(result.Data.TriggerPrice);
        Assert.Equal(1e-28m, result.Data.ExtremumPrice);
        var body = JObject.Parse(Assert.Single(handler.Requests).Content);
        Assert.Equal("-0.1234567890123456789012345678", (string?)body["amount"]);
        Assert.Equal("0", (string?)body["activation_price"]);
    }

    [Fact]
    public async Task Trail_change_log_rejects_an_underflowing_activation_price()
    {
        var handler = Handler("""{"code":0,"data":{"change_log":[{"updated_at":1,"activation_price":"1e-60"}]}}""");
        using var client = Client(handler);
        var result = await client.Futures.USDT.GetTrailOrderChangeLogAsync(new() { OrderId = 123 });
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(GateFuturesTrailPriceType.Unknown)]
    [InlineData((GateFuturesTrailPriceType)4)]
    public async Task Trail_price_source_must_be_explicit(GateFuturesTrailPriceType? priceType)
    {
        var handler = Handler("{}");
        using var client = Client(handler);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Futures.USDT.PlaceTrailOrderAsync(
            new GateFuturesTrailOrderRequest { Contract = "BTC_USDT", Amount = 1, PriceType = priceType }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("1.1")]
    [InlineData("257")]
    public void Saved_trail_source_cannot_be_coerced_to_another_instruction(string priceType)
        => Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => Newtonsoft.Json.JsonConvert.DeserializeObject<GateFuturesTrailOrderRequest>(
            """{"contract":"BTC_USDT","amount":1,"price_type":""" + priceType + "}"));

    [Theory]
    [InlineData(GateFuturesTrailPriceType.Latest, 1)]
    [InlineData(GateFuturesTrailPriceType.Index, 2)]
    [InlineData(GateFuturesTrailPriceType.Mark, 3)]
    public async Task Trail_creation_sends_numeric_price_source_and_reads_exact_identity(GateFuturesTrailPriceType type, int expected)
    {
        var handler = Handler("""{"code":0,"data":{"id":"9223372036854775807"},"timestamp":1793582374966}""");
        using var client = Client(handler);
        var result = await client.Futures.USDT.PlaceTrailOrderAsync(new GateFuturesTrailOrderRequest { Contract = "BTC_USDT", Amount = 1, PriceType = type });
        Assert.True(result.Success);
        Assert.Equal(long.MaxValue, result.Data);
        Assert.Equal(expected, JObject.Parse(Assert.Single(handler.Requests).Content)["price_type"]!.Value<int>());
    }

    [Theory]
    [InlineData("""{"code":500,"message":"denied","data":{"orders":[],"order":{"id":"123"},"change_log":[]}}""")]
    [InlineData("""{"code":0,"orders":[],"id":123,"change_log":[]}""")]
    [InlineData("""{"orders":[],"order":{"id":123},"change_log":[]}""")]
    [InlineData("""{"code":0,"data":{"orders":[null],"order":{"id":1.2},"change_log":[{"updated_at":0.1}]}}""")]
    [InlineData("""{"code":"0","data":{"orders":[],"order":{"id":123},"change_log":[]}}""")]
    public async Task Trail_rejects_business_failures_and_malformed_payloads(string body)
    {
        var handler = Handler(body);
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var list = await api.GetTrailOrdersAsync(new());
        Assert.False(list.Success);
        Assert.Null(list.Data);
        if (body.Contains("denied")) Assert.Equal(500, list.Error!.Code);
        Assert.False((await api.CancelTrailOrdersAsync(new GateFuturesTrailOrdersCancelRequest())).Success);
        Assert.False((await api.GetTrailOrderChangeLogAsync(new GateFuturesTrailOrderChangeLogQueryRequest { OrderId = 123 })).Success);
        Assert.False((await api.CancelTrailOrderAsync(123)).Success);
        Assert.False((await api.UpdateTrailOrderAsync(new GateFuturesTrailOrderUpdateRequest { OrderId = 123 })).Success);
        Assert.Equal(5, handler.Requests.Count);
    }

    [Fact]
    public async Task Trail_keeps_string_encoded_times_and_identities_exact()
    {
        var handler = Handler("""{"code":0,"data":{"orders":[{"id":"9007199254740993","user":"9007199254740994","suborder_id":"9007199254740995","created_at":"1793582374","created_at_precise":"1793582374.123456"}],"change_log":[{"updated_at":"1793582374123456"}]}}""");
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var order = Assert.Single((await api.GetTrailOrdersAsync(new GateFuturesTrailOrderQueryRequest())).Data!);
        Assert.Equal(9007199254740993, order.OrderId);
        Assert.Equal(9007199254740994, order.User);
        Assert.Equal(9007199254740995, order.SubOrderId);
        Assert.Equal(1793582374, order.CreatedAt);
        Assert.Equal("1793582374.123456", order.CreatedAtPrecise);
        var changes = await api.GetTrailOrderChangeLogAsync(new GateFuturesTrailOrderChangeLogQueryRequest { OrderId = order.OrderId });
        Assert.Equal(1793582374123456, Assert.Single(changes.Data!).UpdatedAt);
    }

    [Fact]
    public async Task Dividend_filter_and_mixed_cancellation_results_are_independent()
    {
        var handler = new RecordingHttpMessageHandler(r => Response(r.Method == HttpMethod.Get
            ? """[{"type":"dividend","id":"9007199254740993","change":"1.025"}]"""
            : """[{"id":"1","contract":"BTC_USDT","succeeded":true},{"id":"2","succeeded":false,"contract":""},{"id":"3","succeeded":false}]"""));
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var book = await api.GetBalanceHistoryAsync(type: GateFuturesBalanceChangeType.Dividend);
        Assert.Equal(GateFuturesBalanceChangeType.Dividend, Assert.Single(book.Data!).Type);
        Assert.Contains("type=dividend", handler.Requests[0].RequestUri.Query);
        var result = await api.CancelOrdersAsync(new long[] { 1, 2, 3 });
        Assert.Equal("BTC_USDT", result.Data![0].Contract);
        Assert.Equal("", result.Data[1].Contract);
        Assert.Null(result.Data[2].Contract);
        Assert.False(result.Data[2].Succeeded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Microseconds_are_per_request_without_synthetic_fallback(bool enabled)
    {
        var handler = new RecordingHttpMessageHandler(r => Response(r.Headers.ContainsKey("timeUnit")
            ? """[{"create_time_us":1793582374123456}]""" : """[{"create_time":1793582374}]"""));
        using var client = Client(handler);
        var api = client.Futures.USD1;
        var trades = await api.GetTradesAsync(new GateFuturesTradeQueryRequest { Contract = "BTC_USD1", RequestMicroseconds = enabled });
        var fills = await api.GetUserTradesAsync(new GateFuturesUserTradeQueryRequest { RequestMicroseconds = enabled });
        var range = await api.GetUserTradesAsync(new GateFuturesUserTradeTimeRangeQueryRequest { RequestMicroseconds = enabled });
        long? expected = enabled ? 1793582374123456 : null;
        Assert.Equal(expected, Assert.Single(trades.Data!).CreateTimeMicroseconds);
        Assert.Equal(expected, Assert.Single(fills.Data!).CreateTimeMicroseconds);
        Assert.Equal(expected, Assert.Single(range.Data!).CreateTimeMicroseconds);
        Assert.All(handler.Requests, r =>
        {
            Assert.DoesNotContain("timeUnit", r.RequestUri.Query);
            Assert.Equal(enabled, r.Headers.ContainsKey("timeUnit"));
            if (enabled) Assert.Equal("microsecond", Assert.Single(r.Headers["timeUnit"]));
        });
        Assert.False(handler.Requests[0].Headers.ContainsKey("SIGN"));
        Assert.All(handler.Requests.Skip(1), r => Assert.Contains("SIGN", r.Headers.Keys));
        await api.GetTradesAsync("BTC_USD1");
        Assert.DoesNotContain("timeUnit", handler.Requests.Last().Headers.Keys);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(false, GateFuturesTimeInForce.GoodTillCancelled)]
    [InlineData(true, GateFuturesTimeInForce.ImmediateOrCancel)]
    [InlineData(true, GateFuturesTimeInForce.FillOrKill)]
    public async Task Individual_standard_and_bbo_orders_preserve_rpi_instruction(bool? access, GateFuturesTimeInForce? tif)
    {
        var handler = Handler("""{"id":1,"reduce_only":true,"is_reduce_only":false}""");
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var order = await api.PlaceOrderAsync(new GateFuturesOrderRequest { Contract = "BTC_USDT", Size = 1, Price = 10, TimeInForce = tif, RpiTakerAccess = access });
        Assert.True(order.Data!.ReduceOnly);
        Assert.False(order.Data.IsReduceOnly);
        await api.PlaceBboOrderAsync(new GateFuturesBboOrderRequest { Contract = "BTC_USDT", Size = 1, Level = 1, Direction = GateFuturesBboDirection.Buy, TimeInForce = tif, RpiTakerAccess = access });
        Assert.All(handler.Requests, r =>
        {
            var body = JObject.Parse(r.Content);
            Assert.Equal(access.HasValue, body.ContainsKey("rpi_taker_access"));
            Assert.Equal(access, body["rpi_taker_access"]?.Value<bool>());
        });
    }

    [Fact]
    public async Task Invalid_rpi_instructions_are_never_silently_dropped_or_rewritten()
    {
        var handler = Handler("{}");
        using var client = Client(handler);
        var api = client.Futures.USDT;
        var order = new GateFuturesOrderRequest { Contract = "BTC_USDT", Size = 1, Price = 10, RpiTakerAccess = true };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceOrderAsync(order));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceOrderAsync(order with { Price = 0, TimeInForce = GateFuturesTimeInForce.FillOrKill }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceOrdersAsync(new[] { order with { TimeInForce = GateFuturesTimeInForce.ImmediateOrCancel } }));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.PlaceBboOrderAsync(new GateFuturesBboOrderRequest { Contract = "BTC_USDT", Size = 1, Direction = GateFuturesBboDirection.Sell, Level = 2, RpiTakerAccess = true }));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Rpi_books_have_distinct_depth_formats_and_are_public()
    {
        var handler = new RecordingHttpMessageHandler(r => Response(r.RequestUri.AbsolutePath.Contains("/spot/")
            ? """{"asks":[],"bids":[["10.5","2.75"]],"id":9007199254740993}"""
            : """{"asks":[{"p":"12.5","s":"0.15"}],"bids":[]}"""));
        using var client = Client(handler);
        var spot = await client.Spot.GetRpiOrderBookAsync("BTC_USDT", 0.01m, 3, true);
        var futures = await client.Futures.USDT.GetRpiOrderBookAsync("BTC_USDT", 0, 5, false);
        Assert.Equal(9007199254740993, spot.Data!.Id);
        Assert.Equal(2.75m, Assert.Single(spot.Data.Bids).Quantity);
        Assert.Equal(0.15m, Assert.Single(futures.Data!.Asks).Size);
        Assert.Null(futures.Data.Id);
        Assert.Equal("/api/v4/spot/rpi_order_book", handler.Requests[0].RequestUri.AbsolutePath);
        Assert.Contains("currency_pair=BTC_USDT", handler.Requests[0].RequestUri.Query);
        Assert.Contains("interval=0.01", handler.Requests[0].RequestUri.Query);
        Assert.Contains("with_id=true", handler.Requests[0].RequestUri.Query);
        Assert.Contains("with_id=false", handler.Requests[1].RequestUri.Query);
        Assert.All(handler.Requests, r => Assert.DoesNotContain("SIGN", r.Headers.Keys));
    }

    private static HttpResponseMessage Response(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static RecordingHttpMessageHandler Handler(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => Response(json, status));

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });
        client.SetApiCredentials("key", "secret");
        return client;
    }
}

using ApiSharp.Models;
using Gate.IO.Api.Futures;
using Gate.IO.Api.Spot;
using Gate.IO.Api.TradFi;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests;

[Trait("Category", "Contract")]
public class OrderIdentityTests
{
    private const long Id = 9007199254740993;
    private const string Order = """{"id":"9007199254740993","text":"t-ref"}""";
    private const string Trail = """{"code":0,"data":{"order":{"id":"9007199254740993","text":"t-ref"}}}""";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Single_order_reads_withhold_mismatches_and_writes_keep_the_returned_id(bool raw)
    {
        var handler = Handler(Order);
        using var client = Client(handler, raw);
        var futures = client.Futures.USDT;
        Assert.True((await futures.GetOrderAsync(Id)).Success);
        Assert.True((await client.Spot.GetOrderAsync("BTC_USDT", clientOrderId: "t-ref")).Success);
        Rejected(await futures.GetOrderAsync(42));
        Rejected(await client.Spot.GetOrderAsync("BTC_USDT", clientOrderId: "t-REF"));
        Assert.Equal(Id, Unconfirmed(await futures.AmendOrderAsync(42, price: 1)).OrderId);
        Assert.Equal(Id, Unconfirmed(await futures.CancelOrderAsync(clientOrderId: "t-other")).OrderId);
        Assert.Equal(Id, Unconfirmed(await client.Spot.AmendOrderAsync("BTC_USDT", 42, price: 1)).OrderId);
        Assert.Equal(Id, Unconfirmed(await client.Spot.CancelOrderAsync("BTC_USDT", clientOrderId: "t-other")).OrderId);
        Assert.Equal(8, handler.Requests.Count);
    }

    [Fact]
    public async Task Futures_text_replacement_needs_a_stable_numeric_target()
    {
        var handler = Handler(Order);
        using var client = Client(handler, false);
        var api = client.Futures.USDT;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.AmendOrderAsync(clientOrderId: "t-old", text: "t-ref"));
        Assert.Empty(handler.Requests);
        Assert.True((await api.AmendOrderAsync(Id, text: "t-ref")).Success);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"id":0}""")]
    [InlineData("""{"id":41,"id":42}""")]
    [InlineData("""{"id":41,"Id":42}""")]
    [InlineData("""{"id":" 42"}""")]
    [InlineData("""{"id":42}{"id":43}""")]
    public async Task Single_order_identity_must_be_unambiguous(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.Spot.GetOrderAsync("BTC_USDT", 42));
            Rejected(await client.Futures.USDT.GetOrderAsync(42));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Trail_checks_the_numeric_or_text_target(bool raw)
    {
        var handler = Handler(Trail);
        using var client = Client(handler, raw);
        var api = client.Futures.USDT;
        Assert.True((await api.CancelTrailOrderAsync("t-ref")).Success);
        Assert.True((await api.GetTrailOrderAsync(Id)).Success);
        Rejected(await api.GetTrailOrderAsync(41));
        Assert.Equal(Id, Unconfirmed(await api.CancelTrailOrderAsync(41)).OrderId);
        Assert.Equal(Id, Unconfirmed(await api.CancelTrailOrderAsync("T-REF")).OrderId);
        Assert.Equal(Id, Unconfirmed(await api.UpdateTrailOrderAsync(new GateFuturesTrailOrderUpdateRequest { OrderId = 41 })).OrderId);
        Assert.Equal(6, handler.Requests.Count);
    }

    [Theory]
    [InlineData("""{"code":7,"code":0,"data":{"order":{"id":41}}}""")]
    [InlineData("""{"code":0,"data":{"order":{"id":"99","id":"41"}}}""")]
    [InlineData("""{"code":0,"data":{"order":{"id":"99","Id":"41"}}}""")]
    [InlineData("""{"code":0,"data":{"order":{"id":41,"Text":"other"}}}""")]
    public async Task Conflicting_trail_fields_never_confirm_cancellation(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.Futures.USDT.CancelTrailOrderAsync(41));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CrossEx_accepts_either_exact_reference_and_does_not_guess_by_format(bool raw)
    {
        var handler = Handler("""{"order_id":"987","text":"123"}""");
        using var client = Client(handler, raw);
        var api = client.CrossEx;
        Assert.True((await api.CancelPredictionOrderAsync("123")).Success);
        Assert.True((await api.GetPredictionOrderAsync("987")).Success);
        Assert.True((await api.GetPredictionOrderAsync("123")).Success);
        Assert.True((await api.UpdateOrderAsync("987", 1)).Success);
        Rejected(await api.GetPredictionOrderAsync("other"));
        Assert.Equal("987", Unconfirmed(await api.CancelPredictionOrderAsync("other")).OrderId);
        Assert.Equal("987", Unconfirmed(await api.UpdateOrderAsync("other", 1)).OrderId);
        Assert.Equal("987", Unconfirmed(await api.CancelOrderAsync("other")).OrderId);
        Assert.Equal(8, handler.Requests.Count);

        using var normal = Client(Handler(JsonFixture.Read("Docs/CrossEx/order.success.json")), raw);
        Assert.True((await normal.CrossEx.GetOrderAsync("t-cross-order")).Success);
        Rejected(await normal.CrossEx.GetOrderAsync("t-CROSS-order"));
    }

    [Theory]
    [InlineData("""{"order_id":"1","Order_Id":"2","text":""}""")]
    [InlineData("""{"order_id":"1","order_id":"2","text":""}""")]
    [InlineData("""{"order_id":"2","text":"1","Text":"2"}""")]
    public async Task Ambiguous_cross_ex_receipts_are_unusable(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.CrossEx.CancelPredictionOrderAsync("2"));
            Rejected(await client.CrossEx.GetPredictionOrderAsync("2"));
            Rejected(await client.CrossEx.CancelOrderAsync("2"));
        }
    }

    [Theory]
    [InlineData("""{"data":{"list":[{"order_id":41},{"order_id":42}]}}""")]
    [InlineData("""{"data":{"list":[{"deal_id":41}]}}""")]
    [InlineData("""{"data":{"list":[{"order_id":42,"Order_Id":41}]}}""")]
    [InlineData("""{"data":{"list":[{"order_id":42,"order_id":41}]}}""")]
    [InlineData("""{"data":{"list":[null]}}""")]
    [InlineData("""{"data":{}}""")]
    public async Task Stock_never_returns_a_page_with_unidentified_or_unrelated_executions(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.Stock.GetOrderDealsAsync(41));
        }
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""[{"deal_id":83,"order_id":"41"},{"deal_id":84,"order_id":41}]""")]
    public async Task Stock_accepts_empty_or_matching_execution_pages(string list)
    {
        using var client = Client(Handler("{\"data\":{\"list\":" + list + "}}"), true);
        Assert.True((await client.Stock.GetOrderDealsAsync(41)).Success);
    }

    [Theory]
    [InlineData("""{"data":{"log_id":88,"order_id":77}}""")]
    [InlineData("""{"data":{"order_id":77}}""")]
    [InlineData("""{"data":{"log_id":77,"order_id":0}}""")]
    [InlineData("""{"data":{"log_id":77,"order_id":" 82"}}""")]
    [InlineData("""{"data":{"log_id":78,"log_id":77}}""")]
    [InlineData("""{"data":{"log_id":78,"Log_Id":77}}""")]
    public async Task Tradfi_cannot_substitute_an_order_id_for_a_log_id(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.TradFi.GetOrderByLogIdAsync(77));
        }
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"data":{}}""")]
    [InlineData("""{"data":{"id":"0"}}""")]
    [InlineData("""{"data":{"id":"-1"}}""")]
    [InlineData("""{"data":{"id":"1","id":"2"}}""")]
    [InlineData("""{"data":{"id":"1","Id":"2"}}""")]
    public async Task Tradfi_submission_requires_a_positive_unambiguous_task_id(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            Rejected(await client.TradFi.PlaceOrderAsync("EURUSD", GateTradFiOrderSide.Buy, 1, GateTradFiOrderPriceType.Trigger, 1));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Tradfi_keeps_mismatched_update_data_and_requires_only_log_id_on_lookup(bool raw)
    {
        var handler = Handler("""{"data":{"order_id":42,"symbol":"EURUSD","state":"1","price":"2","price_tp":"1.5","price_sl":"0.8","volume":"1"}}""");
        using var client = Client(handler, raw);
        Assert.Equal(42, Unconfirmed(await client.TradFi.UpdateOrderAsync(1, 2m, 1.5m, 0.8m)).OrderId);
        Assert.True((await client.TradFi.UpdateOrderAsync(42, 2m, 1.5m, 0.8m)).Success);
        Assert.Equal(2, handler.Requests.Count);
        using var lookup = Client(Handler("""{"data":{"log_id":77}}"""), raw);
        var result = await lookup.TradFi.GetOrderByLogIdAsync(77);
        Assert.True(result.Success);
        Assert.Null(result.Data.OrderId);
    }

    [Theory]
    [InlineData("""[{"id":"2","text":"t-second"},{"order_id":1}]""", true)]
    [InlineData("""[{"order_id":1},{"id":2,"order_id":"2","text":"t-second"}]""", true)]
    [InlineData("""[{"id":1}]""", false)]
    [InlineData("""[{"id":1,"text":"t-second"},{"id":2,"text":"t-second"}]""", false)]
    [InlineData("""[{"id":2,"text":"t-second"},{"id":1,"text":"t-second"}]""", false)]
    [InlineData("""[{"id":1},{"id":2,"text":"t-second"},{"id":3}]""", false)]
    [InlineData("""[{"id":1},{"id":1,"text":"t-second"}]""", false)]
    [InlineData("""[{"id":1,"order_id":7},{"id":2,"text":"t-second"}]""", false)]
    [InlineData("""[{"id":1},{"id":2,"text":"t-other"}]""", false)]
    public async Task Batch_amendments_match_once_per_target_regardless_of_response_order(string json, bool valid)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(json);
            using var client = Client(handler, raw);
            var result = await client.Spot.AmendOrdersAsync([
                new GateSpotAmendRequest { Symbol = "BTC_USDT", OrderId = 1, Price = "1" },
                new GateSpotAmendRequest { Symbol = "ETH_USDT", ClientOrderId = "t-second", Amount = "1" }
            ]);
            Assert.Equal(valid, result.Success);
            Assert.NotNull(result.Data);
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Order_validation_does_not_round_decimal_response_values(bool raw)
    {
        const decimal amount = 0.1234567890123456789012345678m;
        const string row = """{"id":"41","amount":"0.1234567890123456789012345678"}""";
        var timed = row.Replace("{", "{\"create_time\":1514764800.125,");
        using var spot = Client(Handler(timed), raw);
        var order = (await spot.Spot.GetOrderAsync("BTC_USDT", 41)).Data;
        Assert.Equal(amount, order.Amount);
        Assert.Equal(125, order.CreateTime.Millisecond);
        using var trail = Client(Handler("{\"code\":0,\"data\":{\"order\":" + row + "}}"), raw);
        Assert.Equal(amount, (await trail.Futures.USDT.GetTrailOrderAsync(41)).Data.Amount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Ambiguous_amounts_cannot_change_during_reconciliation(bool raw)
    {
        const string row = """{"id":"41","amount":0.1234567890123456789012345678}""";
        using var trail = Client(Handler("{\"code\":0,\"data\":{\"order\":" + row + "}}"), raw);
        Rejected(await trail.Futures.USDT.GetTrailOrderAsync(41));

        foreach (var json in new[] { row, """{"id":"41","amount":"1,00"}""", """{"id":"41","filled_total":"1e-60"}""" })
        {
            var handler = Handler(json);
            using var client = Client(handler, raw);
            Rejected(await client.Spot.GetOrderAsync("BTC_USDT", 41));
            Rejected(await client.Spot.AmendOrderAsync("BTC_USDT", 41, price: 1));
            Rejected(await client.Spot.CancelOrderAsync("BTC_USDT", 41));
            Assert.Equal(3, handler.Requests.Count);
            var batch = Handler("[" + json + "]");
            using var batchClient = Client(batch, raw);
            Rejected(await batchClient.Spot.AmendOrdersAsync([new GateSpotAmendRequest { Symbol = "BTC_USDT", OrderId = 41, Price = "1" }]));
            Assert.Single(batch.Requests);
        }
    }

    [Fact]
    public async Task Trail_cancellation_cannot_target_two_references()
    {
        var handler = Handler(Trail);
        using var client = Client(handler, false);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Futures.USDT.CancelTrailOrderAsync(
            new GateFuturesTrailOrderCancelRequest { OrderId = Id, ClientOrderId = "other" }));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CrossEx_does_not_normalize_a_reference_before_comparing_it(bool raw)
    {
        using var client = Client(Handler("""{"order_id":"0007","text":"ref"}"""), raw);
        Rejected(await client.CrossEx.GetPredictionOrderAsync("7"));
        Assert.True((await client.CrossEx.GetPredictionOrderAsync("0007")).Success);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Batch_correlation_never_turns_a_per_item_rejection_into_a_successful_item(bool raw)
    {
        const string json = """[{"order_id":"1","succeeded":false,"label":"ORDER_NOT_FOUND","message":"missing"}]""";
        using var client = Client(Handler(json), raw);
        var batch = await client.Spot.AmendOrdersAsync([
            new GateSpotAmendRequest { Symbol = "BTC_USDT", OrderId = 1, Price = "1" }
        ]);
        var row = Assert.Single(batch.Data);
        Assert.False(row.Succeeded);
        Assert.Equal("ORDER_NOT_FOUND", row.ErrorLabel);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Business_errors_take_precedence_over_matching_ids(bool raw)
    {
        using var client = Client(Handler("""{"code":7,"message":"denied","data":{"log_id":77,"order":{"id":"77"}}}"""), raw);
        var log = await client.TradFi.GetOrderByLogIdAsync(77);
        Rejected(log);
        Assert.Equal(7, log.Error!.Code);
        var trail = await client.Futures.USDT.GetTrailOrderAsync(77);
        Rejected(trail);
        Assert.Equal(7, trail.Error!.Code);
    }

    private static T Unconfirmed<T>(RestCallResult<T> result) where T : class
    {
        Assert.False(result.Success);
        Assert.Null(result.Error!.Data);
        Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
        return Assert.IsType<T>(result.Data);
    }

    private static void Rejected<T>(RestCallResult<T> result) where T : class
    {
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
    }

    private static RecordingHttpMessageHandler Handler(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }
}

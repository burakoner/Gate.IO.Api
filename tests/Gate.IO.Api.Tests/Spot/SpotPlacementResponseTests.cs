using ApiSharp.Models;
using Gate.IO.Api.Spot;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.Spot;

[Trait("Category", "Contract")]
public class SpotPlacementResponseTests
{
    private static GateSpotOrderRequest Order(string? text = "t-one") => new()
    {
        Symbol = "BTC_USDT", ClientOrderId = text, Account = GateSpotAccountType.Unified,
        Type = GateSpotOrderType.Limit, Side = GateSpotOrderSide.Buy, Amount = 0.001m, Price = 65000,
    };

    private static GateRestApiClient Client(string json, bool raw, out RecordingHttpMessageHandler handler,
        HttpStatusCode? status = null, Action? sent = null)
    {
        handler = new(request =>
        {
            sent?.Invoke();
            var batch = request.RequestUri.AbsolutePath.EndsWith("/batch_orders", StringComparison.Ordinal);
            return new HttpResponseMessage(status ?? (batch ? HttpStatusCode.OK : HttpStatusCode.Created))
                { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Unconfirmed<T>(RestCallResult<T> result, RecordingHttpMessageHandler handler,
        HttpStatusCode status, bool raw, string json) where T : class
    {
        Assert.Single(handler.Requests);
        Assert.False(result.Success);
        Assert.Equal(status, result.Response!.StatusCode);
        Assert.Null(result.Error!.Data);
        Assert.DoesNotContain("secret-detail", result.Error.ToString());
        if (raw) Assert.Equal(json, result.Raw);
        else Assert.True(string.IsNullOrEmpty(result.Raw));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("""{"order_id":"1"}""")]
    [InlineData("""{"id":0}""")]
    [InlineData("""{"id":-1}""")]
    [InlineData("""{"id":1.0}""")]
    [InlineData("""{"id":" 1"}""")]
    [InlineData("""{"id":"1\u0000"}""")]
    [InlineData("""{"id":"9223372036854775808"}""")]
    [InlineData("""{"id":"1","id":"2"}""")]
    [InlineData("""{"id":"1","Id":"2"}""")]
    [InlineData("""{"id":"1","text":1}""")]
    [InlineData("""{"id":"1","id\u0000":"2"}""")]
    [InlineData("""{"id":"1","trade_quote":2}""")]
    [InlineData("""{"id":"1","amount":"1,00"}""")]
    [InlineData("""{"id":"1","price":"65000.00000000000000000000000001"}""")]
    [InlineData("""{"id":"1","order_id":"2"}""")]
    [InlineData("""{"id":"1","succeeded":false}""")]
    [InlineData("""{"id":"1","success":false}""")]
    [InlineData("""{"id":"1","label":"ORDER_REJECTED"}""")]
    [InlineData("""{"id":"1","message":"secret-detail"}""")]
    [InlineData("""{"id":"1","error":"secret-detail"}""")]
    [InlineData("""{"id":"1","code":2}""")]
    [InlineData("""{"id":"1","data":{"id":"2"}}""")]
    [InlineData("""{"id":"1"}{"id":"2"}""")]
    public async Task Invalid_single_ack_never_confirms_or_returns_an_order(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Spot.PlaceOrderAsync(Order(null));
            Unconfirmed(result, handler, HttpStatusCode.Created, raw, json);
            Assert.Null(result.Data);
        }
    }

    [Theory]
    [InlineData("""{"id":"9007199254740993"}""")]
    [InlineData("""{"id":"9007199254740993","text":null}""")]
    [InlineData("""{"id":"9007199254740993","text":"t-ONE"}""")]
    [InlineData("""{"id":"9007199254740993","text":"t-one\u0000"}""")]
    public async Task Missing_or_different_reference_retains_verified_id_only_for_reconciliation(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Spot.PlaceOrderAsync(Order());
            Unconfirmed(result, handler, HttpStatusCode.Created, raw, json);
            Assert.Equal(9007199254740993, result.Data.OrderId);
        }
    }

    [Theory]
    [InlineData("currency_pair", "ETH_USDT")]
    [InlineData("side", "sell")]
    [InlineData("account", "spot")]
    [InlineData("type", "market")]
    [InlineData("trade_quote", "USDT")]
    public async Task Order_details_must_not_contradict_the_submitted_order(string field, string value)
    {
        foreach (var raw in new[] { false, true })
        {
            var row = new JObject { ["id"] = 1, ["text"] = "t-one", [field] = value };
            var order = Order() with { TradeQuote = "USDC" };
            var json = row.ToString(Formatting.None);
            using var client = Client(json, raw, out var handler);
            var single = await client.Spot.PlaceOrderAsync(order);
            Unconfirmed(single, handler, HttpStatusCode.Created, raw, json);
            Assert.Equal(1, single.Data.OrderId);

            row["succeeded"] = true;
            json = new JArray(row).ToString(Formatting.None);
            using var batchClient = Client(json, raw, out var calls);
            var batch = await batchClient.Spot.PlaceOrdersAsync([order]);
            Unconfirmed(batch, calls, HttpStatusCode.OK, raw, json);
            Assert.Equal(1, Assert.Single(batch.Data).Id);
        }
    }

    [Theory]
    [InlineData(GateSpotActionMode.Acknowledge)]
    [InlineData(GateSpotActionMode.Result)]
    [InlineData(GateSpotActionMode.Full)]
    public async Task Valid_single_modes_preserve_partial_and_full_responses(GateSpotActionMode mode)
    {
        var json = mode switch
        {
            GateSpotActionMode.Acknowledge => """{"id":"9223372036854775807","text":"t-abc123","amend_text":"test2"}""",
            GateSpotActionMode.Result => """{"id":12332324,"text":"t-abc123","status":"cancelled","create_time":1548000000.125,"left":"0.0005","filled_total":0.1234567890123456789012345678}""",
            _ => JsonFixture.Read("Docs/Spot/order.success.json"),
        };
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Spot.PlaceOrderAsync(Order("t-abc123") with { ActionMode = mode, TradeQuote = "USDC" });
            Assert.True(result.Success, result.Error?.ToString());
            Assert.Single(handler.Requests);
            if (mode == GateSpotActionMode.Acknowledge) Assert.Equal(long.MaxValue, result.Data.OrderId);
            if (mode == GateSpotActionMode.Result)
            {
                Assert.Equal(125, result.Data.CreateTime.Millisecond);
                Assert.Equal(0.1234567890123456789012345678m, result.Data.FilledTotal);
            }
            if (mode == GateSpotActionMode.Full) Assert.Equal("67000", result.Data.StopProfit.TriggerPrice);
        }
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[null]")]
    [InlineData("""[{"text":"t-one","id":1}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":null}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"amount":"0,001"}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":2,"label":"ERROR"}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":"true"}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"succeeded":false}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"Succeeded":false}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"success":false}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"message":"secret-detail"}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true,"label":"ERROR"}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":false,"label":7}]""")]
    [InlineData("""[{"text":"t-one","succeeded":true}]""")]
    [InlineData("""[{"text":"t-one","id":1,"order_id":2,"succeeded":true}]""")]
    [InlineData("""[{"text":"t-one","id":1,"order_id":0,"succeeded":true}]""")]
    [InlineData("""[{"text":"t-one","order_id":"9223372036854775808","succeeded":true}]""")]
    [InlineData("""[{"text":"t-one","id":1.0,"succeeded":true}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true},{}]""")]
    [InlineData("""[{"text":"t-one","id":1,"succeeded":true}][]""")]
    public async Task Malformed_batch_never_returns_a_partial_list(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Spot.PlaceOrdersAsync([Order()]);
            Unconfirmed(result, handler, HttpStatusCode.OK, raw, json);
            Assert.Null(result.Data);
        }
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""[{"id":1,"succeeded":true,"text":"t-one"}]""")]
    [InlineData("""[{"id":1,"succeeded":true},{"id":2,"succeeded":true,"text":"t-two"}]""")]
    [InlineData("""[{"id":1,"succeeded":true,"text":"t-one"},{"id":2,"succeeded":true,"text":"t-TWO"}]""")]
    [InlineData("""[{"id":1,"succeeded":true,"text":"t-one"},{"id":2,"succeeded":true,"text":"t-one"}]""")]
    [InlineData("""[{"id":1,"succeeded":true,"text":"t-one"},{"order_id":"01","succeeded":true,"text":"t-two"}]""")]
    [InlineData("""[{"id":1,"succeeded":true,"text":"t-one"},{"text":"t-two","succeeded":false},{"text":"t-three","succeeded":false}]""")]
    public async Task Unmatched_batch_returns_all_readable_rows_with_an_error(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Spot.PlaceOrdersAsync([Order(), Order("t-two")]);
            Unconfirmed(result, handler, HttpStatusCode.OK, raw, json);
            Assert.Equal(JArray.Parse(json).Count, result.Data.Count);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Batch_matches_by_reference_in_server_order_and_preserves_rejections(bool raw)
    {
        const string json = """
            [{"text":"t-three","succeeded":false,"label":"BALANCE_NOT_ENOUGH","message":"Insufficient funds"},
             {"text":"t-two","succeeded":true,"order_id":"9007199254740993","currency_pair":"ETH_USDT"},
             {"text":"t-one","succeeded":true,"id":42,"order_id":"42","label":"","message":""}]
            """;
        var one = Order();
        using var client = Client(json, raw, out var handler, sent: () => one.ClientOrderId = "t-changed");
        var result = await client.Spot.PlaceOrdersAsync([one, Order("t-two") with { Symbol = "ETH_USDT" }, Order("t-three")]);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Single(handler.Requests);
        Assert.False(result.Data[0].Succeeded);
        Assert.Equal("BALANCE_NOT_ENOUGH", result.Data[0].ErrorLabel);
        Assert.Equal(9007199254740993, result.Data[1].OrderId);
        Assert.True(result.Data[2].Succeeded);
        Assert.Equal(42, result.Data[2].Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Documented_batch_row_can_confirm_placement_without_confirming_fill(bool raw)
    {
        var json = JsonFixture.Read("Docs/Spot/batch_orders.success.json");
        using var client = Client(json, raw, out var handler);
        var result = await client.Spot.PlaceOrdersAsync([Order("t-123456") with
        {
            Account = GateSpotAccountType.Spot, Symbol = "ETC_BTC", Amount = 1, Price = 5.00032m,
        }]);
        Assert.True(result.Success, result.Error?.ToString());
        var row = Assert.Single(result.Data);
        Assert.True(row.Succeeded);
        Assert.Equal(12332324, row.OrderId);
        Assert.Equal(GateSpotOrderStatus.Cancelled, row.Status);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Single_matches_original_order_even_if_caller_changes_it_after_dispatch(bool raw)
    {
        var order = Order();
        using var client = Client("""{"id":1,"text":"t-one","side":"buy","currency_pair":"BTC_USDT"}""", raw, out var handler, sent: () =>
        {
            order.Side = GateSpotOrderSide.Sell;
            order.ClientOrderId = "t-changed";
        });
        Assert.True((await client.Spot.PlaceOrderAsync(order)).Success);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"0\"")]
    [InlineData("\"65000.5\"")]
    public async Task Market_price_is_not_a_submitted_limit(string price)
    {
        var json = "{\"id\":\"123\",\"price\":" + price + ",\"amount\":\"1.00\",\"left\":\"0.25\"}";
        using var client = Client(json, false, out var handler);
        var result = await client.Spot.PlaceOrderAsync(Order(null) with { Type = GateSpotOrderType.Market, Amount = 1, Price = null });
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(0.25m, result.Data.Left);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Duplicate_batch_reference_is_rejected_before_http()
    {
        using var client = Client("[]", false, out var handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([Order(), Order() with { Symbol = "ETH_USDT" }]));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Http_error_is_not_reinterpreted_as_a_success_or_retried(bool raw)
    {
        using var client = Client("""{"label":"INVALID_PARAM_VALUE","message":"invalid order"}""", raw, out var handler, HttpStatusCode.BadRequest);
        var result = await client.Spot.PlaceOrderAsync(Order());
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.BadRequest, result.Response!.StatusCode);
        Assert.Single(handler.Requests);
    }
}

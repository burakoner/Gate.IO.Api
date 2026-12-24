using Gate.IO.Api.Futures;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.Futures;

[Trait("Category", "Contract")]
public class FuturesTrailInstructionTests
{
    private const string Order = """{"code":0,"data":{"order":{"id":"41","text":"t-ref"}}}""";
    private const string Batch = """{"code":0,"data":{"orders":[]}}""";

    private static GateRestApiClient Client(string json, out RecordingHttpMessageHandler handler, bool raw = false)
    {
        handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    [Theory]
    [InlineData("""{"OrderId":41,"OrderId":42,"Amount":"3"}""")]
    [InlineData("""{"OrderId":41,"orderId":42}""")]
    [InlineData("""{"OrderId":41,"ActivationPrice":"50","ActivationPrice":"0"}""")]
    [InlineData("""{"OrderId":41,"ActivationPrice":"50","activationPrice":"0"}""")]
    [InlineData("""{"OrderId":41,"activation_price":"50","Amount":3}""")]
    [InlineData("""{"OrderId":41,"IsGreaterThanOrEqual":-1}""")]
    [InlineData("""{"OrderId":41,"IsGreaterThanOrEqual":"false"}""")]
    [InlineData("""{"OrderId":41,"PriceType":"Latest, Index"}""")]
    [InlineData("""{"OrderId":41,"PriceType":"0"}""")]
    [InlineData("""{"OrderId":41,"PriceType":true}""")]
    [InlineData("""{"OrderId":41,"PriceType":1.5}""")]
    [InlineData("""{"OrderId":41,"PriceType":4}""")]
    [InlineData("""{"OrderId":41,"PriceOffset":0.12345678901234567890123456789}""")]
    [InlineData("""{"OrderId":41,"PriceOffset":false}""")]
    [InlineData("""{"OrderId":41,"PriceOffset":"1%","price_offset":"5%"}""")]
    [InlineData("""{"OrderId":" 41","Amount":2}""")]
    [InlineData("""{"OrderId":"+41","Amount":2}""")]
    [InlineData("""{"OrderId":0,"Amount":2}""")]
    [InlineData("""{"Amount":2}""")]
    public void Reject_ambiguous_or_coerced_amendments_on_load(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(json));

    [Theory]
    [InlineData("""{"OrderId":41,"OrderId":42}""")]
    [InlineData("""{"OrderId":41,"ORDERID":42}""")]
    [InlineData("""{"OrderId":41,"text":"t-other"}""")]
    [InlineData("""{"ClientOrderId":"t-ref","clientorderid":"t-other"}""")]
    [InlineData("""{"ClientOrderId":123}""")]
    [InlineData("""{"ClientOrderId":false}""")]
    [InlineData("""{"OrderId":"+41"}""")]
    [InlineData("""{"OrderId":"-1"}""")]
    public void Never_turn_a_saved_cancellation_into_a_different_target(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderCancelRequest>(json));

    [Theory]
    [InlineData("""{"related_position":1}""")]
    [InlineData("""{"Contract":"BTC_USDT","Contract":null}""")]
    [InlineData("""{"Contract":"BTC_USDT","contract":"ETH_USDT"}""")]
    [InlineData("""{"Contract":"BTC_USDT","RelatedPosition":1,"RelatedPosition":null}""")]
    [InlineData("""{"RelatedPosition":true}""")]
    [InlineData("""{"RelatedPosition":"1"}""")]
    [InlineData("""{"RelatedPosition":1.8}""")]
    [InlineData("""{"Contract":123}""")]
    [InlineData("""{"OrderId":41}""")]
    public void Never_drop_or_coerce_a_saved_batch_filter(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrdersCancelRequest>(json));

    [Fact]
    public async Task An_empty_filter_cannot_silently_cancel_every_trail_order()
    {
        using var client = Client(Batch, out var handler);
        var api = client.Futures.USDT;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CancelTrailOrdersAsync());
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CancelTrailOrdersAsync(new GateFuturesTrailOrdersCancelRequest()));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CancelTrailOrdersAsync("", 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CancelTrailOrdersAsync("BTC_USDT", 0));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(0, false, "", "0")]
    [InlineData(1, true, "0.1%", "50.5")]
    [InlineData(2, false, "0.1", null)]
    [InlineData(3, true, null, null)]
    public async Task Update_snapshot_preserves_intent_through_the_signed_body(int source, bool direction, string? offset, string? activation)
    {
        var original = new GateFuturesTrailOrderUpdateRequest
        {
            OrderId = 41, Amount = -0.1234567890123456789012345678m,
            ActivationPrice = activation == null ? null : decimal.Parse(activation, System.Globalization.CultureInfo.InvariantCulture),
            IsGreaterThanOrEqual = direction, PriceType = (GateFuturesTrailPriceType)source, PriceOffset = offset,
        };
        var json = JsonConvert.SerializeObject(original);
        Assert.Equal(JTokenType.Integer, JObject.Parse(json)["PriceType"]!.Type);
        var saved = JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(json)!;
        Assert.Equal(original, saved);
        using var client = Client(Order, out var handler);
        Assert.True((await client.Futures.USDT.UpdateTrailOrderAsync(saved)).Success);
        var call = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, call.Method);
        Assert.EndsWith("/trail/update", call.RequestUri.AbsolutePath);
        Assert.Contains("SIGN", call.Headers.Keys);
        var expected = new JObject
        {
            ["id"] = 41, ["amount"] = "-0.1234567890123456789012345678",
            ["price_type"] = source, ["is_gte_str"] = direction ? "true" : "false",
        };
        if (activation != null) expected["activation_price"] = activation;
        if (offset != null) expected["price_offset"] = offset;
        Assert.True(JToken.DeepEquals(expected, JObject.Parse(call.Content)), call.Content);
    }

    [Fact]
    public async Task Filtered_and_explicit_unfiltered_calls_have_distinct_required_bodies()
    {
        using var client = Client(Batch, out var handler);
        var api = client.Futures.USD1;
        var saved = JsonConvert.DeserializeObject<GateFuturesTrailOrdersCancelRequest>(
            """{"Contract":"BTC_USD1","RelatedPosition":2}""")!;
        Assert.True((await api.CancelTrailOrdersAsync(saved)).Success);
        Assert.True((await api.CancelTrailOrdersAsync("BTC_USD1")).Success);
        Assert.True((await api.CancelTrailOrdersAsync(relatedPosition: 1)).Success);
        Assert.True((await api.CancelAllTrailOrdersAsync()).Success);
        Assert.Equal(4, handler.Requests.Count);
        var expected = new[] { """{"contract":"BTC_USD1","related_position":2}""", """{"contract":"BTC_USD1"}""", """{"related_position":1}""", "{}" };
        for (var i = 0; i < expected.Length; i++)
        {
            var request = handler.Requests[i];
            Assert.EndsWith("/usd1/autoorder/v1/trail/stop_all", request.RequestUri.AbsolutePath);
            Assert.Contains("SIGN", request.Headers.Keys);
            Assert.True(JToken.DeepEquals(JObject.Parse(expected[i]), JObject.Parse(request.Content)));
        }
    }

    [Theory]
    [InlineData("""{"OrderId":"9223372036854775807","ClientOrderId":null}""", """{"id":9223372036854775807}""")]
    [InlineData("""{"OrderId":null,"ClientOrderId":"0041"}""", """{"text":"0041"}""")]
    [InlineData("""{"ClientOrderId":"t-ref"}""", """{"text":"t-ref"}""")]
    public async Task Cancellation_preserves_the_selected_identifier(string json, string wire)
    {
        var saved = JsonConvert.DeserializeObject<GateFuturesTrailOrderCancelRequest>(json)!;
        Assert.Equal(saved, JsonConvert.DeserializeObject<GateFuturesTrailOrderCancelRequest>(JsonConvert.SerializeObject(saved)));
        var order = new JObject { ["id"] = saved.OrderId ?? 41, ["text"] = saved.ClientOrderId };
        using var client = Client(new JObject { ["code"] = 0, ["data"] = new JObject { ["order"] = order } }.ToString(), out var handler);
        var result = await client.Futures.BTC.CancelTrailOrderAsync(saved);
        Assert.True(result.Success, result.Error?.ToString());
        var call = Assert.Single(handler.Requests);
        Assert.EndsWith("/btc/autoorder/v1/trail/stop", call.RequestUri.AbsolutePath);
        Assert.True(JToken.DeepEquals(JObject.Parse(wire), JObject.Parse(call.Content)));
    }

    [Theory]
    [InlineData("amount", "-3")]
    [InlineData("activation_price", "0")]
    [InlineData("is_gte", true)]
    [InlineData("price_type", 3)]
    [InlineData("price_offset", "1%")]
    [InlineData("price_offset", "2")]
    [InlineData("settle", "btc")]
    public async Task Valid_but_conflicting_update_fields_preserve_reconciliation_data(string field, object value)
    {
        var root = JObject.Parse(Order);
        root["data"]!["order"]![field] = JToken.FromObject(value);
        foreach (var raw in new[] { true, false })
        {
            using var client = Client(root.ToString(), out var handler, raw);
            var result = await client.Futures.USDT.UpdateTrailOrderAsync(new()
            {
                OrderId = 41, Amount = 3, ActivationPrice = 50, IsGreaterThanOrEqual = false,
                PriceType = GateFuturesTrailPriceType.Latest, PriceOffset = "1",
            });
            Assert.False(result.Success);
            Assert.Equal(41, result.Data.OrderId);
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData("""{"id":"41","is_gte":-1}""")]
    [InlineData("""{"id":"41","price_type":"Mark"}""")]
    [InlineData("""{"id":"41","price_type":4}""")]
    [InlineData("""{"id":"41","price_offset":false}""")]
    [InlineData("""{"id":"41","reduce_only":2}""")]
    [InlineData("""{"id":"41","position_related":"true"}""")]
    [InlineData("""{"id":"41","is_dual_mode":0}""")]
    [InlineData("""{"id":"41","settle":true}""")]
    [InlineData("""{"id":"41","contract":123}""")]
    [InlineData("""{"id":"41","text":false}""")]
    [InlineData("""{"id":"41","id":"42"}""")]
    [InlineData("""{"id":"41","Id":"42"}""")]
    [InlineData("""{"id":"+41"}""")]
    public async Task Malformed_order_fields_never_produce_coerced_or_partial_write_data(string row)
    {
        foreach (var raw in new[] { false, true })
        {
            var json = "{\"code\":0,\"data\":{\"order\":" + row + ",\"orders\":[{\"id\":23}," + row + "]}}";
            using var client = Client(json, out var handler, raw);
            var api = client.Futures.USDT;
            var update = await api.UpdateTrailOrderAsync(new() { OrderId = 41, Amount = 1 });
            var stop = await api.CancelTrailOrderAsync(41);
            var batch = await api.CancelAllTrailOrdersAsync();
            Assert.False(update.Success);
            Assert.False(stop.Success);
            Assert.False(batch.Success);
            Assert.Null(update.Data);
            Assert.Null(stop.Data);
            Assert.Null(batch.Data);
            Assert.Equal(3, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("""{"id":"41","contract":"ETH_USDT"}""")]
    [InlineData("""{"id":"41","settle":"btc"}""")]
    [InlineData("""{"id":"41","position_related":false}""")]
    [InlineData("""{"id":"23"}""")]
    public async Task Reconcile_out_of_scope_or_repeated_batch_results(string extra)
    {
        var json = """{"code":0,"data":{"orders":[{"id":"23","contract":"BTC_USDT"},""" + extra + "]}}";
        using var client = Client(json, out var handler);
        var result = await client.Futures.USDT.CancelTrailOrdersAsync("BTC_USDT", 1);
        Assert.False(result.Success);
        Assert.Equal(2, result.Data.Count);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Numeric_price_source_is_stable_even_with_a_global_string_enum_writer(int value)
    {
        var settings = new JsonSerializerSettings { Converters = { new Newtonsoft.Json.Converters.StringEnumConverter() } };
        var original = new GateFuturesTrailOrderUpdateRequest { OrderId = 41, PriceType = (GateFuturesTrailPriceType)value };
        var json = JsonConvert.SerializeObject(original, settings);
        Assert.Equal(JTokenType.Integer, JObject.Parse(json)["PriceType"]!.Type);
        Assert.Equal(original, JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(json, settings));
    }

    [Theory]
    [InlineData("1.00%", "1%", 3, "3.000", 1)]
    [InlineData("1.0", "1", -2, "-2", 1)]
    [InlineData("", "1%", 0, "-2.5", 0)]
    public async Task Equivalent_echoes_and_no_change_sentinels_remain_valid(string offset, string actualOffset, int amount,
        string actualAmount, int priceType)
    {
        var row = new JObject
        {
            ["id"] = "41", ["price_offset"] = actualOffset, ["activation_price"] = "50.00",
            ["amount"] = actualAmount, ["is_gte"] = false, ["price_type"] = 1, ["settle"] = "usdt",
        };
        using var client = Client(new JObject { ["code"] = 0, ["data"] = new JObject { ["order"] = row } }.ToString(), out var handler);
        var result = await client.Futures.USDT.UpdateTrailOrderAsync(new()
        {
            OrderId = 41, PriceType = (GateFuturesTrailPriceType)priceType, Amount = amount, ActivationPrice = 50,
            PriceOffset = offset, IsGreaterThanOrEqual = false,
        });
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("price_offset", "0.1234567890123456789012345678")]
    [InlineData("price_offset", "false")]
    [InlineData("text", "41")]
    [InlineData("position_mode", "2")]
    [InlineData("pos_margin_mode", "2")]
    [InlineData("pos_margin_mode", "\"Cross\"")]
    [InlineData("pos_margin_mode", "\"invalid\"")]
    public void Saved_creation_must_not_round_an_offset_or_drop_the_selected_margin(string name, string value)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderRequest>(
            "{\"contract\":\"BTC_USDT\",\"amount\":\"1\",\"price_type\":1,\"" + name + "\":" + value + "}"));

    [Theory]
    [InlineData("cross")]
    [InlineData("isolated")]
    public async Task Creation_preserves_the_exact_offset_and_margin_selection(string margin)
    {
        const string offset = "0.1234567890123456789012345678%";
        var request = new GateFuturesTrailOrderRequest
        {
            Contract = "BTC_USDT", Amount = 1, PriceType = GateFuturesTrailPriceType.Latest, PriceOffset = offset,
            PositionMarginMode = margin == "cross" ? GateFuturesPositionMarginMode.Cross : GateFuturesPositionMarginMode.Isolated,
        };
        var saved = JsonConvert.DeserializeObject<GateFuturesTrailOrderRequest>(JsonConvert.SerializeObject(request))!;
        Assert.Equal(request, saved);
        using var client = Client("""{"code":0,"data":{"id":"41"}}""", out var handler);
        Assert.True((await client.Futures.USDT.PlaceTrailOrderAsync(saved)).Success);
        var body = JObject.Parse(Assert.Single(handler.Requests).Content);
        Assert.Equal(offset, (string?)body["price_offset"]);
        Assert.Equal(margin, (string?)body["pos_margin_mode"]);
    }
}

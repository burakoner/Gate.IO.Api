using Gate.IO.Api.TradFi;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.TradFi;

[Trait("Category", "Contract")]
public class TradFiProtectionTests
{
    private const string Order = """
        {"order_id":41,"symbol":"EURUSD","state":"1","price":"2.00","price_tp":"1.50","price_sl":"0.80","volume":"1"}
        """;

    private static GateRestApiClient Client(string json, bool raw, out RecordingHttpMessageHandler handler,
        HttpStatusCode status = HttpStatusCode.OK, bool lead = false)
    {
        handler = new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var client = new GateRestApiClient(new GateRestApiClientOptions
        {
            HttpClient = new HttpClient(handler), RawResponse = raw, TradFiLeadTrading = lead,
        });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    [Fact]
    public async Task Every_update_needs_both_choices_before_http()
    {
        using var client = Client("{}", false, out var handler);
        var api = client.TradFi;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(41, 2));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdatePositionAsync(42));
        foreach (decimal? bad in new decimal?[] { null, 0, -1 })
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(41, 2, bad, 1));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(41, 2, 1, bad));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdatePositionAsync(42, bad, 1));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdatePositionAsync(42, 1, bad));
        }
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(41, 0, 2, 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(41, -1, 2, 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdateOrderAsync(0, 1, 2, 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.UpdatePositionAsync(0, 2, 1));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"message":"denied"}""")]
    [InlineData("""{"data":null}""")]
    [InlineData("""{"data":[]}""")]
    [InlineData("""{"data":{"success":false}}""")]
    [InlineData("""{"data":{"position_id":999}}""")]
    [InlineData("""{"data":{},"success":false}""")]
    [InlineData("""{"data":{},"message":"failed"}""")]
    [InlineData("""{"data":{},"timestamp":"1"}""")]
    [InlineData("""{"data":{},"timestamp":1.1}""")]
    [InlineData("""{"data":{},"code":"0"}""")]
    [InlineData("""{"data":{},"code":7,"code":0}""")]
    [InlineData("""{"data":{},"Label":"DENIED"}""")]
    [InlineData("""{"data":null,"data":{}}""")]
    [InlineData("""{"data":{}}{}""")]
    public async Task Position_update_requires_an_unambiguous_empty_acknowledgement(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.TradFi.UpdatePositionAsync(42, 1.5m, 0.8m);
            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
            Assert.Null(result.Error!.Data);
            if (raw) Assert.Equal(json, result.Raw);
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData("price")]
    [InlineData("price_tp")]
    [InlineData("price_sl")]
    public async Task An_unexpected_price_keeps_the_order_only_for_reconciliation(string field)
    {
        var data = JObject.Parse(Order);
        data[field] = "0";
        var json = new JObject { ["data"] = data }.ToString();
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.TradFi.UpdateOrderAsync(41, 2, 1.5m, 0.8m);
            Assert.False(result.Success);
            Assert.Equal(41, result.Data.OrderId);
            Assert.Equal(0m, (decimal)JObject.FromObject(result.Data)[field]!);
            Assert.Single(handler.Requests);
            if (raw) Assert.Equal(json, result.Raw);
        }
    }

    [Theory]
    [InlineData("\"success\":false")]
    [InlineData("\"message\":\"denied\"")]
    [InlineData("\"timestamp\":false")]
    [InlineData("\"order_id\":42")]
    [InlineData("\"code\":7,\"code\":0")]
    public async Task Conflicting_envelope_cannot_confirm_an_order_update(string field)
    {
        using var client = Client("{\"data\":" + Order + "," + field + "}", true, out var handler);
        var result = await client.TradFi.UpdateOrderAsync(41, 2, 1.5m, 0.8m);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("price_tp", "1")]
    [InlineData("price_sl", "0.8")]
    [InlineData("volume", "1")]
    [InlineData("price", "\"1,00\"")]
    [InlineData("price_sl", "\"1e-60\"")]
    [InlineData("symbol", "1")]
    [InlineData("state", "1.7")]
    [InlineData("state", "\"1.7\"")]
    [InlineData("success", "false")]
    public async Task Malformed_order_data_is_not_for_reconciliation(string field, string token)
    {
        var data = JObject.Parse(Order);
        data[field] = JToken.Parse(token);
        using var client = Client(new JObject { ["data"] = data }.ToString(), false, out var handler);
        var result = await client.TradFi.UpdateOrderAsync(41, 2, 1.5m, 0.8m);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Each_clear_is_explicit_signed_and_limited_to_its_own_side(bool clearTp, bool clearSl)
    {
        const decimal tiny = 0.0000000000000000000000000001m;
        const decimal precise = 1.2345678901234567890123456789m;
        var tp = clearTp ? "0" : "1.2345678901234567890123456789";
        var sl = clearSl ? "0" : "0.0000000000000000000000000001";
        var data = JObject.Parse(Order);
        data["order_id"] = long.MaxValue;
        data["price_tp"] = tp;
        data["price_sl"] = sl;
        var json = new JObject { ["data"] = data }.ToString();
        using var client = Client(json, true, out var orders, lead: true);
        var order = await client.TradFi.UpdateOrderAsync(long.MaxValue, new GateTradFiOrderUpdateRequest
        {
            Price = 2, ClearTakeProfit = clearTp, ClearStopLoss = clearSl,
            TakeProfitPrice = clearTp ? null : precise, StopLossPrice = clearSl ? null : tiny,
        });
        Assert.True(order.Success, order.Error?.ToString());
        Assert.Equal(long.MaxValue, order.Data.OrderId);

        using var other = Client("""{"timestamp":0,"data":{}}""", false, out var positions, lead: true);
        var position = await other.TradFi.UpdatePositionAsync(long.MaxValue, new GateTradFiPositionUpdateRequest
        {
            ClearTakeProfit = clearTp, ClearStopLoss = clearSl,
            TakeProfitPrice = clearTp ? null : precise, StopLossPrice = clearSl ? null : tiny,
        });
        Assert.True(position.Success, position.Error?.ToString());
        Assert.Empty(Assert.IsType<JObject>(position.Data));
        foreach (var handler in new[] { orders, positions })
        {
            var call = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Put, call.Method);
            var resource = handler == orders ? "orders" : "positions";
            Assert.Equal($"/api/v4/tradfi/{resource}/9223372036854775807", call.RequestUri.AbsolutePath);
            Assert.Contains("SIGN", call.Headers.Keys);
            Assert.Contains("x-gate-trader-copy-type", call.Headers.Keys);
            var body = JObject.Parse(call.Content);
            Assert.Equal(handler == orders ? 3 : 2, body.Count);
            Assert.True(JToken.DeepEquals(new JValue(tp), body["price_tp"]));
            Assert.True(JToken.DeepEquals(new JValue(sl), body["price_sl"]));
        }
    }

    [Fact]
    public async Task Never_guess_between_a_price_and_clear_or_treat_missing_as_clear()
    {
        using var client = Client("{}", false, out var handler);
        var order = new GateTradFiOrderUpdateRequest { Price = 2, ClearStopLoss = true };
        var position = new GateTradFiPositionUpdateRequest { ClearTakeProfit = true };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.UpdateOrderAsync(41, order));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.UpdatePositionAsync(42, position));
        foreach (var conflicting in new[] { 0m, 1m, -1m })
        {
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.UpdateOrderAsync(41,
                order with { TakeProfitPrice = 1, StopLossPrice = conflicting }));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.UpdatePositionAsync(42,
                position with { TakeProfitPrice = conflicting, StopLossPrice = 1 }));
        }
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{"ClearTakeProfit":1}""")]
    [InlineData("""{"ClearStopLoss":"true"}""")]
    [InlineData("""{"ClearStopLoss":false,"ClearStopLoss":true}""")]
    [InlineData("""{"ClearStopLoss":false,"clearstoploss":true}""")]
    [InlineData("""{"StopLossPrice":"1e-60"}""")]
    [InlineData("""{"TakeProfitPrice":"1,00"}""")]
    [InlineData("""{"TakeProfitPrice":0.12345678901234567890123456789}""")]
    [InlineData("""{"StopLossPrice":1e-60}""")]
    [InlineData("""{"price_tp":"1.5","ClearTakeProfit":true}""")]
    public void Saved_protection_cannot_change_intent_or_lose_precision(string json)
    {
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateTradFiOrderUpdateRequest>(json));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateTradFiPositionUpdateRequest>(json));
    }

    [Fact]
    public void Explicit_clear_and_precise_prices_round_trip_as_instructions()
    {
        var request = new GateTradFiOrderUpdateRequest
        {
            Price = 2m, ClearStopLoss = true, TakeProfitPrice = 0.1234567890123456789012345678m,
        };
        var json = JsonConvert.SerializeObject(request);
        var body = JObject.Parse(json);
        Assert.Equal(JTokenType.Boolean, body["ClearStopLoss"]!.Type);
        Assert.Equal(JTokenType.String, body["Price"]!.Type);
        Assert.Equal(JTokenType.String, body["TakeProfitPrice"]!.Type);
        Assert.Equal(request, JsonConvert.DeserializeObject<GateTradFiOrderUpdateRequest>(json));
    }

    [Theory]
    [InlineData("""{"price_sl":"1,00"}""")]
    [InlineData("""{"price_sl":"1e-60"}""")]
    [InlineData("""{"price_tp":1.2345678901234567890123456789}""")]
    [InlineData("""{"price_tp":"2","price_tp":"1"}""")]
    [InlineData("""{"price_sl":"2","Price_Sl":"1"}""")]
    [InlineData("""{"price_sl":"2.00000000000000000000000000001"}""")]
    [InlineData("""{"price_tp":false}""")]
    public async Task Never_supply_coerced_protection_levels_for_reuse(string row)
    {
        var json = """{"data":{"list":[{},""" + row + "]}}";
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var orders = await client.TradFi.GetOrdersAsync();
            var positions = await client.TradFi.GetPositionsAsync();
            Assert.False(orders.Success);
            Assert.False(positions.Success);
            Assert.Null(orders.Data);
            Assert.Null(positions.Data);
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Fact]
    public async Task Active_prices_are_exact_when_present_without_requiring_undocumented_position_fields()
    {
        using var orders = Client(JsonFixture.Parse("Docs/TradFi/orders.success.json").ToString(), true, out _);
        using var positions = Client(JsonFixture.Parse("Docs/TradFi/positions.success.json").ToString(), false, out _);
        var order = Assert.Single((await orders.TradFi.GetOrdersAsync()).Data);
        Assert.Equal((5m, 5.2m, 4.8m), (order.Price, order.TakeProfitPrice, order.StopLossPrice));
        Assert.Equal(2648925, Assert.Single((await positions.TradFi.GetPositionsAsync()).Data).PositionId);
        using var sparse = Client("""{"data":{"list":[{"position_id":3},{"position_id":4,"price_sl":"0.1234567890123456789012345678"}]}}""", true, out _);
        var result = await sparse.TradFi.GetPositionsAsync();
        Assert.True(result.Success);
        Assert.Equal(0.1234567890123456789012345678m, result.Data[1].StopLossPrice);
        using var malformed = Client("""{"data":{"list":[{"price":"1,00"}]}}""", false, out _);
        Assert.False((await malformed.TradFi.GetOrdersAsync()).Success);
    }

    [Theory]
    [InlineData(200, """{"code":7,"data":{}}""")]
    [InlineData(200, """{"label":"DENIED","data":{}}""")]
    [InlineData(400, """{"label":"INVALID_ARGUMENT","message":"denied","data":null}""")]
    [InlineData(503, """{"label":"UNAVAILABLE"}""")]
    public async Task Never_retry_failed_updates_or_create_synthetic_success(int status, string json)
    {
        using var client = Client(json, true, out var handler, (HttpStatusCode)status);
        var order = await client.TradFi.UpdateOrderAsync(41, 2, 1.5m, 0.8m);
        var position = await client.TradFi.UpdatePositionAsync(42, 1.5m, 0.8m);
        Assert.False(order.Success);
        Assert.False(position.Success);
        Assert.Null(order.Data);
        Assert.Null(position.Data);
        Assert.Equal((HttpStatusCode)status, order.Response!.StatusCode);
        Assert.Equal((HttpStatusCode)status, position.Response!.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"data":{}}""")]
    [InlineData("""{"data":{"list":null}}""")]
    [InlineData("""{"data":{"list":[null]}}""")]
    [InlineData("""{"data":{"list":[{"order_id":0,"position_id":"1.5"}]}}""")]
    [InlineData("""{"message":"denied","data":{"list":[]}}""")]
    [InlineData("""{"label":"DENIED","data":{"list":[]}}""")]
    public async Task A_failed_active_query_is_not_an_empty_account(string json)
    {
        using var client = Client(json, false, out var handler);
        var orders = await client.TradFi.GetOrdersAsync();
        var positions = await client.TradFi.GetPositionsAsync();
        Assert.False(orders.Success);
        Assert.False(positions.Success);
        Assert.Null(orders.Data);
        Assert.Null(positions.Data);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Explicit_empty_lists_remain_valid_and_signed()
    {
        using var client = Client("""{"data":{"list":[]}}""", true, out var handler, lead: true);
        var orders = await client.TradFi.GetOrdersAsync();
        var positions = await client.TradFi.GetPositionsAsync();
        Assert.True(orders.Success);
        Assert.True(positions.Success);
        Assert.Empty(orders.Data);
        Assert.Empty(positions.Data);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Contains("SIGN", request.Headers.Keys);
            Assert.Contains("x-gate-trader-copy-type", request.Headers.Keys);
        });
    }
}

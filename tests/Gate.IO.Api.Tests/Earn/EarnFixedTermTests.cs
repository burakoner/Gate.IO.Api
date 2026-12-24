using ApiSharp.Models;
using Gate.IO.Api.Earn;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.Earn;

[Trait("Category", "Contract")]
public class EarnFixedTermTests
{
    private static GateRestApiClient Client(string json, bool raw, out RecordingHttpMessageHandler handler,
        HttpStatusCode status = HttpStatusCode.OK)
    {
        handler = new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Rejected<T>(RestCallResult<T> result, int? code = null) where T : class
    {
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
        Assert.Null(result.Error!.Data);
        if (code.HasValue) Assert.Equal(code, result.Error.Code);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Business_error_overrides_http_success_on_every_route(bool raw)
    {
        const string json = """{"code":7,"message":"denied","data":{"list":[],"total":0},"timestamp":123}""";
        using var client = Client(json, raw, out var handler);
        var api = client.Earn;
        var general = await api.GetFixedTermProductsAsync();
        Rejected(general, 7);
        Assert.Equal("denied", general.Error!.Message);
        Rejected(await api.GetFixedTermProductsByAssetAsync("USDT"), 7);
        Rejected(await api.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current), 7);
        Rejected(await api.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription), 7);
        Rejected(await api.CreateFixedTermLendAsync(1, 1), 7);
        Rejected(await api.RedeemFixedTermOrderAsync(1), 7);
        Assert.Equal(6, handler.Requests.Count);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"data":{}}""")]
    [InlineData("""{"code":"0","data":{}}""")]
    [InlineData("""{"code":false,"data":{}}""")]
    [InlineData("""{"code":0.0,"data":{}}""")]
    [InlineData("""{"code":4294967296,"data":{}}""")]
    [InlineData("""{"code":0}""")]
    [InlineData("""{"code":0,"data":null}""")]
    [InlineData("""{"code":0,"data":[]}""")]
    [InlineData("""{"code":0,"data":{"success":false}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1}}""")]
    [InlineData("""{"code":0,"data":{},"success":false}""")]
    [InlineData("""{"code":0,"data":{},"label":"DENIED"}""")]
    [InlineData("""{"code":0,"data":{},"message":false}""")]
    [InlineData("""{"code":0,"data":{},"timestamp":"1"}""")]
    [InlineData("""{"code":0,"data":{},"timestamp":9223372036854775807}""")]
    [InlineData("""{"code":7,"code":0,"data":{}}""")]
    [InlineData("""{"Code":7,"code":0,"data":{}}""")]
    [InlineData("""{"code":0,"Data":null,"data":{}}""")]
    [InlineData("""{"code":0,"data":{}}{"code":7}""")]
    public async Task Early_redemption_never_synthesizes_an_acknowledgement(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Earn.RedeemFixedTermOrderAsync(1);
            Rejected(result);
            Assert.Single(handler.Requests);
            if (raw) Assert.Equal(json, result.Raw);
            else Assert.True(string.IsNullOrEmpty(result.Raw));
        }
    }

    [Theory]
    [InlineData("""{"code":0,"data":{}}""")]
    [InlineData("""{"code":0,"data":{"order_id":0}}""")]
    [InlineData("""{"code":0,"data":{"order_id":-1}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1.7}}""")]
    [InlineData("""{"code":0,"data":{"order_id":true}}""")]
    [InlineData("""{"code":0,"data":{"order_id":" 1"}}""")]
    [InlineData("""{"code":0,"data":{"order_id":"1\u0000"}}""")]
    [InlineData("""{"code":0,"data":{"order_id":"9223372036854775808"}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1,"order_id":2}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1,"Order_Id":2}}""")]
    [InlineData("""{"code":0,"order_id":1,"data":{"order_id":2}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1,"success":false}}""")]
    [InlineData("""{"code":0,"data":{"order_id":1}}{}""")]
    public async Task Untrustworthy_subscription_identity_is_never_exposed(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Rejected(await client.Earn.CreateFixedTermLendAsync(1, 1));
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData("""{"code":7,"message":"denied","data":{"order_id":9007199254740993}}""", 7)]
    [InlineData("""{"data":{"order_id":"9007199254740993"}}""", null)]
    [InlineData("""{"code":"0","data":{"order_id":9007199254740993}}""", null)]
    [InlineData("""{"code":0,"timestamp":9223372036854775807,"data":{"order_id":9007199254740993}}""", null)]
    public async Task Only_a_unique_subscription_id_survives_an_unconfirmed_write(string json, int? code)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Earn.CreateFixedTermLendAsync(1, 1);
            Assert.False(result.Success);
            Assert.Equal(9007199254740993, result.Data.OrderId);
            Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
            if (code.HasValue) Assert.Equal(code, result.Error!.Code);
            if (raw) Assert.Equal(json, result.Raw);
            else Assert.True(string.IsNullOrEmpty(result.Raw));
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData("9223372036854775807")]
    [InlineData("\"9223372036854775807\"")]
    public async Task Explicit_write_acknowledgements_preserve_ids_and_decimal_strings(string id)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client("{\"code\":0,\"data\":{\"order_id\":" + id + "}}", raw, out var handler);
            var result = await client.Earn.CreateFixedTermLendAsync(1, 0.1234567890123456789012345678m, reinvestStatus: 0);
            Assert.True(result.Success, result.Error?.ToString());
            Assert.Equal(long.MaxValue, result.Data.OrderId);
            var body = JObject.Parse(Assert.Single(handler.Requests).Content);
            Assert.Equal("0.1234567890123456789012345678", (string?)body["amount"]);
            Assert.Equal(0, (int)body["reinvest_status"]!);

            using var redeem = Client("""{"code":0,"data":{}}""", raw, out var calls);
            var ack = await redeem.Earn.RedeemFixedTermOrderAsync(long.MaxValue);
            Assert.True(ack.Success, ack.Error?.ToString());
            Assert.Empty(Assert.IsType<JObject>(ack.Data));
            Assert.Equal("9223372036854775807", (string?)JObject.Parse(Assert.Single(calls.Requests).Content)["order_id"]);
        }
    }

    [Theory]
    [InlineData("""{"code":7,"code":0,"message":"","timestamp":1,"data":{"list":[],"total":0}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[],"List":[],"total":0}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[null],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[{}],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[{"error":"denied"}],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[{"id":1,"code":7}],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[{"$ref":"1"}],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[{"id":1.7}],"total":1}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"total":0}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":null,"total":0}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1,"data":{"list":[],"total":0}}{}""")]
    public async Task Invalid_pages_are_not_empty_or_verified_results(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Rejected(await client.Earn.GetFixedTermProductsAsync());
            Rejected(await client.Earn.GetFixedTermProductsByAssetAsync("USDT"));
            Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Historical));
            Rejected(await client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription));
            Assert.Equal(4, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("""{"code":0,"timestamp":1,"data":{"list":[],"total":0}}""")]
    [InlineData("""{"code":0,"message":"","data":{"list":[],"total":0}}""")]
    [InlineData("""{"code":0,"message":"","timestamp":1.5,"data":{"list":[],"total":0}}""")]
    public async Task Required_envelope_fields_cannot_default(string json)
    {
        using var client = Client(json, false, out var handler);
        Rejected(await client.Earn.GetFixedTermProductsAsync());
        Rejected(await client.Earn.GetFixedTermProductsByAssetAsync("USDT"));
        Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current));
        Assert.Equal(3, handler.Requests.Count);
    }

    [Theory]
    [InlineData("""{"list":[]}""")]
    [InlineData("""{"list":[],"total":-1}""")]
    [InlineData("""{"list":[],"total":1.5}""")]
    [InlineData("""{"list":[],"total":"1"}""")]
    [InlineData("""{"list":[{"id":1}],"total":0}""")]
    public async Task Paged_products_and_lends_require_a_consistent_total(string data)
    {
        using var client = Client(Wrap(data), true, out var handler);
        Rejected(await client.Earn.GetFixedTermProductsAsync());
        Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current));
        Assert.Equal(2, handler.Requests.Count);
    }

    private static string Wrap(string data) => "{\"code\":0,\"message\":\"\",\"timestamp\":1,\"data\":" + data + "}";

    [Theory]
    [InlineData("""{"order_id":1.7}""")]
    [InlineData("""{"id":1,"product_info":{"min_vip":1}}""")]
    [InlineData("""{"id":1,"coupon_info":{}}""")]
    [InlineData("""{"id":1,"coupon_info":""}""")]
    [InlineData("""{"id":1,"bonus_info":{"ladder_apr":""}}""")]
    [InlineData("""{"id":1,"bonus_info":{"ladder_apr":[{"left":"0","right":"1","apr":"1,00"}]}}""")]
    [InlineData("""{"id":1,"bonus_info":{"ladder_apr":[{"left":"1","right":"2"}]}}""")]
    public async Task Invalid_lend_details_are_not_silently_defaulted(string row)
    {
        using var client = Client(Wrap("{\"list\":[" + row + "],\"total\":1}"), false, out var handler);
        Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current));
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("asset")]
    [InlineData("product_id")]
    [InlineData("user_id")]
    [InlineData("status")]
    [InlineData("create_time")]
    [InlineData("create_at")]
    public async Task Incomplete_history_row_is_not_usable(string key)
    {
        var json = JsonFixture.Parse("Docs/Earn/fixed_term_history.success.json");
        ((JObject)json["data"]!["list"]![0]!).Remove(key);
        using var client = Client(json.ToString(), true, out var handler);
        Rejected(await client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription));
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Real_empty_arrays_and_previously_captured_products_remain_usable(bool raw)
    {
        using var client = Client(Wrap("""{"list":[],"total":0}"""), raw, out var handler);
        Assert.Empty((await client.Earn.GetFixedTermProductsAsync()).Data.List);
        Assert.Empty((await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current, orderId: 11)).Data.List);
        Assert.Equal(2, handler.Requests.Count);
        using var history = Client("""{"code":0,"data":{"list":[]}}""", raw, out _);
        Assert.Empty((await history.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription, productId: 42)).Data.List);
        using var products = Client(JsonFixture.Read("Live/Earn/fixed_term_product.USDT.list.json"), raw, out _);
        Assert.NotEmpty((await products.Earn.GetFixedTermProductsByAssetAsync("USDT")).Data.List);
        using var page = Client(JsonFixture.Read("Live/Earn/fixed_term_product.page1.limit1.json"), raw, out _);
        Assert.NotEmpty((await page.Earn.GetFixedTermProductsAsync()).Data.List);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1.4567890123456789012345678999999")]
    [InlineData("\"1,00\"")]
    [InlineData("\"1e-60\"")]
    [InlineData("\"1.4567890123456789012345678999999\"")]
    public async Task Financial_values_must_be_exact_decimal_strings(string token)
    {
        foreach (var raw in new[] { false, true })
        {
            var json = Wrap("{\"list\":[{\"id\":1,\"year_rate\":" + token + "}],\"total\":1}");
            using var client = Client(json, raw, out var handler);
            Rejected(await client.Earn.GetFixedTermProductsAsync());
            Rejected(await client.Earn.GetFixedTermProductsByAssetAsync("USDT"));
            Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current));
            Assert.Equal(3, handler.Requests.Count);

            var page = JsonFixture.Read("Docs/Earn/fixed_term_history.success.json").Replace("\"amount\": \"1\"", "\"amount\": " + token);
            using var history = Client(page, raw, out _);
            Rejected(await history.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task History_preserves_exact_decimals_timestamps_and_large_ids(bool raw)
    {
        var page = JsonFixture.Parse("Docs/Earn/fixed_term_history.success.json");
        var row = page["data"]!["list"]![0]!;
        row["amount"] = "0.1234567890123456789012345678";
        row["order_id"] = long.MaxValue;
        using var client = Client(page.ToString(), raw, out _);
        var result = await client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription);
        Assert.True(result.Success, result.Error?.ToString());
        var record = Assert.Single(result.Data.List);
        Assert.Equal(0.1234567890123456789012345678m, record.Amount);
        Assert.Equal(long.MaxValue, record.OrderId);
        Assert.Equal(DateTimeKind.Utc, record.CreateTime!.Value.Kind);
        Assert.Equal(new DateTime(2026, 4, 8, 0, 0, 0, DateTimeKind.Utc), record.CreateTime);
        Assert.Equal(record.CreateAt, record.CreateTime);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Http_errors_are_preserved_without_retrying_writes(bool raw)
    {
        using var client = Client("""{"label":"INVALID_PARAM_VALUE","message":"invalid order"}""", raw, out var handler, HttpStatusCode.BadRequest);
        var subscribe = await client.Earn.CreateFixedTermLendAsync(1, 1);
        var redeem = await client.Earn.RedeemFixedTermOrderAsync(1);
        Assert.False(subscribe.Success);
        Assert.False(redeem.Success);
        Assert.Null(subscribe.Data);
        Assert.Null(redeem.Data);
        Assert.Equal(HttpStatusCode.BadRequest, subscribe.Response!.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, redeem.Response!.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData("order_id", 5862476631L)]
    [InlineData("order_id", null)]
    [InlineData("product_id", 477L)]
    [InlineData("product_id", null)]
    public async Task Every_returned_row_must_match_the_requested_ids(string key, long? wrong)
    {
        foreach (var raw in new[] { false, true })
        foreach (var history in new[] { false, true })
        {
            var doc = JsonFixture.Parse(history ? "Docs/Earn/fixed_term_history.success.json" : "Docs/Earn/fixed_term_lends.success.json");
            var rows = (JArray)doc["data"]!["list"]!;
            var other = (JObject)rows[0]!.DeepClone();
            if (wrong.HasValue) other[key] = wrong;
            else other.Remove(key);
            rows.Add(other);
            doc["data"]!["total"] = 2;
            using var client = Client(doc.ToString(), raw, out var handler);
            if (history)
                Rejected(await client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription, productId: 476, orderId: 5862476630));
            else
                Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current, productId: 476, orderId: 5862476630));
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData(-62135596800L)]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(253402300799L)]
    public async Task Unix_seconds_are_not_guessed_from_magnitude_or_defaulted(long seconds)
    {
        var page = JsonFixture.Parse("Docs/Earn/fixed_term_history.success.json");
        page["data"]!["list"]![0]!["create_at"] = seconds;
        using var client = Client(page.ToString(), true, out _);
        var result = await client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription);
        Assert.True(result.Success);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime, Assert.Single(result.Data.List).CreateAt);
    }

    [Theory]
    [InlineData("""{"id":1,"create_at":9223372036854775807}""")]
    [InlineData("""{"id":1,"redeem_at":-62135596801}""")]
    [InlineData("""{"id":1,"finish_at":253402300800}""")]
    [InlineData("""{"id":1,"bonus_info":{"start_at":"10"}}""")]
    [InlineData("""{"id":1,"bonus_info":{"end_at":1.5}}""")]
    public async Task Invalid_unix_seconds_cannot_be_reinterpreted_or_lost(string row)
    {
        using var client = Client(Wrap("{\"list\":[" + row + "],\"total\":1}"), false, out _);
        Rejected(await client.Earn.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current));
    }

    [Fact]
    public async Task Documented_placeholders_are_not_confirmations()
    {
        using var client = Client(JsonFixture.Read("Docs/Earn/fixed_term_lend_result.success.json"), false, out var handler);
        Rejected(await client.Earn.CreateFixedTermLendAsync(1, 1));
        Assert.Single(handler.Requests);
        using var history = Client(Wrap("""{"list":[{}],"total":0}"""), true, out _);
        Rejected(await history.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription));
    }

    [Fact]
    public async Task Invalid_instructions_and_filters_stop_before_http()
    {
        using var client = Client("{}", false, out var handler);
        var api = client.Earn;
        foreach (var asset in new[] { "", " ", " USDT", "..", "A/B", "A?B", "A#B", @"A\B", "%2f" })
            await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermProductsByAssetAsync(asset));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermProductsByAssetAsync("BTC", (GateEarnFixedTermProductType)3));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermLendsAsync((GateEarnFixedTermOrderType)0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermHistoryAsync((GateEarnFixedTermHistoryType)0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current, page: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Interest, limit: -1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermLendsAsync(GateEarnFixedTermOrderType.Current, orderId: 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Interest, productId: -1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(0, 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(1, 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(1, -1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(1, 1, reinvestStatus: 2));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(1, 1, redeemAccountType: 2));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.CreateFixedTermLendAsync(1, 1, financialRateId: -1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => api.RedeemFixedTermOrderAsync(0));
        Assert.Empty(handler.Requests);
    }
}

using ApiSharp.Models;
using Gate.IO.Api.Otc;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests.Otc;

[Trait("Category", "Contract")]
public class OtcOrderIdentityTests
{
    private const string Reference = "Ref_1.a";
    private const string Envelope = """{"code":0,"message":"ok","timestamp":123""";
    private const string Stable = """
        {"code":0,"message":"ok","timestamp":123,"data":{"id":82,"trade_no":"00001","pay_coin":"USDT","get_coin":"USDC","pay_amount":"100000000","get_amount":"99900000","rate":"100100100","status":"DONE","create_time":"2026-12-02 08:00:00","order_type":"1","order_type_text":"Online"}}
        """;

    private static string Created(string data) => Envelope + ",\"data\":" + data + "}";

    [Theory]
    [InlineData("""{"order_id":"9007199254740993","merchant_order_id":"ref_1.a"}""", "ref_1.a")]
    [InlineData("""{"order_id":9007199254740993,"merchant_order_id":"Other"}""", "Other")]
    [InlineData("""{"order_id":9007199254740993,"client_order_id":"Ref_1.a"}""", null)]
    [InlineData("""{"order_id":9007199254740993}""", null)]
    [InlineData("""{"order_id":9007199254740993,"merchant_order_id":123}""", null)]
    [InlineData("""{"order_id":9007199254740993,"merchant_order_id":null}""", null)]
    public async Task Unconfirmed_creation_keeps_returned_reference_only_for_reconciliation(string data, string? actual)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(Created(data));
            using var client = Client(handler, raw);
            foreach (var fiat in new[] { true, false })
            {
                var result = await Create(client, fiat, Reference);
                Assert.False(result.Success);
                Assert.Null(result.Error!.Data);
                Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
                Assert.Equal(9007199254740993, result.Data.Data.OrderId);
                Assert.Equal(actual, result.Data.Data.MerchantOrderId);
                Assert.Equal(Reference, (string?)JObject.Parse(handler.Requests.Last().Content)["merchant_order_id"]);
            }
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("""{"order_id":0}""", null)]
    [InlineData("""{"order_id":-1}""", null)]
    [InlineData("""{"order_id":9223372036854775808}""", null)]
    [InlineData("""{"order_id":" 82"}""", null)]
    [InlineData("""{"order_id":"82\u0000"}""", null)]
    [InlineData("""{"order_id":82,"Order_Id":53}""", null)]
    [InlineData("""{"order_id":82,"order_id":53}""", null)]
    [InlineData("""{"order_id":82,"merchant_order_id":123}""", "123")]
    [InlineData("""{"order_id":82,"merchant_order_id":"unexpected"}""", null)]
    [InlineData("""{"order_id":82,"merchant_order_id":"Other","Merchant_Order_Id":"Ref_1.a"}""", Reference)]
    [InlineData("""{"order_id":82,"merchant_order_id":"Ref_1.a","merchant_order_id":"Ref_1.a"}""", Reference)]
    public async Task Bad_acknowledgement_never_confirms_an_order(string data, string? reference)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(Created(data));
            using var client = Client(handler, raw);
            foreach (var fiat in new[] { true, false })
            {
                var result = await Create(client, fiat, reference);
                Assert.False(result.Success);
                Assert.Null(result.Error!.Data);
            }
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("null")]
    public async Task Optional_creation_data_cannot_confirm_a_requested_reference(string? data)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(data == null ? Envelope + "}" : Created(data));
            using var client = Client(handler, raw);
            foreach (var fiat in new[] { true, false })
            {
                var unconfirmed = await Create(client, fiat, Reference);
                Assert.False(unconfirmed.Success);
                Assert.Null(unconfirmed.Data);
                Assert.True((await Create(client, fiat, null)).Success);
            }
            Assert.Equal(4, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("9223372036854775807")]
    [InlineData("\"9223372036854775807\"")]
    public async Task Creation_checks_the_sent_value_and_preserves_long_ids(string id)
    {
        var body = Created("{\"order_id\":" + id + ",\"merchant_order_id\":\"Ref_1.a\"}");
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(body);
            using var client = Client(handler, raw);
            foreach (var fiat in new[] { true, false })
            {
                var result = await Create(client, fiat, Reference);
                Assert.True(result.Success, result.Error?.ToString());
                Assert.Equal(long.MaxValue, result.Data.Data.OrderId);
                Assert.Equal(Reference, result.Data.Data.MerchantOrderId);
            }
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("""{"merchant_order_id":"Ref_1.a"}""", true)]
    [InlineData("""{"merchant_order_id":"ref_1.a"}""", false)]
    [InlineData("""{"merchant_order_id":"Another"}""", false)]
    [InlineData("""{"client_order_id":"Ref_1.a"}""", false)]
    [InlineData("""{"merchant_order_id":"Ref_1.a","Merchant_Order_Id":"Ref_1.a"}""", false)]
    [InlineData("""{"merchant_order_id":null}""", false)]
    [InlineData("{}", false)]
    public async Task Merchant_lookup_must_return_the_exact_requested_reference(string fields, bool match)
    {
        foreach (var raw in new[] { false, true })
        foreach (var fiat in new[] { true, false })
        {
            var json = fiat ? JsonFixture.Read("Docs/Otc/fiat_order_detail.success.json") : Stable;
            var response = JObject.Parse(json);
            ((JObject)response["data"]!).Merge(JObject.Parse(fields));
            var handler = Handler(response.ToString());
            using var client = Client(handler, raw);
            if (fiat)
                CheckDetail(await client.Otc.GetFiatOrderDetailAsync(merchantOrderId: Reference), match);
            else
                CheckDetail(await client.Otc.GetStableCoinOrderAsync(merchantOrderId: Reference), match);
            Assert.Single(handler.Requests);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Platform_lookup_cannot_return_another_order(bool raw)
    {
        var handler = Handler(JsonFixture.Read("Docs/Otc/fiat_order_detail.success.json"));
        using var fiat = Client(handler, raw);
        CheckDetail(await fiat.Otc.GetFiatOrderAsync("41"), false);
        CheckDetail(await fiat.Otc.GetFiatOrderAsync("265"), true);
        using var stable = Client(Handler(Stable), raw);
        CheckDetail(await stable.Otc.GetStableCoinOrderAsync(83), false);
        CheckDetail(await stable.Otc.GetStableCoinOrderAsync(82), true);
    }

    [Theory]
    [InlineData(71100049)]
    [InlineData(71100051)]
    public async Task Merchant_business_errors_are_not_confirmations_or_retried(int code)
    {
        var json = Created("""{"order_id":82,"merchant_order_id":"Ref_1.a"}""").Replace("\"code\":0", $"\"code\":{code}");
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(json);
            using var client = Client(handler, raw);
            foreach (var fiat in new[] { true, false })
            {
                var result = await Create(client, fiat, Reference);
                Assert.False(result.Success);
                Assert.Equal(code, result.Error!.Code);
                Assert.Null(result.Data);
            }
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("\"+82\"", false)]
    [InlineData("9223372036854775808", false)]
    [InlineData("\"82\"", true)]
    public async Task Stablecoin_merchant_query_also_requires_a_valid_platform_id(string id, bool valid)
    {
        var json = Stable.Replace("\"id\":82", $"\"id\":{id},\"merchant_order_id\":\"Ref_1.a\"");
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(Handler(json), raw);
            CheckDetail(await client.Otc.GetStableCoinOrderAsync(merchantOrderId: Reference), valid);
        }
    }

    private static void CheckDetail<T>(RestCallResult<T> result, bool match) where T : class
    {
        Assert.Equal(match, result.Success);
        if (match) Assert.NotNull(result.Data);
        else Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
    }

    private static Task<RestCallResult<GateOtcActionResult>> Create(GateRestApiClient client, bool fiat, string? reference)
        => fiat ? client.Otc.CreateFiatOrderAsync(new GateOtcFiatOrderRequest
        {
            Type = GateOtcOrderType.Buy, BankId = 1, QuoteToken = "token", FiatCurrency = "USD", CryptoCurrency = "USDT",
            FiatAmount = 1, CryptoAmount = 1, MerchantOrderId = reference,
        }) : client.Otc.CreateStableCoinOrderAsync(new GateOtcStableCoinOrderRequest
        {
            PayCoin = "USDT", GetCoin = "USDC", Side = GateOtcQuoteSide.Pay, PayAmount = 1, GetAmount = 1,
            QuoteToken = "token", MerchantOrderId = reference,
        });
    private static RecordingHttpMessageHandler Handler(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }
}

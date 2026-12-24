using Gate.IO.Api.Bot;
using Gate.IO.Api.CrossEx;
using Gate.IO.Api.Futures;
using Gate.IO.Api.Spot;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;

namespace Gate.IO.Api.Tests;

[Trait("Category", "Contract")]
public class SavedInstructionTests
{
    [Theory]
    [InlineData(typeof(GateBotPortfolioStopRequest), """{"strategy_type":"smart_position","strategy_id":"abc","stop_mode":"no_close","stop_mode":"market"}""")]
    [InlineData(typeof(GateBotPortfolioStopRequest), """{"strategy_type":"smart_position","strategy_id":"abc","Stop_Mode":"market"}""")]
    [InlineData(typeof(GateBotPortfolioStopRequest), """{"strategy_type":"smart_position","strategy_id":"abc","stop_mode":"limit","stop_options":{"price":"10","Price":"20","expiration":1}}""")]
    [InlineData(typeof(GateBotSmartPositionCreateRequest), """{"strategy_type":"smart_position","create_params":{"begin_money_amount":"100","begin_money_currency":"USDT","asset_info":[{"asset":"BTC","rate":"0.6","Rate":"0.5"},{"asset":"ETH","rate":"0.5"}]}}""")]
    [InlineData(typeof(GateBotSmartPositionAsset), """{"asset":"BTC","rate":"0.6","rate":"0.5"}""")]
    [InlineData(typeof(GateCrossExPredictionOrderRequest), """{"symbol":"POLYMARKET_1234","outcome":"YES","side":"SELL","side":"BUY","type":"LIMIT","time_in_force":"GTC","qty":"10","price":"0.5"}""")]
    [InlineData(typeof(GateCrossExOrderRequest), """{"symbol":"LIGHTER_FUTURE_ADA_USDC","side":"SELL","SIDE":"BUY"}""")]
    [InlineData(typeof(GateCrossExTransferRequest), """{"coin":"USDT","amount":"1","amount":"100","from":"SPOT","to":"CROSSEX_LIGHTER"}""")]
    [InlineData(typeof(GateCrossExOrderUpdateRequest), """{"qty":"2","Quantity":"5"}""")]
    [InlineData(typeof(GateCrossExOrderUpdateRequest), """{"Quantity":"2","qty":"5"}""")]
    [InlineData(typeof(GateCrossExOrderUpdateRequest), """{"Price":"2","price":"5"}""")]
    [InlineData(typeof(GateFuturesOrderRequest), """{"contract":"BTC_USDT","size":"1","price":"10","rpi_taker_access":false,"Rpi_Taker_Access":true}""")]
    [InlineData(typeof(GateFuturesBboOrderRequest), """{"contract":"BTC_USDT","size":1,"level":1,"direction":"buy","direction":"sell"}""")]
    [InlineData(typeof(GateFuturesTrailOrderRequest), """{"contract":"BTC_USDT","amount":1,"price_type":1,"price_type":3}""")]
    [InlineData(typeof(GateSpotOrderRequest), """{"use_earn":false,"Use_Earn":true}""")]
    [InlineData(typeof(GateSpotOrderRequest), """{"rpi_taker_access":false,"rpi_taker_access":true}""")]
    [InlineData(typeof(GateSpotOrderRequest), """{"useEarn":true}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"order_id":"1","order_id":"2"}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"stop_profit":{"trigger_price":"42"},"stop_profit":{}}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"stop_loss":{},"Stop_Loss":null}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"price":0.1234567890123456789012345678}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"amount":7}""")]
    [InlineData(typeof(GateSpotAmendRequest), """{"$id":"1","stop_loss":{}}""")]
    public void Ambiguous_or_unrecognized_instructions_are_rejected(Type type, string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject(json, type));

    [Theory]
    [InlineData("""{"triggerPrice":"2510","orderPrice":"2500"}""")]
    [InlineData("""{"trigger_price":"2510","order_pric":"2500"}""")]
    [InlineData("""{"trigger_price":"2510","Trigger_Price":"2500"}""")]
    [InlineData("""{"order_price":"2510","order_price":"2500"}""")]
    [InlineData("""{"trigger_price":null}""")]
    [InlineData("""{"order_price":""}""")]
    [InlineData("""{"trigger_price":" "}""")]
    [InlineData("""{"order_price":2500}""")]
    [InlineData("""{"$ref":"1"}""")]
    public void Malformed_protection_cannot_turn_into_a_cancel_or_partial_update(string settings)
    {
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotOrderTpsl>(settings));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotOrderRequest>("{\"stop_profit\":" + settings + "}"));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotAmendRequest[]>("[{\"stop_loss\":" + settings + "}]"));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("123")]
    [InlineData("\"0\"")]
    [InlineData("\"-1\"")]
    [InlineData("\"1\\u0000\"")]
    [InlineData("\"9223372036854775808\"")]
    [InlineData("\" 123\"")]
    [InlineData("\"t-abc \"")]
    [InlineData("\"other\"")]
    public void Invalid_amendment_identity_is_not_dropped_or_coerced(string id)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotAmendRequest>("{\"order_id\":" + id + "}"));

    [Theory]
    [InlineData(1L, "t-other")]
    [InlineData(null, "123")]
    [InlineData(null, "t-wrong ")]
    [InlineData(0L, null)]
    public void Saving_cannot_turn_an_invalid_target_into_a_valid_order(long? id, string? text)
    {
        var request = new GateSpotAmendRequest { OrderId = id, ClientOrderId = text, StopLoss = new() };
        Assert.ThrowsAny<JsonException>(() => JsonConvert.SerializeObject(request));
    }

    [Fact]
    public void Exact_header_names_and_partial_protection_survive()
    {
        const string stop = """{"strategy_type":"smart_position","strategy_id":"abc","stop_mode":"no_close","X-Gate-AppLang":"en-US","X-Request-Id":"id"}""";
        Assert.True(JToken.DeepEquals(JObject.Parse(stop), JObject.FromObject(JsonConvert.DeserializeObject<GateBotPortfolioStopRequest>(stop)!)));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateBotPortfolioStopRequest>(stop.Replace("X-Request-Id", "x-request-id")));
        var order = JsonConvert.DeserializeObject<GateSpotOrderRequest>("""{"use_earn":false,"stop_loss":{"order_price":"0.0100"}}""")!;
        Assert.False(order.UseEarn);
        Assert.Equal("0.0100", order.StopLoss.OrderPrice);
        Assert.Null(order.StopLoss.TriggerPrice);
    }

    [Theory]
    [InlineData("""{"amount":"1,5"}""")]
    [InlineData("""{"amount":0.1234567890123456789012345678}""")]
    [InlineData("""{"price":5}""")]
    [InlineData("""{"price":"1e-29"}""")]
    [InlineData("""{"iceberg":0}""")]
    [InlineData("""{"slippage":0.01}""")]
    [InlineData("""{"auto_borrow":2}""")]
    [InlineData("""{"auto_borrow":"true"}""")]
    [InlineData("""{"auto_repay":1}""")]
    [InlineData("""{"auto_repay":"false"}""")]
    public void Saved_spot_orders_do_not_coerce_amounts_or_financing(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotOrderRequest>(json));

    [Fact]
    public void Saved_spot_order_preserves_exact_decimals_and_explicit_financing()
    {
        const string json = """{"currency_pair":"BTC_USDT","side":"buy","type":"limit","account":"spot","amount":"0.1234567890123456789012345678","price":"1.25","iceberg":"0","slippage":"0.01","auto_borrow":false,"auto_repay":true}""";
        var order = JsonConvert.DeserializeObject<GateSpotOrderRequest>(json)!;
        Assert.Equal(0.1234567890123456789012345678m, order.Amount);
        Assert.False(order.AutoBorrow);
        Assert.True(order.AutoRepay);
        Assert.True(JToken.DeepEquals(JObject.Parse(json), JObject.FromObject(order)));
    }

    [Theory]
    [InlineData(typeof(GateFuturesOrderRequest), """{"contract":"BTC_USDT","size":"1","price":"10"}""", "close", "reduce_only")]
    [InlineData(typeof(GateFuturesBboOrderRequest), """{"contract":"BTC_USDT","size":1,"level":1,"direction":"buy"}""", "close", "reduce_only")]
    [InlineData(typeof(GateFuturesTrailOrderRequest), """{"contract":"BTC_USDT","amount":1,"price_type":1}""", "is_gte", "reduce_only", "position_related")]
    public void Saved_futures_flags_require_real_booleans(Type type, string json, params string[] fields)
    {
        foreach (var field in fields)
        {
            var input = JObject.Parse(json);
            foreach (var bad in new JToken[] { 0, 2, -1, "true", "false" })
            {
                input[field] = bad;
                Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject(input.ToString(), type));
            }
            foreach (var flag in new bool?[] { null, false, true })
            {
                input[field] = flag;
                var copy = JsonConvert.DeserializeObject(input.ToString(), type)!;
                Assert.Equal(flag, (bool?)JObject.FromObject(copy)[field]);
            }
        }
    }

    [Theory]
    [InlineData("1e-60")]
    [InlineData("1.00000000000000000000000000001")]
    [InlineData("0.25")]
    [InlineData("\"1,00\"")]
    [InlineData("\"1e-60\"")]
    [InlineData("\"1.00000000000000000000000000001\"")]
    [InlineData("true")]
    public void Trail_amount_and_activation_never_round_or_turn_into_immediate_triggers(string token)
    {
        foreach (var handling in new[] { FloatParseHandling.Double, FloatParseHandling.Decimal })
        {
            var settings = new JsonSerializerSettings { FloatParseHandling = handling };
            const string create = "{\"contract\":\"BTC_USDT\",\"price_type\":1,\"amount\":";
            Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderRequest>(
                create + token + "}", settings));
            Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderRequest>(
                create + "1,\"activation_price\":" + token + "}", settings));
            foreach (var name in new[] { "Amount", "ActivationPrice" })
                Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(
                    "{\"OrderId\":1,\"" + name + "\":" + token + "}", settings));
        }
    }

    [Fact]
    public void Trail_numbers_round_trip_without_an_intermediate_double()
    {
        var request = new GateFuturesTrailOrderRequest
        {
            Contract = "BTC_USDT", PriceType = GateFuturesTrailPriceType.Latest,
            Amount = 0.1234567890123456789012345678m, ActivationPrice = 123456789.1234567890123m
        };
        var json = JsonConvert.SerializeObject(request);
        Assert.Equal("0.1234567890123456789012345678", (string?)JObject.Parse(json)["amount"]);
        Assert.Equal(JTokenType.String, JObject.Parse(json)["activation_price"]!.Type);
        using var reader = new JsonTextReader(new StringReader(json));
        Assert.Equal(request, JsonSerializer.CreateDefault().Deserialize<GateFuturesTrailOrderRequest>(reader));
        Assert.Equal(FloatParseHandling.Double, reader.FloatParseHandling);
    }

    [Fact]
    public void Trail_update_preserves_integer_inputs_explicit_zero_and_optional_null()
    {
        var request = JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(
            """{"OrderId":41,"Amount":-1,"ActivationPrice":0}""")!;
        Assert.Equal(-1, request.Amount);
        Assert.Equal(0, request.ActivationPrice);
        request.Amount = -0.1234567890123456789012345678m;
        var json = JsonConvert.SerializeObject(request);
        Assert.Equal(JTokenType.String, JObject.Parse(json)["Amount"]!.Type);
        Assert.Equal("0", (string?)JObject.Parse(json)["ActivationPrice"]);
        Assert.Equal(request, JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(json));
        request.ActivationPrice = null;
        Assert.Equal(request, JsonConvert.DeserializeObject<GateFuturesTrailOrderUpdateRequest>(JsonConvert.SerializeObject(request)));
    }

    [Fact]
    public void Spot_order_responses_remain_extensible_without_accepting_extra_instruction_fields()
    {
        const string json = """{"stop_profit":{"trigger_price":"9","future_field":true},"stop_loss":null}""";
        var single = JsonConvert.DeserializeObject<GateSpotOrder>(json)!;
        var batch = JsonConvert.DeserializeObject<GateSpotBatchOrder>(json)!;
        Assert.Equal("9", single.StopProfit.TriggerPrice);
        Assert.Equal("9", batch.StopProfit.TriggerPrice);
        Assert.Null(single.StopLoss);
        Assert.Null(batch.StopLoss);
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotAmendRequest>(json));
    }

    [Fact]
    public async Task Saved_spot_amendments_keep_their_target_and_only_explicit_empty_objects_cancel()
    {
        var handler = new RecordingHttpMessageHandler(r => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(r.Method == HttpMethod.Patch
                ? """{"id":"9007199254740993","currency_pair":"BTC_USDT"}"""
                : """
                    [
                      {"id":"9007199254740993","order_id":"9007199254740993","currency_pair":"BTC_USDT","succeeded":true},
                      {"id":"123","order_id":"123","text":"t-batch-2","currency_pair":"ETH_USDT","succeeded":true}
                    ]
                    """)
        });
        using var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });
        client.SetApiCredentials("key", "secret");
        const string json = """
            [
              {"order_id":"9007199254740993","currency_pair":"BTC_USDT","amount":"1","stop_profit":{},"stop_loss":null},
              {"order_id":"t-batch-2","currency_pair":"ETH_USDT","stop_loss":{},"stop_profit":{"trigger_price":"2510.0010"}}
            ]
            """;
        var orders = JsonConvert.DeserializeObject<GateSpotAmendRequest[]>(json)!;
        Assert.Equal(9007199254740993L, orders[0].OrderId);
        Assert.Null(orders[0].ClientOrderId);
        Assert.Null(orders[1].OrderId);
        Assert.Equal("t-batch-2", orders[1].ClientOrderId);

        Assert.True((await client.Spot.AmendOrderAsync(orders[0])).Success);
        Assert.True((await client.Spot.AmendOrdersAsync(orders)).Success);
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(handler.Requests, r => Assert.Contains("SIGN", r.Headers.Keys));
        Assert.Equal(HttpMethod.Patch, handler.Requests[0].Method);
        Assert.Equal(HttpMethod.Post, handler.Requests[1].Method);
        Assert.Equal("/api/v4/spot/amend_batch_orders", handler.Requests[1].RequestUri.AbsolutePath);
        Assert.Equal("/api/v4/spot/orders/9007199254740993", handler.Requests[0].RequestUri.AbsolutePath);
        var single = JObject.Parse(handler.Requests[0].Content);
        Assert.Empty(Assert.IsType<JObject>(single["stop_profit"]));
        Assert.Null(single["stop_loss"]);
        Assert.Null(single["order_id"]);
        var expected = JArray.Parse(json);
        ((JObject)expected[0]).Remove("stop_loss");
        Assert.True(JToken.DeepEquals(expected, JArray.Parse(handler.Requests[1].Content)));
    }
}

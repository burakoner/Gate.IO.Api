using Gate.IO.Api.Spot;
using Gate.IO.Api.Tests.Infrastructure;

namespace Gate.IO.Api.Tests.Spot;

[Trait("Category", "Unit")]
public class SpotPlacementTests
{
    private static GateSpotOrderRequest Limit => new()
    {
        Symbol = "BTC_USDT", ClientOrderId = "t-one", Type = GateSpotOrderType.Limit,
        Account = GateSpotAccountType.Spot, Side = GateSpotOrderSide.Buy, Amount = 1, Price = 10,
    };

    private static GateRestApiClient Client(out RecordingHttpMessageHandler handler)
    {
        handler = new(request => new HttpResponseMessage(System.Net.HttpStatusCode.Created)
        {
            Content = new StringContent(request.RequestUri.AbsolutePath.EndsWith("/batch_orders", StringComparison.Ordinal)
                ? """[{"id":"42","succeeded":true,"text":"t-one"}]""" : """{"id":"42","text":"t-one"}"""),
        });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static async Task RejectBoth(GateSpotOrderRequest order)
    {
        using var client = Client(out var handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrderAsync(order));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([order]));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("currency_pair")]
    [InlineData("type")]
    [InlineData("account")]
    [InlineData("side")]
    [InlineData("amount")]
    [InlineData("price")]
    public async Task Restored_incomplete_instruction_cannot_be_submitted(string field)
    {
        var saved = JObject.FromObject(Limit);
        saved.Remove(field);
        await RejectBoth(JsonConvert.DeserializeObject<GateSpotOrderRequest>(saved.ToString())!);
    }

    [Theory]
    [InlineData("""{"type":"Limit"}""")]
    [InlineData("""{"account":"1"}""")]
    [InlineData("""{"side":1}""")]
    [InlineData("""{"side":"BUY"}""")]
    [InlineData("""{"side":"sell "}""")]
    [InlineData("""{"time_in_force":"unknown"}""")]
    [InlineData("""{"action_mode":"full"}""")]
    [InlineData("""{"stp_act":0}""")]
    [InlineData("""{"stp_act":"unknown"}""")]
    [InlineData("""{"text":123}""")]
    [InlineData("""{"currency_pair":true}""")]
    [InlineData("""{"trade_quote":123}""")]
    public void Saved_placement_requires_exact_strings(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotOrderRequest>(json));

    [Fact]
    public async Task Undefined_direct_choices_do_not_become_wire_values()
    {
        await RejectBoth(Limit with { Account = (GateSpotAccountType)255 });
        await RejectBoth(Limit with { Side = (GateSpotOrderSide)255 });
        await RejectBoth(Limit with { Type = (GateSpotOrderType)255 });
        await RejectBoth(Limit with { TimeInForce = (GateSpotTimeInForce)255 });
        await RejectBoth(Limit with { ActionMode = (GateSpotActionMode)255 });
        await RejectBoth(Limit with { SelfTradeAction = (GateSpotSelfTradeAction)255 });
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task Quantities_and_limit_prices_must_be_positive(int value)
    {
        await RejectBoth(Limit with { Amount = value });
        await RejectBoth(Limit with { Price = value });
        await RejectBoth(Limit with { Type = GateSpotOrderType.Market, Price = null, Amount = value });
    }

    [Fact]
    public async Task Market_rejects_price_protection_and_incompatible_time_in_force()
    {
        var market = Limit with { Type = GateSpotOrderType.Market, Price = null };
        await RejectBoth(market with { Price = 0 });
        await RejectBoth(market with { Price = 10 });
        await RejectBoth(market with { StopProfit = new() { TriggerPrice = "11" } });
        await RejectBoth(market with { StopLoss = new() });
        await RejectBoth(market with { TimeInForce = GateSpotTimeInForce.GoodTillCancelled });
        using var client = Client(out var handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrderAsync("BTC_USDT", GateSpotAccountType.Spot,
            GateSpotOrderType.Market, GateSpotOrderSide.Buy, GateSpotTimeInForce.FillOrKill, 1, price: 10));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1,23")]
    [InlineData("1e-29")]
    [InlineData("11.0000000000000000000000000001")]
    public async Task New_limit_protection_requires_exact_positive_prices(string? price)
    {
        await RejectBoth(Limit with { StopProfit = new() { TriggerPrice = price } });
        await RejectBoth(Limit with { StopLoss = new() { OrderPrice = price } });
    }

    [Theory]
    [InlineData(GateSpotOrderSide.Buy, "9", "11")]
    [InlineData(GateSpotOrderSide.Sell, "11", "9")]
    [InlineData(GateSpotOrderSide.Buy, "10", "10")]
    [InlineData(GateSpotOrderSide.Sell, "10", "10")]
    public async Task Trigger_must_be_on_the_correct_side_of_the_limit(GateSpotOrderSide side, string profit, string loss)
    {
        await RejectBoth(Limit with { Side = side, StopProfit = new() { TriggerPrice = profit } });
        await RejectBoth(Limit with { Side = side, StopLoss = new() { TriggerPrice = loss } });
    }

    [Fact]
    public async Task Single_market_can_use_effective_ioc_without_inventing_optional_values()
    {
        using var client = Client(out var handler);
        var market = JsonConvert.DeserializeObject<GateSpotOrderRequest>(
            """{"currency_pair":"BTC_USDT","account":"spot","type":"market","side":"sell","amount":"0.1","time_in_force":null,"price":null,"rpi_taker_access":true}""")!;
        Assert.True((await client.Spot.PlaceOrderAsync(market)).Success);
        var body = JObject.Parse(Assert.Single(handler.Requests).Content);
        Assert.True(body.Value<bool>("rpi_taker_access"));
        Assert.Null(body["time_in_force"]);
        Assert.Null(body["text"]);
        Assert.Null(body["price"]);
    }

    [Theory]
    [InlineData("""{"type":"market","price":"0"}""")]
    [InlineData("""{"type":"market","stop_loss":{"trigger_price":"1"}}""")]
    [InlineData("""{"type":"limit","price":"10","stop_profit":{}}""")]
    [InlineData("""{"type":"limit","price":"10","stop_loss":{"trigger_price":"9","order_price":"0"}}""")]
    public async Task Restored_orders_use_the_same_price_and_protection_rules(string fields)
    {
        var saved = JObject.FromObject(Limit);
        saved.Remove("price");
        saved.Merge(JObject.Parse(fields));
        await RejectBoth(JsonConvert.DeserializeObject<GateSpotOrderRequest>(saved.ToString())!);
    }

    [Fact]
    public async Task Invalid_second_item_prevents_entire_batch()
    {
        await RejectBoth(Limit with { ClientOrderId = "t-bad\n" });
        using var client = Client(out var handler);
        var next = Limit with { ClientOrderId = "t-two" };
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([Limit, next with { Amount = 0 }]));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([Limit, next with { ClientOrderId = null }]));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([Limit, next with { RpiTakerAccess = false }]));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""{"text":"t-one","currency_pair":"BTC_USDT","type":"limit","account":"margin","side":"sell","amount":"0.1234567890123456789012345678","price":"10","stp_act":"-","action_mode":"ACK","time_in_force":"gtc","stop_profit":{"trigger_price":"9.999999999999999999999999999"},"stop_loss":{"trigger_price":"10.01","order_price":"10.00"}}""")]
    [InlineData("""{"text":"t-one","currency_pair":"BTC_USDT","type":"limit","account":"spot","side":"buy","amount":"1","price":"10","stop_loss":{"order_price":"9.00"}}""")]
    [InlineData("""{"text":"t-one","currency_pair":"BTC_USDT","type":"market","account":"unified","side":"buy","amount":"1","trade_quote":"USDC","action_mode":"FULL","time_in_force":"fok","stp_act":"cn"}""")]
    public async Task Saved_placement_preserves_choices_and_exact_prices_on_both_routes(string json)
    {
        using var client = Client(out var handler);
        var order = JsonConvert.DeserializeObject<GateSpotOrderRequest>(json)!;
        Assert.True((await client.Spot.PlaceOrderAsync(order)).Success);
        Assert.True((await client.Spot.PlaceOrdersAsync([order])).Success);
        Assert.True(JToken.DeepEquals(JObject.Parse(json), JObject.Parse(handler.Requests[0].Content)));
        Assert.True(JToken.DeepEquals(JObject.Parse(json), Assert.Single(JArray.Parse(handler.Requests[1].Content))));
    }
}

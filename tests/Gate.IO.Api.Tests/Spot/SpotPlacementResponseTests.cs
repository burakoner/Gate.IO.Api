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
    [InlineData("currency_pair", "123")]
    [InlineData("currency_pair", "null")]
    [InlineData("currency_pair", "\" \"")]
    [InlineData("account", "3")]
    [InlineData("account", "\"other\"")]
    [InlineData("type", "\"LIMIT\"")]
    [InlineData("type", "null")]
    [InlineData("side", "1")]
    [InlineData("side", "\"BUY\"")]
    [InlineData("stp_id", "false")]
    [InlineData("stp_id", "null")]
    [InlineData("stp_id", "\"1\"")]
    [InlineData("stp_id", "-1")]
    [InlineData("stp_id", "1.7")]
    [InlineData("stp_id", "9223372036854775808")]
    [InlineData("time_in_force", "1")]
    [InlineData("time_in_force", "null")]
    [InlineData("time_in_force", "\"GTC\"")]
    [InlineData("time_in_force", "\"gtc\\u0000\"")]
    [InlineData("stp_act", "0")]
    [InlineData("stp_act", "null")]
    [InlineData("stp_act", "\"CN\"")]
    [InlineData("stp_act", "\"unknown\"")]
    [InlineData("action_mode", "\"full\"")]
    [InlineData("action_mode", "3")]
    [InlineData("action_mode", "null")]
    [InlineData("auto_borrow", "\"true\"")]
    [InlineData("auto_borrow", "0")]
    [InlineData("auto_borrow", "null")]
    [InlineData("auto_repay", "2")]
    [InlineData("auto_repay", "\"false\"")]
    [InlineData("auto_repay", "null")]
    [InlineData("use_earn", "\"false\"")]
    [InlineData("use_earn", "1")]
    [InlineData("rpi_taker_access", "null")]
    [InlineData("rpi_taker_access", "\"false\"")]
    [InlineData("rpi_taker_access", "-1")]
    [InlineData("gt_discount", "2")]
    [InlineData("gt_discount", "null")]
    [InlineData("gt_discount", "\"false\"")]
    public async Task Malformed_placement_choice_never_yields_coerced_data(string field, string token)
    {
        foreach (var raw in new[] { false, true })
        {
            var prefix = "{\"id\":1,\"text\":\"t-one\",\"" + field + "\":" + token;
            var json = prefix + "}";
            using var client = Client(json, raw, out var handler);
            var single = await client.Spot.PlaceOrderAsync(Order());
            Unconfirmed(single, handler, HttpStatusCode.Created, raw, json);
            Assert.Null(single.Data);

            json = """[{"id":2,"text":"t-two","succeeded":true},""" + prefix + ",\"succeeded\":true}]";
            using var batchClient = Client(json, raw, out var calls);
            var batch = await batchClient.Spot.PlaceOrdersAsync([Order(), Order("t-two")]);
            Unconfirmed(batch, calls, HttpStatusCode.OK, raw, json);
            Assert.Null(batch.Data);
        }
    }

    [Theory]
    [InlineData("time_in_force", "\"ioc\"")]
    [InlineData("stp_act", "\"cn\"")]
    [InlineData("stp_act", "\"-\"")]
    [InlineData("action_mode", "\"FULL\"")]
    [InlineData("auto_borrow", "false")]
    [InlineData("auto_repay", "true")]
    [InlineData("use_earn", "true")]
    [InlineData("use_earn", "null")]
    [InlineData("rpi_taker_access", "true")]
    [InlineData("time_in_force", "\"fok\"", true)]
    [InlineData("stp_act", "\"co\"", true)]
    [InlineData("action_mode", "\"RESULT\"", true)]
    [InlineData("auto_borrow", "true", true)]
    [InlineData("auto_repay", "true", true)]
    [InlineData("use_earn", "true", true)]
    public async Task Different_placement_choice_preserves_data_only_for_reconciliation(string field, string token, bool omitted = false)
    {
        var order = omitted ? Order() : Order() with
        {
            TimeInForce = GateSpotTimeInForce.PendingOrCancelled, SelfTradeAction = GateSpotSelfTradeAction.CancelBoth,
            ActionMode = GateSpotActionMode.Acknowledge, AutoBorrow = true, AutoRepay = false, UseEarn = false,
        };
        foreach (var raw in new[] { false, true })
        {
            var prefix = "{\"id\":1,\"text\":\"t-one\",\"" + field + "\":" + token;
            var json = prefix + "}";
            using var client = Client(json, raw, out var handler);
            var single = await client.Spot.PlaceOrderAsync(order);
            Unconfirmed(single, handler, HttpStatusCode.Created, raw, json);
            Assert.Equal(1, single.Data.OrderId);
            Assert.Contains("submitted terms", single.Error!.Message);

            json = """[{"text":"t-two","succeeded":false,"label":"DENIED"},""" + prefix + ",\"succeeded\":true}]";
            using var batchClient = Client(json, raw, out var calls);
            var batch = await batchClient.Spot.PlaceOrdersAsync([order, Order("t-two")]);
            Unconfirmed(batch, calls, HttpStatusCode.OK, raw, json);
            Assert.Contains("submitted terms", batch.Error!.Message);
            Assert.Equal(2, batch.Data.Count);
            Assert.False(batch.Data[0].Succeeded);
            Assert.True(batch.Data[1].Succeeded);
            Assert.Equal(1, batch.Data[1].Id);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Returned_choices_match_by_reference_and_use_the_submitted_snapshot(bool raw)
    {
        var first = Order() with
        {
            TimeInForce = GateSpotTimeInForce.PendingOrCancelled, SelfTradeAction = GateSpotSelfTradeAction.CancelOldest,
            AutoBorrow = true, AutoRepay = true, UseEarn = true, ActionMode = GateSpotActionMode.Result,
        };
        const string fields = """
            "id":1,"text":"t-one","time_in_force":"poc","stp_act":"co","stp_id":9223372036854775807,
            "auto_borrow":true,"auto_repay":true,"use_earn":true,"action_mode":"RESULT","gt_discount":false
            """;
        void ChangeAfterSending()
        {
            first.TimeInForce = GateSpotTimeInForce.FillOrKill;
            first.AutoBorrow = first.AutoRepay = first.UseEarn = false;
        }

        var original = first with { };
        using var client = Client("{" + fields + "}", raw, out var handler, sent: ChangeAfterSending);
        var single = await client.Spot.PlaceOrderAsync(first);
        Assert.True(single.Success, single.Error?.ToString());
        Assert.Equal(long.MaxValue, single.Data.SelfTradingPreventionActionId);
        Assert.Equal(GateSpotSelfTradeAction.CancelOldest, single.Data.SelfTradingPreventionAction);
        Assert.Equal(GateSpotActionMode.Result, single.Data.ActionMode);
        Assert.True(single.Data.AutoRepay);
        Assert.True(single.Data.UseEarn);
        Assert.Single(handler.Requests);

        first = original;
        var json = """
            [{"id":2,"text":"t-two","succeeded":true,"time_in_force":"ioc","stp_act":"-","stp_id":0,
              "auto_borrow":false,"auto_repay":false,"use_earn":null,"action_mode":"FULL","gt_discount":true},
             {"succeeded":true,
            """ + fields + "}]";
        using var batchClient = Client(json, raw, out var calls, sent: ChangeAfterSending);
        var batch = await batchClient.Spot.PlaceOrdersAsync([first, Order("t-two") with { Type = GateSpotOrderType.Market, Price = null }]);
        Assert.True(batch.Success, batch.Error?.ToString());
        Assert.Equal(0, batch.Data[0].SelfTradingPreventionActionId);
        Assert.Equal(GateSpotTimeInForce.ImmediateOrCancel, batch.Data[0].TimeInForce);
        Assert.Null(batch.Data[0].UseEarn);
        Assert.Equal(long.MaxValue, batch.Data[1].SelfTradingPreventionActionId);
        Assert.True(batch.Data[1].AutoRepay);
        Assert.True(batch.Data[1].UseEarn);
        Assert.Single(calls.Requests);
    }

    [Theory]
    [InlineData("""{"id":1,"text":"t-one"}""", true)]
    [InlineData("""{"id":1,"text":"t-one","time_in_force":"ioc","rpi_taker_access":true}""", true)]
    [InlineData("""{"id":1,"text":"t-one","time_in_force":"gtc"}""", false)]
    [InlineData("""{"id":1,"text":"t-one","rpi_taker_access":false}""", false)]
    [InlineData("""{"id":1,"text":"t-one","use_earn":false}""", false)]
    public async Task Market_placement_checks_returned_flags_but_allows_sparse_ack(string json, bool expected)
    {
        using var client = Client(json, false, out var handler);
        var result = await client.Spot.PlaceOrderAsync(Order() with
        {
            Type = GateSpotOrderType.Market, Price = null, RpiTakerAccess = true,
            ActionMode = GateSpotActionMode.Acknowledge, UseEarn = true,
        });
        Assert.Equal(expected, result.Success);
        Assert.Equal(1, result.Data.OrderId);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("amount")]
    [InlineData("price")]
    [InlineData("iceberg")]
    [InlineData("slippage")]
    [InlineData("left")]
    [InlineData("filled_amount")]
    [InlineData("fill_price")]
    [InlineData("filled_total")]
    [InlineData("avg_deal_price")]
    [InlineData("fee")]
    [InlineData("point_fee")]
    [InlineData("gt_fee")]
    [InlineData("gt_maker_fee")]
    [InlineData("gt_taker_fee")]
    [InlineData("rebated_fee")]
    public async Task Financial_fields_reject_localized_lossy_and_unquoted_values(string name)
    {
        foreach (var token in new[] { "\"1,00\"", "\"1e-60\"", "\"0.12345678901234567890123456789\"",
            "\"79228162514264337593543950336\"", "1", "0.1234567890123456789012345678", "true" })
            await RejectFinancialField("\"" + name + "\":" + token);
    }

    [Theory]
    [InlineData("\"amount\":null")]
    [InlineData("\"filled_total\":null")]
    [InlineData("\"fee\":\"\"")]
    [InlineData("\"fee\":\"1\\u0000\"")]
    [InlineData("\"fee\":\"1\",\"fee\":\"2\"")]
    [InlineData("\"stop_loss\":{\"trigger_price\":1.234567890123456789012345678999}")]
    [InlineData("\"stop_loss\":{\"order_price\":\"1,00\"}")]
    [InlineData("\"stop_profit\":{\"trigger_price\":\"1e-60\"}")]
    [InlineData("\"stop_profit\":{\"order_price\":true}")]
    [InlineData("\"stop_profit\":{\"Trigger_Price\":\"1,00\"}")]
    [InlineData("\"stop_loss\":{\"trigger_price\":\"1\",\"TRIGGER_PRICE\":\"2\"}")]
    public async Task Invalid_financial_tokens_are_not_replaced_by_defaults(string field)
        => await RejectFinancialField(field);

    private static async Task RejectFinancialField(string field)
    {
        foreach (var raw in new[] { false, true })
        {
            var prefix = "{\"id\":1,\"text\":\"t-one\"," + field;
            var json = prefix + "}";
            using var client = Client(json, raw, out var handler);
            var single = await client.Spot.PlaceOrderAsync(Order());
            Unconfirmed(single, handler, HttpStatusCode.Created, raw, json);
            Assert.Null(single.Data);

            json = """[{"id":2,"text":"t-two","succeeded":true},""" + prefix + ",\"succeeded\":true}]";
            using var batchClient = Client(json, raw, out var calls);
            var batch = await batchClient.Spot.PlaceOrdersAsync([Order(), Order("t-two")]);
            Unconfirmed(batch, calls, HttpStatusCode.OK, raw, json);
            Assert.Null(batch.Data);
        }
    }

    [Theory]
    [InlineData("\"amount\":\"0.1\"", false)]
    [InlineData("\"amount\":\"0.0010000000000000000000000001\"", false)]
    [InlineData("\"amount\":\"0.1\"", true)]
    [InlineData("\"price\":\"67000\"", false)]
    [InlineData("\"price\":\"65000.00000000000000000000001\"", false)]
    [InlineData("\"price\":\"\"", false)]
    [InlineData("\"price\":null", false)]
    public async Task Different_amount_or_unconfirmed_limit_price_keeps_reconciliation_data(string field, bool market)
    {
        var order = market ? Order() with { Type = GateSpotOrderType.Market, Price = null } : Order();
        foreach (var raw in new[] { false, true })
        {
            var prefix = "{\"id\":1,\"text\":\"t-one\"," + field;
            var json = prefix + "}";
            using var client = Client(json, raw, out var handler);
            var single = await client.Spot.PlaceOrderAsync(order);
            Unconfirmed(single, handler, HttpStatusCode.Created, raw, json);
            Assert.Equal(1, single.Data.OrderId);

            json = """[{"text":"t-two","succeeded":false,"label":"DENIED"},""" + prefix + ",\"succeeded\":true}]";
            using var batchClient = Client(json, raw, out var calls);
            var batch = await batchClient.Spot.PlaceOrdersAsync([order, Order("t-two")]);
            Unconfirmed(batch, calls, HttpStatusCode.OK, raw, json);
            Assert.False(batch.Data[0].Succeeded);
            Assert.True(batch.Data[1].Succeeded);
            Assert.Equal(1, batch.Data[1].Id);
            Assert.Equal(single.Data.Amount, batch.Data[1].Amount);
            Assert.Equal(single.Data.Price, batch.Data[1].Price);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Compare_numeric_order_values_not_format_fills_or_protection_levels(bool raw)
    {
        const string row = """
            {"text":"t-one","id":"1","amount":"1e-3","price":"65000.00","filled_total":"0.1234567890123456789012345678",
             "fill_price":"5.0","avg_deal_price":"64000","point_fee":null,"gt_fee":null,"iceberg":null,"slippage":null,
             "fee":"-0.0000000000000000000000000001","stop_profit":{"trigger_price":"67000.00","future_field":true},
             "stop_loss":null}
            """;
        var order = Order() with { StopProfit = new GateSpotOrderTpsl { TriggerPrice = "66000" } };
        var original = order with { };
        using var client = Client(row, raw, out var handler, sent: () => order.Amount = 2);
        var single = await client.Spot.PlaceOrderAsync(order);
        Assert.True(single.Success, single.Error?.ToString());
        Assert.Equal(0.1234567890123456789012345678m, single.Data.FilledTotal);
        Assert.Equal(-0.0000000000000000000000000001m, single.Data.Fee);
        Assert.Equal("67000.00", single.Data.StopProfit.TriggerPrice);
        Assert.Single(handler.Requests);
        if (raw) Assert.Equal(row, single.Raw);

        var json = """
            [{"text":"t-two","succeeded":true,"id":"2","price":"123.4","amount":"2.0"},
            """ + row.Replace("{\"text\"", "{\"succeeded\":true,\"text\"") + "]";
        using var batchClient = Client(json, raw, out var calls, sent: () => original.Price = 7);
        var batch = await batchClient.Spot.PlaceOrdersAsync([original, Order("t-two") with
        {
            Type = GateSpotOrderType.Market, Price = null, Side = GateSpotOrderSide.Sell, Amount = 2,
        }]);
        Assert.True(batch.Success, batch.Error?.ToString());
        Assert.Equal(123.4m, batch.Data[0].Price);
        Assert.Equal(single.Data.FilledTotal, batch.Data[1].FilledTotal);
        Assert.Equal(single.Data.StopProfit.TriggerPrice, batch.Data[1].StopProfit.TriggerPrice);
        Assert.Single(calls.Requests);
        if (raw) Assert.Equal(json, batch.Raw);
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
            GateSpotActionMode.Result => """{"id":12332324,"text":"t-abc123","status":"cancelled","create_time":1548000000.125,"left":"0.0005","filled_total":"0.1234567890123456789012345678"}""",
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

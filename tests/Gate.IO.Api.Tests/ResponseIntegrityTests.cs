using ApiSharp.Models;
using Gate.IO.Api.Bot;
using Gate.IO.Api.Otc;
using Gate.IO.Api.Spot;
using Gate.IO.Api.StockOptions;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests;

[Trait("Category", "Contract")]
public class ResponseIntegrityTests
{
    private const string Stop = """{"code":200,"message":"ok","data":{"strategy_id":"77","operation_status":"pending"}}""";
    private const string Bank = """{"code":0,"message":"ok","data":{"has_pending":true}}""";
    private const string Articles = """{"code":1,"message":"m","version":"v","data":{"total":0,"list":[]}}""";
    private const string Capacity = """[{"symbol":"X","position_side":"LONG","available_to_open_notional":12}]""";

    private static GateRestApiClient Client(string json, bool raw, out RecordingHttpMessageHandler handler)
    {
        handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Invalid<T>(RestCallResult<T> result, RecordingHttpMessageHandler handler) where T : class
    {
        Assert.Single(handler.Requests);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(HttpStatusCode.OK, result.Response!.StatusCode);
        Assert.Null(result.Error!.Data);
    }

    [Theory]
    [InlineData("""{"bank_id":"2","current_bank_id":"1"}""")]
    [InlineData("""{"current_bank_id":"1"}""")]
    [InlineData("""{"bank_id":"1\u0000"}""")]
    [InlineData("{}")]
    public async Task Bank_detail_never_substitutes_an_unverified_account(string data)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client("""{"code":0,"message":"ok","data":""" + data + "}", raw, out var handler);
            Invalid(await client.Otc.GetBankDetailAsync(1), handler);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Option_queries_withhold_mismatched_data_but_writes_keep_the_returned_id(bool raw)
    {
        using var read = Client("""{"label":"","timestamp":1,"data":{"order_id":"2","status":1}}""", raw, out var handler);
        Invalid(await read.StockOptions.GetOrderAsync(1), handler);
        using var write = Client("""{"label":"","timestamp":1,"data":{"id":"2"}}""", raw, out var calls);
        var result = await write.StockOptions.CancelOrderAsync(1);
        Assert.False(result.Success);
        Assert.Equal(2, result.Data.Data.Id);
        Assert.Single(calls.Requests);
    }

    [Theory]
    [InlineData("""[{"id":"1","succeeded":2}]""")]
    [InlineData("""[{"id":"1","succeeded":"true"}]""")]
    [InlineData("""[{"id":"1","succeeded":true,"label":"ORDER_NOT_FOUND"}]""")]
    public async Task Spot_batch_must_not_coerce_or_contradict_row_success(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Spot.AmendOrdersAsync([new GateSpotAmendRequest
                { Symbol = "BTC_USDT", OrderId = 1, Price = "1" }]), handler);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bot_typed_configuration_cannot_override_the_stop_loss(bool raw)
    {
        var json = JsonFixture.Parse("Docs/Bot/detail.success.json");
        json["data"]!["strategy_type"] = "spot_martingale";
        json["data"]!["configuration"] = Newtonsoft.Json.Linq.JObject.Parse(
            """{"stop_loss_per_cycle":"0.1","Stop_Loss_Per_Cycle":"0"}""");
        using var client = Client(json.ToString(), raw, out var handler);
        Invalid(await client.Bot.GetPortfolioDetailAsync("bot-strategy-001", GateBotStrategyType.SpotMartingale), handler);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Opaque_product_settings_and_bank_categories_keep_their_own_case(bool raw)
    {
        var json = JsonFixture.Parse("Docs/Bot/detail.success.json");
        json["data"]!["configuration"] = Newtonsoft.Json.Linq.JObject.Parse("""{"product":{"CustomKey":"v"}}""");
        using var bot = Client(json.ToString(), raw, out _);
        var detail = await bot.Bot.GetPortfolioDetailAsync("bot-strategy-001", GateBotStrategyType.SpotGrid);
        Assert.True(detail.Success);
        Assert.Equal("v", (string?)detail.Data.Configuration["product"]!["CustomKey"]);

        using var bank = Client("""{"code":0,"message":"ok","data":{"bank_id":"1","current_bank_id":"2","bank_materials":{"Evidence-A":[{"file_name":"display.pdf"}]}}}""", raw, out _);
        var account = await bank.Otc.GetBankDetailAsync(1);
        Assert.True(account.Success);
        Assert.Equal(2, account.Data.CurrentBankId);
        Assert.Equal("display.pdf", Assert.Single(account.Data.BankMaterials["Evidence-A"]).FileName);
    }

    [Theory]
    [InlineData(Stop + """{"code":400}""")]
    [InlineData("""{"code":200,"Code":400,"message":"ok","data":{"strategy_id":"77"}}""")]
    [InlineData("""{"code":200,"message":"ok","data":{"strategy_id":"77","operation_status":"rejected","Operation_Status":"pending"}}""")]
    public async Task Bot_cannot_overwrite_a_rejection(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Bot.StopPortfolioAsync("77", GateBotStrategyType.FuturesCombo), handler);
        }
    }

    [Theory]
    [InlineData(Bank + """{"code":7}""")]
    [InlineData("""{"code":0,"Code":7,"message":"ok","data":{}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"has_pending":true,"Has_Pending":false}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"quota":{"total_limit":0,"Total_Limit":4}}}""")]
    public async Task Bank_does_not_hide_conflicting_review_state(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Otc.GetBankSupplementSummaryAsync(), handler);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Upload_cannot_override_a_checked_value_or_append_another_document(bool raw)
    {
        var json = JsonFixture.Read("Docs/Otc/pre_upload.success.json");
        foreach (var bad in new[] { json + "{}", json.Replace("\"code\": 0", "\"code\": 0, \"Code\": 9"),
            json.Replace("\"url\":", "\"Url\":\"https://other.invalid\",\"url\":") })
        {
            using var client = Client(bad, raw, out var handler);
            Invalid(await client.Otc.CreatePreUploadAsync(GateOtcUploadContentType.Png), handler);
        }
    }

    [Theory]
    [InlineData(Articles + "{}")]
    [InlineData("""{"code":1,"code":2,"message":"m","version":"v","data":{"total":0,"list":[]}}""")]
    [InlineData("""{"code":1,"message":"m","version":"v","data":{"total":9,"Total":0,"list":[]}}""")]
    public async Task Announcements_keep_one_unambiguous_page(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Announcements.GetArticlesAsync(), handler);
        }
    }

    [Theory]
    [InlineData(Capacity + "[]")]
    [InlineData("""[{"symbol":"X","position_side":"LONG","available_to_open_notional":0,"available_to_open_notional":10}]""")]
    [InlineData("""[{"symbol":"X","position_side":"LONG","available_to_open_notional":0,"Available_To_Open_Notional":10}]""")]
    [InlineData("""[{"symbol":"X","position_side":"LONG","available_to_open_notional":"10"}]""")]
    public async Task CrossEx_cannot_change_a_zero_opening_limit(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.CrossEx.GetOpenCapacityAsync(), handler);
        }
    }

    [Theory]
    [InlineData("""{"data":{}}""")]
    [InlineData("""{"data":{"list":null}}""")]
    [InlineData("""{"data":{"list":[null]}}""")]
    [InlineData("""{"data":{"list":[{}]}}""")]
    [InlineData("""{"data":{"list":[4]}}""")]
    [InlineData("""{"data":{"list":[{"order_id":42}],"list":[]}}""")]
    [InlineData("""{"data":{"list":[{"order_id":42}],"List":[]}}""")]
    [InlineData("""{"data":{"list":[]}}{}""")]
    [InlineData("""{"data":{"list":[],"total":1.5}}""")]
    [InlineData("""{"data":{"list":[],"total_page":-1}}""")]
    public async Task Missing_or_malformed_stock_pages_are_not_empty_lists(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Stock.GetBalanceRecordsAsync(), handler);
            using var deals = Client(json, raw, out var second);
            Invalid(await deals.Stock.GetOrderDealsAsync(42), second);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stock_keeps_empty_pages_and_exact_ledger_values(bool raw)
    {
        using var empty = Client("""{"data":{"list":[]}}""", raw, out _);
        Assert.Empty((await empty.Stock.GetBalanceRecordsAsync()).Data.List);
        Assert.Empty((await empty.Stock.GetOrderDealsAsync(42)).Data.List);
        using var client = Client("""{"data":{"total":9007199254740993,"total_page":9,"list":[{"id":9007199254740993,"change":"-0.00001","detail":"2026-12-01T01:02:03Z"}]}}""", raw, out _);
        var page = (await client.Stock.GetBalanceRecordsAsync()).Data;
        var row = Assert.Single(page.List);
        Assert.Equal(9007199254740993, page.Total);
        Assert.Equal(9, page.TotalPages);
        Assert.Equal(page.Total, row.Id);
        Assert.Equal(-0.00001m, row.Change);
        Assert.Equal("2026-12-01T01:02:03Z", row.Detail);
    }

    [Theory]
    [InlineData("""{"data":{"success":false}}""")]
    [InlineData("""{"data":{"margin_feature":true}}""")]
    [InlineData("""{"data":{},"success":false}""")]
    [InlineData("""{"data":{},"message":"denied"}""")]
    [InlineData("""{"data":{},"label":"DENIED","label":""}""")]
    [InlineData("""{"data":{},"timestamp":9223372036854775808}""")]
    [InlineData("""{"data":null,"data":{}}""")]
    [InlineData("""{"data":{},"Data":{}}""")]
    [InlineData("""{"data":{}}{}""")]
    public async Task Stock_financing_requires_an_empty_object_and_no_conflict(string json)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            Invalid(await client.Stock.SetMarginFeatureAsync(false), handler);
        }
    }

    [Theory]
    [InlineData("""{"data":{}}""", false)]
    [InlineData("""{"data":{},"timestamp":1783411200000}""", true)]
    public async Task Stock_financing_keeps_the_explicit_choice_and_redacts_request_metadata(string json, bool enabled)
    {
        foreach (var raw in new[] { false, true })
        {
            using var client = Client(json, raw, out var handler);
            var result = await client.Stock.SetMarginFeatureAsync(enabled);
            Assert.True(result.Success);
            Assert.False(result.Data.HasValues);
            Assert.DoesNotContain("margin_feature", result.Request!.Body);
            Assert.Equal(enabled ? """{"margin_feature":true}""" : """{"margin_feature":false}""", Assert.Single(handler.Requests).Content);
        }
    }

    [Theory]
    [InlineData("\"success\":false")]
    [InlineData("\"id\":\"2\"")]
    [InlineData("\"order_id\":\"2\"")]
    [InlineData("\"message\":\"denied\"")]
    [InlineData("\"message\":null")]
    [InlineData("\"message\":\"\"")]
    [InlineData("\"code\":7")]
    public async Task Option_writes_never_ignore_competing_top_level_outcomes(string extra)
    {
        string Wrap(string data) => """{"label":"","timestamp":1,"data":""" + data + "," + extra + "}";
        foreach (var raw in new[] { false, true })
        {
            using var amend = Client(Wrap("""{"id":"1"}"""), raw, out var first);
            Invalid(await amend.StockOptions.UpdateOrderAsync(1, 1, 1), first);
            using var close = Client(Wrap("""{"order_id":"1"}"""), raw, out var second);
            Invalid(await close.StockOptions.ClosePositionAsync("X", 1, GateStockOptionOrderType.Market), second);
            using var cancel = Client(Wrap("""{"success":true}"""), raw, out var third);
            Invalid(await cancel.StockOptions.CancelAllOrdersAsync(), third);
        }
    }
}

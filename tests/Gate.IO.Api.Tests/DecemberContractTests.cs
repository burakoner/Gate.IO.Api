using Gate.IO.Api.Earn;
using Gate.IO.Api.Otc;
using Gate.IO.Api.Spot;
using Gate.IO.Api.Stock;
using Gate.IO.Api.Swap;
using Gate.IO.Api.Tests.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests;

[Trait("Category", "Contract")]
public class DecemberContractTests
{
    private static RecordingHttpMessageHandler Handler(string body) =>
        new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    [Fact]
    public async Task Both_options_views_return_the_same_fractional_notional_limit()
    {
        var handler = Handler("""{"user":9007199254740993,"position_notional_limit":"1234567890123456789.012345678"}""");
        using var client = Client(handler);
        var account = await client.Options.GetAccountAsync();
        var balance = await client.Options.GetBalanceAsync();
        Assert.Equal(1234567890123456789.012345678m, account.Data.PositionNotionalLimit);
        Assert.Equal(account.Data.PositionNotionalLimit, balance.Data.PositionNotionalLimit);
        Assert.All(handler.Requests, r => Assert.Equal("/api/v4/options/accounts", r.RequestUri.AbsolutePath));
    }

    [Fact]
    public async Task Earn_requires_a_deliberate_choice_before_sending()
    {
        var handler = Handler("""{"min_amount":"0.01"}""");
        using var client = Client(handler);
        var items = new[] { new GateEarnAutoInvestPortfolioItem { Asset = "AAPL", Ratio = 1 } };
#pragma warning disable CS0618
        await Assert.ThrowsAsync<ArgumentException>(() => client.Earn.GetAutoInvestMinimumAmountAsync("USDT", items));
#pragma warning restore CS0618
        await Assert.ThrowsAsync<ArgumentException>(() => client.Earn.GetAutoInvestMinimumAmountAsync(
            new GateEarnAutoInvestMinInvestAmountRequest { Money = "USDT", Items = items }));
        Assert.Empty(handler.Requests);
        Assert.True((await client.Earn.GetAutoInvestMinimumAmountAsync(GateEarnAutoInvestAssetType.Stock, "USDT", items)).Success);
        Assert.Equal(2, JObject.Parse(Assert.Single(handler.Requests).Content)["asset_type"]!.Value<int>());
    }

    [Fact]
    public async Task Earn_filters_are_independent_and_business_errors_override_data()
    {
        var handler = Handler("""{"code":71,"message":"unavailable","data":{"list":[],"total":0},"timestamp":123}""");
        using var client = Client(handler);
        var result = await client.Earn.GetFixedTermProductsAsync(new GateEarnFixedTermProductQueryRequest { Status = 0, ShowStatus = "1" });
        Assert.False(result.Success);
        Assert.Equal(71, result.Error!.Code);
        var query = Assert.Single(handler.Requests).RequestUri.Query;
        Assert.Contains("status=0", query);
        Assert.Contains("show_status=1", query);
    }

    [Fact]
    public async Task Spot_financing_and_rpi_are_opt_in_and_patch_uses_one_symbol_location()
    {
        var handler = Handler("""{"id":"9007199254740993","text":"t-test"}""");
        using var client = Client(handler);
        var order = new GateSpotOrderRequest
        {
            Symbol = "BTC_USDT", Side = GateSpotOrderSide.Buy, Type = GateSpotOrderType.Limit, Price = 10, Amount = 1,
            ClientOrderId = "t-test", Account = GateSpotAccountType.Spot,
        };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Spot.PlaceOrderAsync(order with { RpiTakerAccess = true }));
        var ioc = order with { TimeInForce = GateSpotTimeInForce.ImmediateOrCancel, RpiTakerAccess = true, UseEarn = true };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Spot.PlaceOrdersAsync([ioc]));
        Assert.Empty(handler.Requests);
        Assert.Equal(9007199254740993, (await client.Spot.PlaceOrderAsync(order)).Data.OrderId);
        Assert.True((await client.Spot.PlaceOrderAsync(ioc)).Success);
        Assert.True((await client.Spot.AmendOrderAsync(new GateSpotAmendRequest { Symbol = "BTC_USDT", OrderId = 9007199254740993, Price = "11" })).Success);
        foreach (var key in new[] { "use_earn", "rpi_taker_access" })
        {
            Assert.Null(JObject.Parse(handler.Requests[0].Content)[key]);
            Assert.Equal(JTokenType.Boolean, JObject.Parse(handler.Requests[1].Content)[key]!.Type);
            Assert.True(JObject.Parse(handler.Requests[1].Content)[key]!.Value<bool>());
        }
        Assert.DoesNotContain("currency_pair", handler.Requests[2].RequestUri.Query);
        Assert.Equal("BTC_USDT", (string?)JObject.Parse(handler.Requests[2].Content)["currency_pair"]);
    }

    [Theory]
    [InlineData("""{"use_earn":1}""")]
    [InlineData("""{"use_earn":"true"}""")]
    [InlineData("""{"rpi_taker_access":"true"}""")]
    public void Saved_order_cannot_grant_consent_via_coercion(string json)
        => Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateSpotOrderRequest>(json));

    [Fact]
    public async Task Stock_keeps_suspension_distinct_from_closed_and_missing_rates_distinct_from_zero()
    {
        var handler = Handler("""{"data":{"list":[{"trade_mode":5,"isin":"ABC","long_borrowing_rate":"","short_borrowing_rate":"0"}]}}""");
        using var client = Client(handler);
        var symbol = Assert.Single((await client.Stock.GetSymbolsAsync()).Data.List);
        Assert.Equal(GateStockTradeMode.Suspended, symbol.TradeMode);
        Assert.Null(symbol.LongBorrowingRate);
        Assert.Equal(0m, symbol.ShortBorrowingRate);
        Assert.Equal("ABC", symbol.Isin);
    }

    [Fact]
    public async Task Stock_signs_the_exact_margin_choice_deals_and_ledger_filters()
    {
        var handler = new RecordingHttpMessageHandler(request => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(request.RequestUri.AbsolutePath switch
            {
                "/api/v4/stock/users/margin-feature" => """{"data":{},"timestamp":1783411200000}""",
                "/api/v4/stock/orders/deals" => """{"data":{"list":[{"order_id":"9007199254740993","quantity":"0.02"}]}}""",
                "/api/v4/stock/users/balance-records" => """{"data":{"list":[{"change":"-0.00001"}]}}""",
                _ => throw new InvalidOperationException()
            }, Encoding.UTF8, "application/json")
        });
        using var client = Client(handler);
        Assert.True((await client.Stock.SetMarginFeatureAsync(false)).Success);
        var deal = Assert.Single((await client.Stock.GetOrderDealsAsync(9007199254740993, 1, 100)).Data.List);
        Assert.Equal(9007199254740993, deal.OrderId);
        Assert.Equal(0.02m, deal.Quantity);
        var ledger = await client.Stock.GetBalanceRecordsAsync(new GateStockBalanceRecordQueryRequest
            { StartId = 9007199254740993, IncludeDetail = false, BeginTime = 11, EndTime = 12, SortDirection = "desc" });
        Assert.Equal(-0.00001m, Assert.Single(ledger.Data.List).Change);
        Assert.Equal(HttpMethod.Put, handler.Requests[0].Method);
        Assert.False(JObject.Parse(handler.Requests[0].Content)["margin_feature"]!.Value<bool>());
        Assert.Contains("order_id=9007199254740993", handler.Requests[1].RequestUri.Query);
        Assert.Contains("start_id=9007199254740993", handler.Requests[2].RequestUri.Query);
        Assert.Contains("include_detail=false", handler.Requests[2].RequestUri.Query);
        Assert.All(handler.Requests, r => Assert.Contains("SIGN", r.Headers.Keys));
    }

    [Fact]
    public async Task Flash_swap_v1_pairs_are_public_and_not_legacy_orders()
    {
        var handler = Handler("""{"currency_pair":[{"market":"BTC_USDT","sell_asset":"BTC","buy_asset":"USDT","sell_min_amount":"0.01","sell_max_amount":"10","buy_min_amount":"1","buy_max_amount":"123456.012345678912345678"}]}""");
        using var client = Client(handler);
        var result = await client.FlashSwap.GetCurrencyPairsAsync("BTC", GateSwapSide.Sell, "global");
        Assert.Equal(123456.012345678912345678m, Assert.Single(result.Data).BuyMaximumAmount);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/flash-swap/v1/currency-pair", request.RequestUri.AbsolutePath);
        Assert.Contains("side=1", request.RequestUri.Query);
        Assert.Equal("global", Assert.Single(request.Headers["X-Gate-Region"]));
        Assert.DoesNotContain("SIGN", request.Headers.Keys);
    }

    [Fact]
    public async Task P2p_pre_upload_preserves_opaque_fields_without_uploading_files()
    {
        var handler = Handler("""{"code":0,"data":{"url":"https://example.invalid","fields":{"policy":"2026-12-02T00:00:00Z"},"file_key":"tmp/abc"}}""");
        using var client = Client(handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.P2p.PreUploadChatFileAsync("text/plain"));
        var result = await client.P2p.PreUploadChatFileAsync("image/webp");
        Assert.Equal("2026-12-02T00:00:00Z", result.Data.Fields["policy"]);
        Assert.Equal("tmp/abc", result.Data.FileKey);
        Assert.Contains("SIGN", Assert.Single(handler.Requests).Headers.Keys);
    }

    [Theory]
    [InlineData("""{"code":0,"data":{"url":"http://example.invalid","fields":{"policy":"secret"},"file_key":"abc"}}""")]
    [InlineData("""{"code":0,"data":{"url":"https://example.invalid","fields":{"policy":123},"file_key":"secret"}}""")]
    [InlineData("""{"code":3,"message":"secret"}""")]
    [InlineData("""{"code":0,"data":{"policy":"secret","other":""")]
    public async Task Bad_upload_credentials_do_not_surface_in_diagnostics(string json)
    {
        using var client = Client(Handler(json));
        var result = await client.P2p.PreUploadChatFileAsync("image/png");
        Assert.False(result.Success);
        Assert.DoesNotContain("secret", result.Error!.ToString());
        Assert.Null(result.Error.Data);
    }

    [Fact]
    public async Task Stablecoin_detail_scales_only_detail_amounts_and_preserves_merchant_reference()
    {
        var handler = Handler("""{"code":0,"message":"success","data":{"merchant_order_id":"SC-82","id":82,"uid":123456,"trade_no":"20261202000000000001","source":"global","pay_coin":"USDT","get_coin":"USDC","pay_amount":"100000000000","get_amount":"99900000000","actual_get_amount":"99900000000","rate":"100100100","status":"DONE","transfer_status":"DONE","client_order_id":"example-convert-order-1","paid_time":"2026-12-02 08:00:01","create_time":"2026-12-02 08:00:00","update_time":"2026-12-02 08:00:02","order_type":"1","order_type_text":"Online"},"timestamp":1796198402}""");
        using var client = Client(handler);
        var result = await client.Otc.GetStableCoinOrderAsync(merchantOrderId: "SC-82");
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(82, result.Data.Id);
        Assert.Equal("SC-82", result.Data.MerchantOrderId);
        Assert.Equal(100000000000m, result.Data.PayAmountScaled);
        Assert.Equal(1000m, result.Data.PayAmount);
        Assert.Equal(999m, result.Data.GetAmount);
        Assert.Equal(999m, result.Data.ActualGetAmount);
        Assert.Equal(1.001001m, result.Data.Rate);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/otc/stable_coin/order/detail", request.RequestUri.AbsolutePath);
        Assert.Equal("?merchant_order_id=SC-82", request.RequestUri.Query);
        Assert.Contains("SIGN", request.Headers.Keys);
    }

    [Fact]
    public async Task Otc_lookup_prevents_ambiguous_or_offline_merchant_queries()
    {
        var response = JsonFixture.Parse("Docs/Otc/fiat_order_detail.success.json");
        response["data"]!["merchant_order_id"] = "Fiat_1.a";
        var handler = Handler(response.ToString());
        using var client = Client(handler);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.GetStableCoinOrderAsync());
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.GetStableCoinOrderAsync(4, "SC-82"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.GetFiatOrderDetailAsync(merchantOrderId: "a", orderType: 2));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.GetFiatOrderDetailAsync(merchantOrderId: new string('A', 65)));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Otc.GetFiatOrderDetailAsync(merchantOrderId: "bad/ref"));
        Assert.Empty(handler.Requests);
        Assert.True((await client.Otc.GetFiatOrderDetailAsync(merchantOrderId: "Fiat_1.a", orderType: 1)).Success);
        var query = Assert.Single(handler.Requests).RequestUri.Query;
        Assert.Contains("merchant_order_id=Fiat_1.a", query);
        Assert.Contains("order_type=1", query);
    }

    [Fact]
    public async Task Both_creation_routes_preserve_order_identity_and_seconds_with_va_only_on_fiat()
    {
        var handler = Handler("""{"code":0,"message":"ok","timestamp":123,"data":{"order_id":9007199254740993,"merchant_order_id":"A-1"}}""");
        using var client = Client(handler);
        var fiat = await client.Otc.CreateFiatOrderAsync(new GateOtcFiatOrderRequest
        {
            Type = GateOtcOrderType.Buy, BankId = 1, QuoteToken = "test", FiatCurrency = "USD", CryptoCurrency = "USDT",
            FiatAmount = 1, CryptoAmount = 1, ReceiveType = GateOtcReceiveType.VirtualAccount, MerchantOrderId = "A-1",
        });
        var stable = await client.Otc.CreateStableCoinOrderAsync(new GateOtcStableCoinOrderRequest
        {
            PayCoin = "USDT", GetCoin = "USDC", Side = GateOtcQuoteSide.Pay, PayAmount = 1, GetAmount = 1,
            QuoteToken = "test", MerchantOrderId = "A-1",
        });
        foreach (var result in new[] { fiat, stable })
        {
            Assert.True(result.Success, result.Error?.ToString());
            Assert.Equal(9007199254740993, result.Data.Data.OrderId);
            Assert.Equal("A-1", result.Data.Data.MerchantOrderId);
            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(123).UtcDateTime, result.Data.Timestamp);
        }
        Assert.Equal("VA", (string?)JObject.Parse(handler.Requests[0].Content)["receive_type"]);
        Assert.Null(JObject.Parse(handler.Requests[1].Content)["receive_type"]);
        Assert.All(handler.Requests, r => Assert.Equal("A-1", (string?)JObject.Parse(r.Content)["merchant_order_id"]));
    }

    [Theory]
    [InlineData("""{"code":0,"message":"ok","data":{"pn":1,"ps":5,"total_pn":1,"count":1,"list":[]}}""")]
    [InlineData("""{"code":0,"message":"ok","data":{"pn":1,"ps":5,"total_pn":1,"count":1,"lists":[null]}}""")]
    [InlineData("""{"code":1,"message":"denied","data":{"pn":1,"ps":5,"total_pn":1,"count":1,"lists":[]}}""")]
    public async Task Malformed_or_rejected_pages_are_not_empty_successes(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.Otc.GetFiatOrdersAsync()).Success);
        Assert.False((await client.Otc.GetStableCoinOrdersAsync()).Success);
    }

    [Fact]
    public async Task Bank_filters_keep_false_and_distinguish_capacity_from_trading_eligibility()
    {
        var handler = Handler("""{"code":0,"message":"ok","timestamp":123,"data":{"lists":[{"id":"21","bank_name":"ABC","bank_account_name":"A","current_bank_id":"9007199254740993","can_order":false,"trade_block_reason":"BANK_COOLING_OFF","cooling_off_remaining_seconds":3600}],"quota":{"active_remaining":1},"total_count":1}}""");
        using var client = Client(handler);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Otc.GetBankListAsync(new string('ü', 65)));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Otc.GetBankListAsync(bankName: new string('B', 256)));
        var result = await client.Otc.GetBankListAsync("EX00", "ABC", false);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(1, result.Data.Quota.ActiveRemaining);
        var bank = Assert.Single(result.Data.Lists);
        Assert.Equal(9007199254740993, bank.CurrentBankId);
        Assert.False(bank.CanOrder);
        Assert.Equal(3600, bank.CoolingOffRemainingSeconds);
        var query = Assert.Single(handler.Requests).RequestUri.Query;
        Assert.Contains("is_same_name_account=0", query);
        Assert.Contains("iban=EX00", query);
        Assert.Contains("bank_name=ABC", query);
    }

    [Fact]
    public async Task Tradfi_log_and_order_identity_are_distinct_and_exact()
    {
        var handler = Handler("""{"data":{"order_id":9007199254740993,"log_id":9223372036854775807,"symbol":"AUDUSD","state":4,"price_type":"market","volume":"0.01","price":"0.72221","side":2}}""");
        using var client = Client(handler);
        var result = await client.TradFi.GetOrderByLogIdAsync(long.MaxValue);
        Assert.Equal(long.MaxValue, result.Data.LogId);
        Assert.Equal(9007199254740993, result.Data.OrderId);
        Assert.Equal(0.72221m, result.Data.Price);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/tradfi/orders/log/9223372036854775807", request.RequestUri.AbsolutePath);
        Assert.Contains("SIGN", request.Headers.Keys);
    }

    [Theory]
    [InlineData("""{"order_id":42,"symbol":"AUDUSD","state":"1","price":"2","price_tp":"1.5","price_sl":"0.8","volume":"1"}""")]
    [InlineData("""{"data":{"order_id":42,"symbol":"AUDUSD","state":"1","price":"2","volume":"1"}}""")]
    [InlineData("""{"data":{"order_id":42.5,"symbol":"AUDUSD","state":"1","price":"2","price_tp":"1.5","price_sl":"0.8","volume":"1"}}""")]
    public async Task Tradfi_update_needs_complete_nested_data(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.TradFi.UpdateOrderAsync(42, 2m, 1.5m, 0.8m)).Success);
    }

    [Fact]
    public async Task Partial_close_never_sends_missing_or_nonpositive_volume()
    {
        var handler = Handler("{}");
        using var client = Client(handler);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.ClosePositionAsync(10, 1));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.ClosePositionAsync(10, 1, 0));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.TradFi.ClosePositionAsync(10, 3));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Lending_maps_distinguish_unavailable_rates_and_reject_excess_currency_names()
    {
        var handler = Handler("""{"BTC":"0.000002","GT":"0","ETH":""}""");
        using var client = Client(handler);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Unified.GetEstimatedLendingRatesAsync(["BTC,ETH"]));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.IsolatedMargin.GetEstimatedInterestRateAsync(Enumerable.Repeat("BTC", 11)));
        var rates = await client.Unified.GetEstimatedLendingRatesAsync(["BTC", "GT", "ETH"]);
        Assert.Equal(0.000002m, rates.Data["BTC"]);
        Assert.Equal(0m, rates.Data["GT"]);
        Assert.Null(rates.Data["ETH"]);
        var request = Assert.Single(handler.Requests);
        Assert.Contains("currencies=BTC,GT,ETH", Uri.UnescapeDataString(request.RequestUri.Query));
        Assert.Contains("SIGN", request.Headers.Keys);

        using var isolated = Client(Handler("""{"BTC":"0.000002"}"""));
        Assert.Equal(0.000002m, (await isolated.IsolatedMargin.GetEstimatedInterestRateAsync(["BTC"])).Data["BTC"]);
    }

    [Theory]
    [InlineData("""{"BTC":"0.00000000000000000000000000001"}""")]
    [InlineData("""{"BTC":false}""")]
    public async Task Unrepresentable_rates_are_not_zero(string json)
    {
        using var client = Client(Handler(json));
        Assert.False((await client.Unified.GetEstimatedLendingRatesAsync(["BTC"])).Success);
        Assert.False((await client.IsolatedMargin.GetEstimatedInterestRateAsync(["BTC"])).Success);
    }

    [Fact]
    public async Task Single_spot_amendments_require_price_or_amount_and_limit_text()
    {
        var handler = Handler("{}");
        using var client = Client(handler);
        var change = new GateSpotAmendRequest { Symbol = "BTC_USDT", OrderId = 10, StopLoss = new GateSpotOrderTpsl() };
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Spot.AmendOrderAsync(change));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Spot.AmendOrderAsync(change with { Price = "10", AmendText = new string('a', 32) }));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Spot_tokens_keep_both_isins_and_split_multiplier()
    {
        using var client = Client(Handler("""{"currency":"XYZ","tokenized_security_info":{"underlying":"X","current_multiplier":"0.0125","isin":"ABC","token_isin":"DEF"}}"""));
        var token = (await client.Spot.GetCurrencyAsync("XYZ")).Data.TokenizedSecurityInfo;
        Assert.Equal("ABC", token.Isin);
        Assert.Equal("DEF", token.TokenIsin);
        Assert.Equal(0.0125m, token.CurrentMultiplier);
    }
}

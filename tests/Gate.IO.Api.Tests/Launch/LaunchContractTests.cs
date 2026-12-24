using Gate.IO.Api.Launch;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Gate.IO.Api.Tests.Launch;

[Trait("Category", "Contract")]
public class LaunchContractTests
{
    private static RecordingHttpMessageHandler Handler(string json = "{}", HttpStatusCode status = HttpStatusCode.OK)
        => new(_ => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

    private static GateRestApiClient Client(RecordingHttpMessageHandler handler, bool raw = false)
    {
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler), RawResponse = raw });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static void Signed(RecordedHttpRequest request)
    {
        Assert.Equal("key", Assert.Single(request.Headers["KEY"]));
        var timestamp = Assert.Single(request.Headers["Timestamp"]);
        var hash = Convert.ToHexString(SHA512.HashData(request.ContentBytes)).ToLowerInvariant();
        var payload = $"{request.Method.Method}\n{request.RequestUri.AbsolutePath}\n{WebUtility.UrlDecode(request.RequestUri.Query.TrimStart('?'))}\n{hash}\n{timestamp}";
        var signature = Convert.ToHexString(HMACSHA512.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
        Assert.Equal(signature, Assert.Single(request.Headers["SIGN"]));
    }

    private const long Id = 9007199254740993;
    private const string Ok = """{"success":true}""";
    private const string Pool = """
        [{"pid":9007199254740993,"name":"TEST","total_amount":"12.2001","start_timest":1775027285,
          "end_timest":1775289600,"days":3,"project_state":1,"reward_pools":[{"rid":81,"coin":"GT",
          "rate_year":"0.4567","already_buy_total_amount":"1800.05","personal_max_amount":"1500",
          "personal_min_amount":"0.0000000000000000000000001","transaction_config":[
          {"transaction_amount":123.4567890123456789012,"mortgage_limit":500}]}]}]
        """;

    private static RecordedHttpRequest Sent(RecordingHttpMessageHandler handler, string route, bool signed = true, bool post = false)
    {
        var wire = Assert.Single(handler.Requests);
        Assert.Equal("/api/v4/launch/" + route, wire.RequestUri.AbsolutePath);
        Assert.Equal(post ? HttpMethod.Post : HttpMethod.Get, wire.Method);
        if (signed) Signed(wire);
        else
        {
            Assert.DoesNotContain("KEY", wire.Headers.Keys);
            Assert.DoesNotContain("SIGN", wire.Headers.Keys);
            Assert.DoesNotContain("Timestamp", wire.Headers.Keys);
        }
        return wire;
    }

    private static Dictionary<string, string> Query(RecordedHttpRequest wire)
        => wire.RequestUri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('=', 2)).ToDictionary(x => x[0], x => WebUtility.UrlDecode(x[1]));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PoolDiscovery_IsPublicAndPreservesNestedRequirements(bool raw)
    {
        var handler = Handler(Pool);
        using var client = Client(handler, raw);
        var result = await client.Launch.GetLaunchPoolProjectsAsync(GateLaunchPoolStatus.OngoingAndWarmingUp,
            "GT", "X & Y", 2, GateLaunchPoolSort.Ascending, 3, 30);
        Assert.True(result.Success, result.Error?.ToString());
        var query = Query(Sent(handler, "project-list", false));
        Assert.Equal(7, query.Count);
        Assert.Equal("4", query["status"]);
        Assert.Equal("GT", query["mortgageCoin"]);
        Assert.Equal("X & Y", query["searchCoin"]);
        Assert.Equal("2", query["limitRule"]);
        Assert.Equal("2", query["sortType"]);
        Assert.Equal("3", query["page"]);
        Assert.Equal("30", query["pageSize"]);
        var project = Assert.Single(result.Data);
        Assert.Equal(Id, project.ProjectId);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1775027285).UtcDateTime, project.StartTime);
        var reward = Assert.Single(project.RewardPools);
        Assert.Equal(81, reward.RewardPoolId);
        Assert.Equal(0.0000000000000000000000001m, reward.PersonalMinAmount);
        var requirement = Assert.Single(reward.TransactionConfig);
        Assert.Equal(123.4567890123456789012m, requirement.TransactionAmount);
        Assert.Equal(500m, requirement.MortgageLimit);
        var copy = JsonConvert.DeserializeObject<GateLaunchPoolRequirement>(JsonConvert.SerializeObject(requirement));
        Assert.Equal(requirement, copy);
        if (raw) Assert.Equal(Pool, result.Raw);
        else Assert.True(string.IsNullOrEmpty(result.Raw));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StakeAndRedeem_SignExactDecimalStringsAndIntegerIds(bool stake)
    {
        const decimal amount = 1.00000000000000000000000001m;
        var handler = Handler(stake ? """{"flow_id":9007199254740993}""" : Ok);
        using var client = Client(handler);
        if (stake)
        {
            var request = new GateLaunchPoolOrderRequest { ProjectId = Id, RewardPoolId = 90, Amount = amount };
            var copy = JsonConvert.DeserializeObject<GateLaunchPoolOrderRequest>(JsonConvert.SerializeObject(request));
            Assert.Equal(request, copy);
            var order = await client.Launch.CreateLaunchPoolOrderAsync(copy!);
            Assert.True(order.Success, order.Error?.ToString());
            Assert.Equal(Id, order.Data.FlowId);
            Assert.DoesNotContain("amount", order.Request!.Body);
        }
        else
        {
            var result = await client.Launch.RedeemLaunchPoolAsync(Id, 90, amount);
            Assert.True(result.Success, result.Error?.ToString());
            Assert.True(result.Data.Success);
        }
        var wire = Sent(handler, stake ? "create-order" : "redeem", post: true);
        var json = JObject.Parse(wire.Content);
        Assert.Equal(3, json.Count);
        Assert.Equal(JTokenType.Integer, json["pid"]!.Type);
        Assert.Equal(JTokenType.Integer, json["rid"]!.Type);
        Assert.Equal(Id, (long)json["pid"]!);
        Assert.Equal(90, (long)json["rid"]!);
        Assert.Equal(JTokenType.String, json["amount"]!.Type);
        Assert.Equal("1.00000000000000000000000001", (string?)json["amount"]);
    }

    [Fact]
    public async Task PoolRecords_UseDifferentDatesFieldNamesAndCurrencies()
    {
        var handler = Handler("""
            [{"create_timest":"2026-03-17 19:11:11","reward_coin":"ABC","coin":"GT","type":2,"amount":"13.5","id":9007199254740993}]
            """);
        using var client = Client(handler);
        var pledges = await client.Launch.GetLaunchPoolPledgeRecordsAsync(Id, 30, GateLaunchPoolPledgeType.Redeem,
            "2026-03-17 00:00:00", "2026-03-17 23:59:59", "GT");
        Assert.True(pledges.Success, pledges.Error?.ToString());
        var row = Assert.Single(pledges.Data);
        Assert.Equal(Id, row.Id);
        Assert.Equal("2026-03-17 19:11:11", row.CreateTime);
        var query = Query(Sent(handler, "user-pledge-records"));
        Assert.Equal(6, query.Count);
        Assert.Equal("2", query["type"]);
        Assert.Equal("GT", query["coin"]);
        Assert.Equal(Id.ToString(), query["page"]);
        Assert.Equal("30", query["pageSize"]);
        Assert.Equal("2026-03-17 00:00:00", query["startTime"]);
        Assert.Equal("2026-03-17 23:59:59", query["endTime"]);

        var second = Handler("""
            [{"reward_timest":"2026-03-17","coin":"ABC","valid_mortgage_amount":"123.5","amount_base":"2.34","amount_ext":"0"}]
            """);
        using var rewardsClient = Client(second);
        var rewards = await rewardsClient.Launch.GetLaunchPoolRewardRecordsAsync(1, 30, DateTime.UnixEpoch.AddSeconds(1710000000),
            DateTime.UnixEpoch.AddSeconds(1710000001), "ABC");
        Assert.True(rewards.Success, rewards.Error?.ToString());
        Assert.Equal(2.34m, Assert.Single(rewards.Data).AmountBase);
        var rewardQuery = Query(Sent(second, "get-user-reward-records"));
        Assert.Equal(5, rewardQuery.Count);
        Assert.Equal("ABC", rewardQuery["coin"]);
        Assert.Equal("1710000000", rewardQuery["start_time"]);
        Assert.Equal("1710000001", rewardQuery["end_time"]);
        Assert.Equal("30", rewardQuery["pageSize"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HodlerProjectList_SignsOnlyOnExplicitRequest(bool signed)
    {
        var handler = Handler("""
            [{"hodler_id":"9007199254740993","name":"Test","asset":"ABC","status":"PREHEAT","total_amount":"999999.9",
              "open_timest":"2026-03-09 16:00:00","close_timest":"2026-04-08 16:00:00","per_gt_reward_token":"",
              "user_count":"9007199254740993","max_queue_amount":"10000"}]
            """);
        using var client = Client(handler, signed);
        var response = signed
            ? await client.Launch.GetHodlerAirdropProjectsAsync(GateHodlerAirdropStatus.Active, "X & Y", true, 2, 50, signed: true)
            : await client.Launch.GetHodlerAirdropProjectsAsync(GateHodlerAirdropStatus.Active, "X & Y", true, 2, 50);
        Assert.True(response.Success, response.Error?.ToString());
        var project = Assert.Single(response.Data);
        Assert.Equal(Id, project.HodlerId);
        Assert.Equal(Id, project.UserCount);
        Assert.Null(project.RewardPerGt);
        Assert.Equal(10000m, project.MaxQueueAmount);
        Assert.Equal(DateTimeKind.Utc, project.OpenTime.Kind);
        Assert.Equal("9007199254740993", (string?)JObject.FromObject(project)["hodler_id"]);
        var query = Query(Sent(handler, "hodler-airdrop/project-list", signed));
        Assert.Equal(5, query.Count);
        Assert.Equal("ACTIVE", query["status"]);
        Assert.Equal("X & Y", query["keyword"]);
        Assert.Equal("1", query["join"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("50", query["size"]);
    }

    [Fact]
    public async Task JoinHodler_IsOneSignedIntegerInstruction()
    {
        var handler = Handler("""{"interest_coin":["ABC","DEF"]}""");
        using var client = Client(handler);
        var result = await client.Launch.JoinHodlerAirdropAsync(Id);
        Assert.True(result.Success, result.Error?.ToString());
        Assert.Equal(new[] { "ABC", "DEF" }, result.Data.InterestCoins);
        Assert.Equal("""{"hodler_id":9007199254740993}""", Sent(handler, "hodler-airdrop/order", post: true).Content);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HodlerHistory_KeepsPendingSeparateFromZero(bool orders)
    {
        var handler = Handler(orders
            ? """[{"hodler_id":"12","asset":"ABC","user_gt_avg_amount":"123.45","receive_amount_base":"","receive_amount_ext":"","close_timest":"2026-04-08 16:00:00"}]"""
            : """[{"hodler_id":"12","asset":"ABC","receive_amount_base":"0","receive_amount_ext":"1.01","delivery_timest":"","exchange":"0"}]""");
        using var client = Client(handler);
        var start = DateTime.UnixEpoch.AddSeconds(1700000001);
        var end = start.AddSeconds(9);
        if (orders)
        {
            var result = await client.Launch.GetHodlerAirdropOrderRecordsAsync("ABC", start, end, 3, 100);
            Assert.True(result.Success, result.Error?.ToString());
            var item = Assert.Single(result.Data);
            Assert.Null(item.ReceiveAmountBase);
            Assert.Null(item.ReceiveAmountExt);
            Assert.Equal(123.45m, item.UserGtAverageAmount);
        }
        else
        {
            var result = await client.Launch.GetHodlerAirdropRecordsAsync("ABC", start, end, 3, 100);
            Assert.True(result.Success, result.Error?.ToString());
            var item = Assert.Single(result.Data);
            Assert.Equal(0m, item.ReceiveAmountBase);
            Assert.Equal(1.01m, item.ReceiveAmountExt);
            Assert.Null(item.DeliveryTime);
            var copy = JsonConvert.DeserializeObject<GateHodlerAirdropRecord>(JsonConvert.SerializeObject(item));
            Assert.Null(copy!.DeliveryTime);
            Assert.Equal("0", item.Exchange);
        }
        var query = Query(Sent(handler, "hodler-airdrop/" + (orders ? "user-order-records" : "user-airdrop-records")));
        Assert.Equal(5, query.Count);
        Assert.Equal("ABC", query["keyword"]);
        Assert.Equal("1700000001", query["start_timest"]);
        Assert.Equal("1700000010", query["end_timest"]);
        Assert.Equal("3", query["page"]);
        Assert.Equal("100", query["size"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CandyList_UsesOffsetAndOptInSigning(bool signed)
    {
        var handler = Handler("""
            [{"id":9007199254740993,"currency":"ABC","total_rewards":"1000000.00","start_time":"2024-05-16 08:00:00(UTC)",
              "end_time":"2024-05-23 08:00:00(UTC)","rule_name":["spot","trading_bot"],"participants":12345,"user_max_rewards":"100.50"}]
            """);
        using var client = Client(handler, signed);
        var result = signed
            ? await client.Launch.GetCandyDropActivitiesAsync(GateCandyDropActivityStatus.Ongoing, GateCandyDropRule.TradingBot,
                GateCandyDropRegistrationStatus.Unregistered, "ABC", 30, 0, signed: true)
            : await client.Launch.GetCandyDropActivitiesAsync(GateCandyDropActivityStatus.Ongoing, GateCandyDropRule.TradingBot,
                GateCandyDropRegistrationStatus.Unregistered, "ABC", 30, 0);
        Assert.True(result.Success, result.Error?.ToString());
        var item = Assert.Single(result.Data);
        Assert.Equal(Id, item.Id);
        Assert.Equal(12345, item.Participants);
        Assert.Equal(100.5m, item.UserMaxRewards);
        Assert.Equal(new[] { "spot", "trading_bot" }, item.RuleNames);
        Assert.Equal(DateTimeKind.Utc, item.StartTime!.Value.Kind);
        var query = Query(Sent(handler, "candydrop/activity-list", signed));
        Assert.Equal(6, query.Count);
        Assert.Equal("ongoing", query["status"]);
        Assert.Equal("trading_bot", query["rule_name"]);
        Assert.Equal("unregistered", query["register_status"]);
        Assert.Equal("ABC", query["currency"]);
        Assert.Equal("30", query["limit"]);
        Assert.Equal("0", query["offset"]);
    }

    [Fact]
    public async Task CandyRulesAndProgress_KeepDistinctTaskShapesAndAuthentication()
    {
        var handler = Handler("""
            {"currency":"ABC","total_rewards":"1200.4","prize_pools":[{"prize_pool_type":1,"prize_all":"500.25",
             "prize_limit":"20.5","tasks":[{"task_name":"Trade","task_desc":"Trade 100 USDT","exclusive_label":"-"}]}]}
            """);
        using var client = Client(handler);
        var rules = await client.Launch.GetCandyDropActivityRulesAsync(Id);
        Assert.True(rules.Success, rules.Error?.ToString());
        Assert.Equal($"?activity_id={Id}", Sent(handler, "candydrop/activity-rules", false).RequestUri.Query);
        var pool = Assert.Single(rules.Data.PrizePools);
        Assert.Equal(500.25m, pool.PrizeAll);
        Assert.Equal(20.5m, pool.PrizeLimit);
        Assert.Equal("-", Assert.Single(pool.Tasks).ExclusiveLabel);

        var second = Handler("""{"currency":"ABC","tasks":[{"task_name":"Trade","task_desc":"Trade 100 USDT","value":"50.00"}]}""");
        using var personal = Client(second);
        var progress = await personal.Launch.GetCandyDropTaskProgressAsync(currency: "ABC");
        Assert.True(progress.Success, progress.Error?.ToString());
        Assert.Equal("?currency=ABC", Sent(second, "candydrop/task-progress").RequestUri.Query);
        Assert.Equal("50.00", Assert.Single(progress.Data.Tasks).Value);
        Assert.Null(progress.Data.TotalRewards);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CandyRegistration_RequiresCurrencyAndOmitsAbsentId(bool includeId)
    {
        var handler = Handler(Ok);
        using var client = Client(handler);
        var result = await client.Launch.RegisterCandyDropAsync("ABC", includeId ? Id : null);
        Assert.True(result.Success, result.Error?.ToString());
        var json = JObject.Parse(Sent(handler, "candydrop/register", post: true).Content);
        Assert.Equal(includeId ? 2 : 1, json.Count);
        Assert.Equal("ABC", (string?)json["currency"]);
        if (includeId)
        {
            Assert.Equal(JTokenType.Integer, json["activity_id"]!.Type);
            Assert.Equal(Id, (long)json["activity_id"]!);
        }
        else Assert.Null(json["activity_id"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CandyHistory_UsesPageAndLimit(bool participation)
    {
        var handler = Handler(participation
            ? """[{"id":9007199254740993,"currency":"ABC","status":"not_win","register_time":"2024-05-16 08:00:00(UTC)"}]"""
            : """[{"currency":"ABC","airdrop_time":"2024-05-16 08:00:00(UTC)","rewards":"10.50","convert_amount":"1.25"}]""");
        using var client = Client(handler);
        var start = DateTime.UnixEpoch.AddSeconds(1710000000);
        var end = start.AddSeconds(10);
        if (participation)
        {
            var result = await client.Launch.GetCandyDropParticipationRecordsAsync("ABC", GateCandyDropParticipationStatus.NotWon, start, end, 2, 15);
            Assert.True(result.Success, result.Error?.ToString());
            Assert.Equal(Id, Assert.Single(result.Data).Id);
        }
        else
        {
            var result = await client.Launch.GetCandyDropAirdropRecordsAsync("ABC", start, end, 2, 15);
            Assert.True(result.Success, result.Error?.ToString());
            Assert.Equal(1.25m, Assert.Single(result.Data).ConvertAmount);
        }
        var query = Query(Sent(handler, "candydrop/" + (participation ? "participation-records" : "airdrop-records")));
        Assert.Equal(participation ? 6 : 5, query.Count);
        Assert.Equal("ABC", query["currency"]);
        if (participation) Assert.Equal("not_win", query["status"]);
        Assert.Equal("1710000000", query["start_time"]);
        Assert.Equal("1710000010", query["end_time"]);
        Assert.Equal("2", query["page"]);
        Assert.Equal("15", query["limit"]);
    }

    [Theory]
    [InlineData("""{"success":true}{"success":false}""")]
    [InlineData("""{"success":false}""")]
    [InlineData("""{"success":1}""")]
    [InlineData("""{"Success":true}""")]
    [InlineData("""{"success":"true"}""")]
    [InlineData("""{"success":null}""")]
    [InlineData("""{"success":false,"success":true}""")]
    [InlineData("""{"success":false,"Success":true}""")]
    [InlineData("""{"success":true,"label":"FORBIDDEN","message":"blocked"}""")]
    [InlineData("{}")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[true]")]
    public async Task RegistrationAndRedemption_RequireConfirmedSuccess(string response)
    {
        foreach (var raw in new[] { false, true })
        {
            var handler = Handler(response);
            using var client = Client(handler, raw);
            var redeemed = await client.Launch.RedeemLaunchPoolAsync(1, 2, 3);
            var registered = await client.Launch.RegisterCandyDropAsync("ABC");
            Assert.False(redeemed.Success, response);
            Assert.False(registered.Success, response);
            Assert.Equal(2, handler.Requests.Count);
        }
    }

    [Theory]
    [InlineData("""{"flow_id":1,"success":false}""")]
    [InlineData("""{"flow_id":1.2}""")]
    [InlineData("""{"flow_id":"1"}""")]
    [InlineData("""{"flow_id":0}""")]
    [InlineData("""{"flow_id":1,"Flow_Id":2}""")]
    [InlineData("""{"flow_id":9223372036854775808}""")]
    [InlineData("""{"flow_id":1,"flow_id":2}""")]
    [InlineData("""{"flow_id":null}""")]
    [InlineData("""{"success":true}""")]
    [InlineData("{}")]
    public async Task Staking_RequiresAnExactFlowId(string json)
    {
        var handler = Handler(json);
        using var client = Client(handler);
        var result = await client.Launch.CreateLaunchPoolOrderAsync(1, 1, 1m);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Null(result.Error!.Data);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("""{"interest_coin":[]}""")]
    [InlineData("""{"interest_coin":["ABC",""]}""")]
    [InlineData("""{"interest_coin":[null]}""")]
    [InlineData("""{"interest_coin":[123]}""")]
    [InlineData("""{"interest_coin":null}""")]
    [InlineData("""{"interest_coin":["ABC"],"Interest_Coin":["XYZ"]}""")]
    [InlineData("""{"success":true}""")]
    public async Task Joining_RequiresUnambiguousCurrencies(string response)
    {
        var handler = Handler(response);
        using var client = Client(handler);
        var result = await client.Launch.JoinHodlerAirdropAsync(Id);
        Assert.False(result.Success);
        Assert.Null(result.Data);
        Sent(handler, "hodler-airdrop/order", post: true);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task RejectedOrders_RetainStatusAndLabelWithoutRetry(HttpStatusCode status)
    {
        var handler = Handler("""{"label":"INELIGIBLE","message":"not eligible"}""", status);
        using var client = Client(handler);
        var result = await client.Launch.JoinHodlerAirdropAsync(Id);
        Assert.False(result.Success);
        Assert.Equal(status, result.Response!.StatusCode);
        Assert.Equal("INELIGIBLE", result.Error!.Data);
        Assert.Null(result.Data);
        Sent(handler, "hodler-airdrop/order", post: true);
    }

    [Theory]
    [InlineData("""{"pid":1,"rid":2,"amount":"3","Amount":"4"}""")]
    [InlineData("""{"pid":1,"rid":2,"amount":"3","amount":"4"}""")]
    [InlineData("""{"pid":1,"rid":2,"amount":"3","all":true}""")]
    [InlineData("""{"pid":1.1,"rid":2,"amount":"3"}""")]
    [InlineData("""{"pid":1,"rid":2,"amount":0.1}""")]
    [InlineData("""{"pid":1,"rid":2,"amount":"1e-29"}""")]
    [InlineData("""{"pid":1,"amount":"3"}""")]
    public void AmbiguousOrLossySavedAmounts_AreRejected(string json)
    {
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateLaunchPoolOrderRequest>(json));
        Assert.ThrowsAny<JsonException>(() => JsonConvert.DeserializeObject<GateLaunchPoolRedeemRequest>(json));
    }

    [Fact]
    public async Task UnsafeInstructionsAndInvalidFilters_StopBeforeHttp()
    {
        var handler = Handler();
        using var client = Client(handler);
        var api = client.Launch;
        var start = DateTime.UnixEpoch.AddDays(5);
        var end = start.AddSeconds(-1);
        foreach (var call in new Func<Task>[]
        {
            () => api.CreateLaunchPoolOrderAsync(0, 2, 1m),
            () => api.CreateLaunchPoolOrderAsync(1, 2, -1m),
            () => api.RedeemLaunchPoolAsync(1, -1, 1m),
            () => api.RedeemLaunchPoolAsync(1, 2, 0m),
            () => api.JoinHodlerAirdropAsync(0),
            () => api.RegisterCandyDropAsync(" ", 1),
            () => api.RegisterCandyDropAsync("ABC", 0),
            () => api.GetLaunchPoolProjectsAsync((GateLaunchPoolStatus)5),
            () => api.GetLaunchPoolProjectsAsync(limitRule: 3),
            () => api.GetLaunchPoolProjectsAsync(pageSize: 31),
            () => api.GetLaunchPoolPledgeRecordsAsync(startTime: "2026-02-30 00:00:00"),
            () => api.GetLaunchPoolPledgeRecordsAsync(startTime: "2026-02-02 00:00:00", endTime: "2026-02-01 00:00:00"),
            () => api.GetLaunchPoolRewardRecordsAsync(startTime: start, endTime: end),
            () => api.GetHodlerAirdropProjectsAsync(size: 0),
            () => api.GetHodlerAirdropRecordsAsync(page: 0),
            () => api.GetCandyDropActivitiesAsync(offset: -1),
            () => api.GetCandyDropActivitiesAsync(ruleName: (GateCandyDropRule)999),
            () => api.GetCandyDropActivityRulesAsync(),
            () => api.GetCandyDropTaskProgressAsync(currency: " "),
            () => api.GetCandyDropParticipationRecordsAsync(page: -1),
            () => api.GetCandyDropAirdropRecordsAsync(limit: 31),
        })
            await Assert.ThrowsAnyAsync<ArgumentException>(call);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("""[{"hodler_id":"12","asset":"ABC"}]""")]
    [InlineData("""[{"hodler_id":"12","asset":"ABC","delivery_timest":null}]""")]
    [InlineData("""[{"hodler_id":"12","asset":"ABC","delivery_timest":"not a date"}]""")]
    [InlineData("""[{"hodler_id":"9223372036854775808","asset":"ABC","delivery_timest":""}]""")]
    public async Task DistributionRecords_RequireIdAndDeliveryField(string response)
    {
        var handler = Handler(response);
        using var client = Client(handler);
        var result = await client.Launch.GetHodlerAirdropRecordsAsync();
        Assert.False(result.Success);
        Assert.Null(result.Data);
    }

    [Theory]
    [InlineData("""[null]""")]
    [InlineData("""[{}]""")]
    [InlineData("""[{"pid":1}]""")]
    public async Task MalformedPools_DoNotReturnDefaultBalances(string response)
    {
        foreach (var raw in new[] { true, false })
        {
            var handler = Handler(response);
            using var client = Client(handler, raw);
            var result = await client.Launch.GetLaunchPoolProjectsAsync();
            Assert.False(result.Success);
            Assert.Null(result.Data);
            Assert.Null(result.Error!.Data);
        }
    }

    [Fact]
    public void Integral_launch_fields_survive_in_memory_json_round_trip()
    {
        var item = new GateCandyDropPrizePool { PrizePoolType = 1, PrizeAll = 2.13m };
        Assert.Equal(item, JObject.FromObject(item).ToObject<GateCandyDropPrizePool>());
    }
}

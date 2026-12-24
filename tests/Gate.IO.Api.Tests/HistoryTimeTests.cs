using Gate.IO.Api.Earn;
using Gate.IO.Api.Launch;
using Gate.IO.Api.StockOptions;
using Gate.IO.Api.Tests.Infrastructure;
using System.Net;
using System.Text;

namespace Gate.IO.Api.Tests;

[Trait("Category", "Contract")]
public class HistoryTimeTests
{
    private static readonly DateTime Utc = DateTimeOffset.FromUnixTimeSeconds(1775289600).UtcDateTime;
    private static readonly string[] Routes =
    [
        "stock_options/orders/history", "earn/dual/orders", "earn/dual/stock/orders", "earn/fixed-term/user/history",
        "launch/get-user-reward-records", "launch/hodler-airdrop/user-order-records", "launch/hodler-airdrop/user-airdrop-records",
        "launch/candydrop/participation-records", "launch/candydrop/airdrop-records",
    ];

    public static IEnumerable<object[]> HistoryRoutes() => Routes.Select(route => new object[] { route });
    public static IEnumerable<object[]> TimeCases() => from route in Routes
        from kind in new[] { DateTimeKind.Utc, DateTimeKind.Local, DateTimeKind.Unspecified } select new object[] { route, kind };

    private static DateTime InKind(DateTime utc, DateTimeKind kind)
        => kind == DateTimeKind.Local ? utc.ToLocalTime() : DateTime.SpecifyKind(utc, kind);

    private static GateRestApiClient Client(out RecordingHttpMessageHandler handler)
    {
        handler = new(request =>
        {
            var json = request.RequestUri.AbsolutePath switch
            {
                "/api/v4/stock_options/orders/history" => """{"label":"","timestamp":1775289600000,"data":{"list":[]}}""",
                "/api/v4/earn/fixed-term/user/history" => """{"code":0,"message":"","data":{"list":[]}}""",
                _ => "[]",
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        });
        var client = new GateRestApiClient(new GateRestApiClientOptions { HttpClient = new HttpClient(handler) });
        client.SetApiCredentials("key", "secret");
        return client;
    }

    private static Task Call(GateRestApiClient client, string route, DateTime? start, DateTime? end) => route switch
    {
        "stock_options/orders/history" => client.StockOptions.GetOrderHistoryAsync(beginTime: start, endTime: end),
        "earn/dual/orders" => client.Earn.GetDualInvestmentOrdersAsync(start, end),
        "earn/dual/stock/orders" => client.Earn.GetStockDualInvestmentOrdersAsync(start, end),
        "earn/fixed-term/user/history" => client.Earn.GetFixedTermHistoryAsync(GateEarnFixedTermHistoryType.Subscription, startAt: start, endAt: end),
        "launch/get-user-reward-records" => client.Launch.GetLaunchPoolRewardRecordsAsync(startTime: start, endTime: end),
        "launch/hodler-airdrop/user-order-records" => client.Launch.GetHodlerAirdropOrderRecordsAsync(startTime: start, endTime: end),
        "launch/hodler-airdrop/user-airdrop-records" => client.Launch.GetHodlerAirdropRecordsAsync(startTime: start, endTime: end),
        "launch/candydrop/participation-records" => client.Launch.GetCandyDropParticipationRecordsAsync(startTime: start, endTime: end),
        "launch/candydrop/airdrop-records" => client.Launch.GetCandyDropAirdropRecordsAsync(startTime: start, endTime: end),
        _ => throw new ArgumentException(nameof(route)),
    };

    private static void Check(RecordedHttpRequest request, string route, string? start, string? end)
    {
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/api/v4/" + route, request.RequestUri.AbsolutePath);
        Assert.NotEmpty(Assert.Single(request.Headers["SIGN"]));
        var (first, last) = route switch
        {
            "stock_options/orders/history" => ("begin_time", "end_time"),
            "earn/dual/orders" or "earn/dual/stock/orders" => ("from", "to"),
            "earn/fixed-term/user/history" => ("start_at", "end_at"),
            "launch/hodler-airdrop/user-order-records" or "launch/hodler-airdrop/user-airdrop-records" => ("start_timest", "end_timest"),
            _ => ("start_time", "end_time"),
        };
        var query = request.RequestUri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('=', 2)).ToDictionary(x => x[0], x => x[1]);
        Assert.Equal(start, query.GetValueOrDefault(first));
        Assert.Equal(end, query.GetValueOrDefault(last));
    }

    [Theory]
    [MemberData(nameof(TimeCases))]
    public async Task Filters_preserve_the_instant_and_existing_second_rounding(string route, DateTimeKind kind)
    {
        using var client = Client(out var handler);
        await Call(client, route, InKind(Utc.AddMilliseconds(499), kind), InKind(Utc.AddMilliseconds(501), kind));
        Check(Assert.Single(handler.Requests), route, "1775289600", "1775289601");
    }

    [Theory]
    [MemberData(nameof(HistoryRoutes))]
    public async Task Validation_compares_only_the_seconds_on_the_wire(string route)
    {
        using var client = Client(out var handler);
        var unspecified = DateTime.SpecifyKind(Utc, DateTimeKind.Unspecified);
        await Call(client, route, Utc.ToLocalTime(), unspecified);
        await Call(client, route, unspecified, Utc.ToLocalTime());
        await Call(client, route, Utc.AddMilliseconds(400), Utc);
        Assert.Equal(3, handler.Requests.Count);
        Assert.All(handler.Requests, request => Check(request, route, "1775289600", "1775289600"));
    }

    [Theory]
    [MemberData(nameof(HistoryRoutes))]
    public async Task Reversed_range_never_reaches_http(string route)
    {
        using var client = Client(out var handler);
        var later = DateTime.SpecifyKind(Utc.AddSeconds(1), DateTimeKind.Unspecified);
        await Assert.ThrowsAsync<ArgumentException>(() => Call(client, route, later, Utc.ToLocalTime()));
        await Assert.ThrowsAsync<ArgumentException>(() => Call(client, route, Utc.AddSeconds(1), Utc));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [MemberData(nameof(HistoryRoutes))]
    public async Task Missing_bounds_are_omitted_and_epoch_zero_is_preserved(string route)
    {
        using var client = Client(out var handler);
        await Call(client, route, null, null);
        await Call(client, route, DateTime.UnixEpoch.ToLocalTime(), null);
        await Call(client, route, null, DateTime.UnixEpoch.ToLocalTime());
        Assert.Collection(handler.Requests,
            request => Check(request, route, null, null),
            request => Check(request, route, "0", null),
            request => Check(request, route, null, "0"));
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Unix_response_writers_keep_the_utc_instant_and_drop_subseconds(DateTimeKind kind)
    {
        var time = InKind(Utc.AddMilliseconds(999), kind);
        var stock = new GateStockOptionOrderDetail { OrderId = 1, CreateTime = time };
        var earn = new GateEarnStockDualOrder { DeliveryTime = time };
        var launch = new GateLaunchPoolProject { ProjectId = 1, Name = "test", StartTime = time, EndTime = time, RewardPools = [] };
        Assert.Equal(1775289600L, (long)JObject.FromObject(stock)["time_setup"]!);
        Assert.Equal(1775289600L, (long)JObject.FromObject(earn)["delivery_time"]!);
        Assert.Equal(1775289600L, (long)JObject.FromObject(launch)["start_timest"]!);
        var restored = JsonConvert.DeserializeObject<GateEarnStockDualOrder>(JsonConvert.SerializeObject(earn))!;
        Assert.Equal(Utc, restored.DeliveryTime);
        Assert.Equal(DateTimeKind.Utc, restored.DeliveryTime!.Value.Kind);
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Launch_utc_text_uses_the_same_instant_for_both_writers(DateTimeKind kind)
    {
        var time = InKind(Utc, kind);
        var candy = new GateCandyDropParticipationRecord { RegisterTime = time };
        var hodler = new GateHodlerAirdropRecord { HodlerId = 1, Asset = "ABC", DeliveryTime = time };
        Assert.Equal("2026-04-04 08:00:00", (string?)JObject.FromObject(candy)["register_time"]);
        Assert.Equal("2026-04-04 08:00:00", (string?)JObject.FromObject(hodler)["delivery_timest"]);
        var restored = JsonConvert.DeserializeObject<GateHodlerAirdropRecord>(JsonConvert.SerializeObject(hodler))!;
        Assert.Equal(Utc, restored.DeliveryTime);
        Assert.Equal(DateTimeKind.Utc, restored.DeliveryTime!.Value.Kind);
    }
}

namespace Gate.IO.Api.Launch;

/// <summary>LaunchPool, HODLer Airdrop and CandyDrop REST endpoints.</summary>
public class GateLaunchRestApiClient
{
    private readonly GateRestApiClient _client;

    internal GateLaunchRestApiClient(GateRestApiClient client) => _client = client;

    /// <summary>Public LaunchPool projects. limitRule: 0 regular, 1 beginner; Gate permits 2 without defining it.</summary>
    public Task<RestCallResult<List<GateLaunchPoolProject>>> GetLaunchPoolProjectsAsync(
        GateLaunchPoolStatus? status = null, string mortgageCoin = null, string searchCoin = null, int? limitRule = null,
        GateLaunchPoolSort? sortType = null, int? page = null, int? pageSize = null, CancellationToken ct = default)
    {
        if (limitRule is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(limitRule));
        var query = PoolPage(page, pageSize);
        query.AddOptional("status", (int?)Defined(status, nameof(status)));
        query.AddOptional("mortgageCoin", Filter(mortgageCoin, nameof(mortgageCoin)));
        query.AddOptional("searchCoin", Filter(searchCoin, nameof(searchCoin)));
        query.AddOptional("limitRule", limitRule);
        query.AddOptional("sortType", (int?)Defined(sortType, nameof(sortType)));
        return GetListAsync<GateLaunchPoolProject>("project-list", query, false, ct);
    }

    /// <summary>Stake a specific amount. Verify current project, pool, limits and eligibility before calling.</summary>
    public Task<RestCallResult<GateLaunchPoolOrderResult>> CreateLaunchPoolOrderAsync(
        long projectId, long rewardPoolId, decimal amount, CancellationToken ct = default)
        => CreateLaunchPoolOrderAsync(new GateLaunchPoolOrderRequest { ProjectId = projectId, RewardPoolId = rewardPoolId, Amount = amount }, ct);

    /// <summary>Create a signed staking order. Does not redeem, reinvest or retry.</summary>
    public Task<RestCallResult<GateLaunchPoolOrderResult>> CreateLaunchPoolOrderAsync(GateLaunchPoolOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        ValidatePoolInstruction(request.ProjectId, request.RewardPoolId, request.Amount);
        return PostAsync<GateLaunchPoolOrderResult>("create-order", request, ct);
    }

    /// <summary>Redeem an explicit amount. No implicit full-balance redemption.</summary>
    public Task<RestCallResult<GateLaunchActionResult>> RedeemLaunchPoolAsync(
        long projectId, long rewardPoolId, decimal amount, CancellationToken ct = default)
        => RedeemLaunchPoolAsync(new GateLaunchPoolRedeemRequest { ProjectId = projectId, RewardPoolId = rewardPoolId, Amount = amount }, ct);

    /// <summary>Redeem staked assets. Requires an explicit successful acknowledgement.</summary>
    public Task<RestCallResult<GateLaunchActionResult>> RedeemLaunchPoolAsync(GateLaunchPoolRedeemRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        ValidatePoolInstruction(request.ProjectId, request.RewardPoolId, request.Amount);
        return PostAsync<GateLaunchActionResult>("redeem", request, ct);
    }

    private static void ValidatePoolInstruction(long projectId, long rewardPoolId, decimal amount)
    {
        if (projectId <= 0) throw new ArgumentOutOfRangeException(nameof(projectId));
        if (rewardPoolId <= 0) throw new ArgumentOutOfRangeException(nameof(rewardPoolId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
    }

    /// <summary>Signed stake/redemption history. Use yyyy-MM-dd HH:mm:ss as supplied; Gate does not specify a zone.</summary>
    public Task<RestCallResult<List<GateLaunchPoolPledgeRecord>>> GetLaunchPoolPledgeRecordsAsync(
        long? page = null, long? pageSize = null, GateLaunchPoolPledgeType? type = null, string startTime = null,
        string endTime = null, string coin = null, CancellationToken ct = default)
    {
        var query = PoolPage(page, pageSize);
        if (PledgeTime(startTime, nameof(startTime)) > PledgeTime(endTime, nameof(endTime)))
            throw new ArgumentException("Start must not follow end", nameof(startTime));
        query.AddOptional("type", (int?)Defined(type, nameof(type)));
        query.AddOptional("coin", Filter(coin, nameof(coin)));
        query.AddOptional("startTime", startTime);
        query.AddOptional("endTime", endTime);
        return GetListAsync<GateLaunchPoolPledgeRecord>("user-pledge-records", query, true, ct);
    }

    private static DateTime? PledgeTime(string text, string name)
    {
        if (text == null) return null;
        if (!DateTime.TryParseExact(text, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ArgumentException("Expected yyyy-MM-dd HH:mm:ss", name);
        return time;
    }

    /// <summary>Signed reward history. The coin filter selects the reward currency.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateLaunchPoolRewardRecord>>> GetLaunchPoolRewardRecordsAsync(
        long? page = null, long? pageSize = null, DateTime? startTime = null, DateTime? endTime = null,
        string coin = null, CancellationToken ct = default)
    {
        var query = PoolPage(page, pageSize);
        GateHistoryTime.AddRange(query, startTime, endTime, "start_time", "end_time", nameof(startTime));
        query.AddOptional("coin", Filter(coin, nameof(coin)));
        return GetListAsync<GateLaunchPoolRewardRecord>("get-user-reward-records", query, true, ct);
    }

    private static ParameterCollection PoolPage(long? page, long? pageSize)
    {
        if (page <= 0) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize is <= 0 or > 30) throw new ArgumentOutOfRangeException(nameof(pageSize));
        var query = new ParameterCollection();
        query.AddOptional("page", page);
        query.AddOptional("pageSize", pageSize);
        return query;
    }

    /// <summary>Public by default. A join filter alone never authorizes sending API credentials.</summary>
    public Task<RestCallResult<List<GateHodlerAirdropProject>>> GetHodlerAirdropProjectsAsync(
        GateHodlerAirdropStatus? status = null, string keyword = null, bool? joinedOnly = null, int? page = null,
        int? size = null, bool signed = false, CancellationToken ct = default)
    {
        var query = HodlerFilters(keyword, page, size);
        query.AddOptionalEnum("status", Defined(status, nameof(status)));
        if (joinedOnly.HasValue) query.Add("join", joinedOnly.Value ? 1 : 0);
        return GetListAsync<GateHodlerAirdropProject>("hodler-airdrop/project-list", query, signed, ct);
    }

    /// <summary>Participate, not claim. Gate checks GT holdings, verification and account eligibility.</summary>
    public Task<RestCallResult<GateHodlerAirdropOrderResult>> JoinHodlerAirdropAsync(long hodlerId, CancellationToken ct = default)
        => JoinHodlerAirdropAsync(new GateHodlerAirdropOrderRequest { HodlerId = hodlerId }, ct);

    /// <summary>Join an event. Subaccounts and corporate/institutional accounts are not eligible.</summary>
    public Task<RestCallResult<GateHodlerAirdropOrderResult>> JoinHodlerAirdropAsync(
        GateHodlerAirdropOrderRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.HodlerId <= 0) throw new ArgumentOutOfRangeException(nameof(request.HodlerId));
        return PostAsync<GateHodlerAirdropOrderResult>("hodler-airdrop/order", request, ct);
    }

    /// <summary>Signed participation history. Undetermined rewards are not zero.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateHodlerAirdropOrderRecord>>> GetHodlerAirdropOrderRecordsAsync(
        string keyword = null, DateTime? startTime = null, DateTime? endTime = null, int? page = null,
        int? size = null, CancellationToken ct = default)
    {
        var query = HodlerFilters(keyword, page, size);
        GateHistoryTime.AddRange(query, startTime, endTime, "start_timest", "end_timest", nameof(startTime));
        return GetListAsync<GateHodlerAirdropOrderRecord>("hodler-airdrop/user-order-records", query, true, ct);
    }

    /// <summary>Signed distribution and exchange history.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateHodlerAirdropRecord>>> GetHodlerAirdropRecordsAsync(
        string keyword = null, DateTime? startTime = null, DateTime? endTime = null, int? page = null,
        int? size = null, CancellationToken ct = default)
    {
        var query = HodlerFilters(keyword, page, size);
        GateHistoryTime.AddRange(query, startTime, endTime, "start_timest", "end_timest", nameof(startTime));
        return GetListAsync<GateHodlerAirdropRecord>("hodler-airdrop/user-airdrop-records", query, true, ct);
    }

    private static ParameterCollection HodlerFilters(string keyword, int? page, int? size)
    {
        if (page <= 0) throw new ArgumentOutOfRangeException(nameof(page));
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        var query = new ParameterCollection();
        query.AddOptional("keyword", Filter(keyword, nameof(keyword)));
        query.AddOptional("page", page);
        query.AddOptional("size", size);
        return query;
    }

    /// <summary>Public by default. Registration filters alone never enable signing.</summary>
    public Task<RestCallResult<List<GateCandyDropActivity>>> GetCandyDropActivitiesAsync(
        GateCandyDropActivityStatus? status = null, GateCandyDropRule? ruleName = null,
        GateCandyDropRegistrationStatus? registerStatus = null, string currency = null,
        int? limit = null, int? offset = null, bool signed = false, CancellationToken ct = default)
    {
        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
        var query = CandyFilters(currency, limit);
        query.AddOptionalEnum("status", Defined(status, nameof(status)));
        query.AddOptionalEnum("rule_name", Defined(ruleName, nameof(ruleName)));
        query.AddOptionalEnum("register_status", Defined(registerStatus, nameof(registerStatus)));
        query.AddOptional("offset", offset);
        return GetListAsync<GateCandyDropActivity>("candydrop/activity-list", query, signed, ct);
    }

    /// <summary>Public prize pools and task rules. Identify the activity by ID or currency.</summary>
    public Task<RestCallResult<GateCandyDropActivityRules>> GetCandyDropActivityRulesAsync(
        long? activityId = null, string currency = null, CancellationToken ct = default)
        => SendAsync<GateCandyDropActivityRules>("candydrop/activity-rules", false, ct, Activity(activityId, currency));

    /// <summary>Signed task progress for an activity already joined.</summary>
    public Task<RestCallResult<GateCandyDropTaskProgress>> GetCandyDropTaskProgressAsync(
        long? activityId = null, string currency = null, CancellationToken ct = default)
        => SendAsync<GateCandyDropTaskProgress>("candydrop/task-progress", true, ct, Activity(activityId, currency));

    private static ParameterCollection Activity(long? activityId, string currency)
    {
        if (activityId <= 0) throw new ArgumentOutOfRangeException(nameof(activityId));
        if (activityId == null && currency == null)
            throw new ArgumentException("Provide an activity ID or currency", nameof(activityId));
        var query = new ParameterCollection();
        query.AddOptional("activity_id", activityId);
        query.AddOptional("currency", Filter(currency, nameof(currency)));
        return query;
    }

    /// <summary>Register for a CandyDrop activity. Currency is required even when supplying an ID.</summary>
    public Task<RestCallResult<GateLaunchActionResult>> RegisterCandyDropAsync(
        string currency, long? activityId = null, CancellationToken ct = default)
        => RegisterCandyDropAsync(new GateCandyDropRegisterRequest { Currency = currency, ActivityId = activityId }, ct);

    /// <summary>Register only. Acknowledgement does not indicate a win or distribution.</summary>
    public Task<RestCallResult<GateLaunchActionResult>> RegisterCandyDropAsync(
        GateCandyDropRegisterRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Currency)) throw new ArgumentException("Currency is required", nameof(request.Currency));
        if (request.ActivityId <= 0) throw new ArgumentOutOfRangeException(nameof(request.ActivityId));
        return PostAsync<GateLaunchActionResult>("candydrop/register", request, ct);
    }

    /// <summary>Signed CandyDrop participation and draw history.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateCandyDropParticipationRecord>>> GetCandyDropParticipationRecordsAsync(
        string currency = null, GateCandyDropParticipationStatus? status = null, DateTime? startTime = null,
        DateTime? endTime = null, int? page = null, int? limit = null, CancellationToken ct = default)
    {
        var query = CandyFilters(currency, limit, page);
        query.AddOptionalEnum("status", Defined(status, nameof(status)));
        GateHistoryTime.AddRange(query, startTime, endTime, "start_time", "end_time", nameof(startTime));
        return GetListAsync<GateCandyDropParticipationRecord>("candydrop/participation-records", query, true, ct);
    }

    /// <summary>Signed CandyDrop distribution records, not a claim request.</summary>
    /// <remarks>Prefer UTC. Local bounds are converted to UTC; Unspecified means UTC. Ranges compare the transmitted seconds.</remarks>
    public Task<RestCallResult<List<GateCandyDropAirdropRecord>>> GetCandyDropAirdropRecordsAsync(
        string currency = null, DateTime? startTime = null, DateTime? endTime = null,
        int? page = null, int? limit = null, CancellationToken ct = default)
    {
        var query = CandyFilters(currency, limit, page);
        GateHistoryTime.AddRange(query, startTime, endTime, "start_time", "end_time", nameof(startTime));
        return GetListAsync<GateCandyDropAirdropRecord>("candydrop/airdrop-records", query, true, ct);
    }

    private static ParameterCollection CandyFilters(string currency, int? limit, int? page = null)
    {
        if (limit is <= 0 or > 30) throw new ArgumentOutOfRangeException(nameof(limit));
        if (page <= 0) throw new ArgumentOutOfRangeException(nameof(page));
        var query = new ParameterCollection();
        query.AddOptional("currency", Filter(currency, nameof(currency)));
        query.AddOptional("page", page);
        query.AddOptional("limit", limit);
        return query;
    }

    private static string Filter(string value, string name)
    {
        if (value != null && string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Empty filter", name);
        return value;
    }

    private static T? Defined<T>(T? value, string name) where T : struct, Enum
    {
        if (value.HasValue && !Enum.IsDefined(typeof(T), value.Value)) throw new ArgumentOutOfRangeException(name);
        return value;
    }

    private Task<RestCallResult<T>> PostAsync<T>(string path, object request, CancellationToken ct) where T : class
    {
        var body = new ParameterCollection();
        body.SetBody(request);
        return SendAsync<T>(path, true, ct, body: body);
    }

    private Task<RestCallResult<List<T>>> GetListAsync<T>(string path, ParameterCollection query, bool signed, CancellationToken ct)
        => SendAsync<List<T>>(path, signed, ct, query);

    private async Task<RestCallResult<T>> SendAsync<T>(string path, bool signed, CancellationToken ct,
        ParameterCollection query = null, ParameterCollection body = null) where T : class
    {
        var serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Decimal,
            CheckAdditionalContent = true,
            Converters = { new GateSensitiveEnvelopeConverter() },
        });
        var result = await _client.SendRequestInternal<JToken>(_client.GetUrl("api", "4", "launch", path),
            body == null ? HttpMethod.Get : HttpMethod.Post, ct, signed, query, body, deserializer: serializer).ConfigureAwait(false);
        if (body != null && result.Request != null) result.Request.Body = "[launch instruction omitted]";
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid or incomplete launch response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        try
        {
            var token = result.Data;
            if (!string.IsNullOrEmpty(result.Raw))
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(result.Raw));
                token = serializer.Deserialize<JToken>(reader);
            }

            if (token is JObject error && error["label"]?.Type == JTokenType.String)
                return result.AsError<T>(new ServerError(0, error["message"]?.Type == JTokenType.String
                    ? (string)error["message"] : "Launch request rejected", (string)error["label"]));
            if (token is not (JObject or JArray) || token is JObject { HasValues: false }
                || token is JArray rows && rows.Any(x => x is not JObject { HasValues: true }))
                return Invalid();

            // Each write has one acknowledgement field. Reject competing IDs, aliases and failure flags.
            if (body != null)
            {
                var key = typeof(T) == typeof(GateLaunchActionResult) ? "success"
                    : typeof(T) == typeof(GateLaunchPoolOrderResult) ? "flow_id" : "interest_coin";
                if (token is not JObject { Count: 1 } ack || ack[key] == null) return Invalid();
            }
            var value = token.ToObject<T>(serializer);
            if (value is GateLaunchActionResult action)
            {
                if (action.Success == null) return Invalid();
                if (action.Success == false) return result.AsError<T>(new ServerError("Gate did not confirm the launch action"));
            }
            return Valid(value) ? result.As(value) : Invalid();
        }
        catch (JsonException) { return Invalid(); }
        catch (OverflowException) { return Invalid(); }
    }

    private static bool Valid(object data) => data switch
    {
        GateLaunchPoolOrderResult order => order.FlowId > 0,
        GateHodlerAirdropOrderResult joined => joined.InterestCoins.Count > 0 && joined.InterestCoins.All(x => !string.IsNullOrWhiteSpace(x)),
        List<GateLaunchPoolProject> projects => projects.All(x => x.ProjectId > 0 && x.RewardPools.All(p =>
            p != null && p.RewardPoolId > 0 && p.TransactionConfig?.Contains(null) != true)),
        List<GateLaunchPoolPledgeRecord> pledges => pledges.All(x => x.Id > 0),
        List<GateHodlerAirdropProject> projects => projects.All(x => x.HodlerId > 0),
        List<GateHodlerAirdropOrderRecord> orders => orders.All(x => x.HodlerId > 0),
        List<GateHodlerAirdropRecord> records => records.All(x => x.HodlerId > 0),
        List<GateCandyDropActivity> events => events.All(x => (x.Id > 0 || !string.IsNullOrWhiteSpace(x.Currency))
            && x.RuleNames?.Contains(null) != true),
        GateCandyDropActivityRules rules => (rules.Currency != null || rules.PrizePools != null)
            && rules.PrizePools?.All(p => p != null && p.Tasks?.Contains(null) != true) != false,
        GateCandyDropTaskProgress progress => (progress.Currency != null || progress.Tasks != null)
            && progress.Tasks?.Contains(null) != true,
        List<GateCandyDropParticipationRecord> records => records.All(x => x.Id > 0 || !string.IsNullOrWhiteSpace(x.Currency)),
        List<GateCandyDropAirdropRecord> records => records.All(x => x.Currency != null || x.Rewards != null || x.AirdropTime != null || x.ConvertAmount != null),
        _ => data != null,
    };
}

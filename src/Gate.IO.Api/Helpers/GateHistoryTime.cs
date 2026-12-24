namespace Gate.IO.Api.Helpers;

internal static class GateHistoryTime
{
    // These response fields represent UTC instants. Never infer the host zone for an untagged value.
    internal static DateTime WithUtcDefault(DateTime time)
        => time.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : time;

    // Use the same conversion and rounding as Futures, Spot and Options, then compare what is sent.
    internal static void AddRange(ParameterCollection query, DateTime? start, DateTime? end,
        string startKey, string endKey, string startParameter)
    {
        var from = GateFuturesRequestTime.Seconds(start);
        var to = GateFuturesRequestTime.Seconds(end);
        if (from > to) throw new ArgumentException("Start must not follow end.", startParameter);
        query.AddOptional(startKey, from);
        query.AddOptional(endKey, to);
    }
}

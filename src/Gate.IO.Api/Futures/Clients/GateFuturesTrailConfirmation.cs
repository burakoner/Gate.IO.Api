namespace Gate.IO.Api.Futures;

// Check the original JSON before binding. A malformed row invalidates the whole write response;
// a well-formed contradiction still provides order IDs for reconciliation.
internal static class GateFuturesTrailConfirmation
{
    internal static bool Matches(JToken token, GateFuturesSettlement settle, ParameterCollection sent)
    {
        var currency = MapConverter.GetString(settle);
        if (token is JObject single) return MatchesRow(single, currency, sent, out _);
        if (token is not JArray rows) throw new JsonSerializationException();

        var seen = new HashSet<long>();
        var matches = true;
        foreach (var item in rows)
        {
            if (item is not JObject row) throw new JsonSerializationException();
            matches &= MatchesRow(row, currency, sent, out var id) && seen.Add(id);
        }
        return matches;
    }

    private static bool MatchesRow(JObject row, string currency, ParameterCollection sent, out long id)
    {
        if (GateSensitiveEnvelopeConverter.HasUnexpectedNames(row) || !GateOrderIdentity.TryRead(row["id"], out id)
            || row["text"]?.Type is not (null or JTokenType.Null or JTokenType.String)
            || row["contract"]?.Type is not (null or JTokenType.String)
            || row["settle"]?.Type is not (null or JTokenType.String)
            || row["price_offset"]?.Type is not (null or JTokenType.String)
            || row["is_gte"]?.Type is not (null or JTokenType.Boolean)
            || row["is_dual_mode"]?.Type is not (null or JTokenType.Boolean)
            || row["reduce_only"]?.Type is not (null or JTokenType.Boolean)
            || row["position_related"]?.Type is not (null or JTokenType.Boolean)
            || row["price_type"] != null && (row["price_type"].Type != JTokenType.Integer
                || row["price_type"].ToString() is not ("0" or "1" or "2" or "3")))
            throw new JsonSerializationException();

        if (row["settle"] != null && (string)row["settle"] != currency) return false;
        if (sent.TryGetValue("contract", out var contract) && row["contract"] != null && (string)row["contract"] != (string)contract)
            return false;
        if (sent.ContainsKey("related_position") && row["position_related"] is JValue { Value: false }) return false;

        // Only compare supplied changes that Gate actually echoed. Zero amount/source and empty offset mean no change.
        if (sent.TryGetValue("amount", out var amount) && !SamePrice((string)amount, "0")
            && row["amount"] != null && !SamePrice((string)amount, (string)row["amount"])) return false;
        if (sent.TryGetValue("activation_price", out var activation) && row["activation_price"] != null
            && !SamePrice((string)activation, (string)row["activation_price"])) return false;
        if (sent.TryGetValue("is_gte_str", out var direction) && row["is_gte"] != null
            && (bool)row["is_gte"] != ((string)direction == "true")) return false;
        if (sent.TryGetValue("price_type", out var type) && (int)type != 0 && row["price_type"] != null
            && (int)type != (int)row["price_type"]) return false;
        return !sent.TryGetValue("price_offset", out var offset) || (string)offset == "" || row["price_offset"] == null
            || SamePrice((string)offset, (string)row["price_offset"]);
    }

    private static bool SamePrice(string expected, string actual)
    {
        if (expected == actual) return true;
        if (actual == null) return false;
        // A percentage is not an absolute price distance, even with the same number.
        if (expected.EndsWith("%", StringComparison.Ordinal) && actual.EndsWith("%", StringComparison.Ordinal))
        {
            expected = expected.Substring(0, expected.Length - 1);
            actual = actual.Substring(0, actual.Length - 1);
        }
        return GateFuturesOrderDecimalStringConverter.TryParseExact(expected, out var left)
            && GateFuturesOrderDecimalStringConverter.TryParseExact(actual, out var right) && left == right;
    }
}

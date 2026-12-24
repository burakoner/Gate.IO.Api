using Newtonsoft.Json.Serialization;

namespace Gate.IO.Api.Earn;

// HTTP 200 is not a Fixed Term acknowledgement. Validate the original tokens before DTO defaults can hide omissions.
internal static class GateEarnFixedTermResponse
{
    // Override ApiSharp's unit guessing only for these REST responses, not for saved DTOs.
    private sealed class FixedTermResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member, MemberSerialization serialization)
        {
            var property = base.CreateProperty(member, serialization);
            if (property.Converter is DateTimeConverter)
                property.Converter = new GateUnixSecondsConverter();
            return property;
        }
    }

    private static readonly FixedTermResolver Resolver = new();

    internal static RestCallResult<T> Read<T>(RestCallResult<JToken> result, JsonSerializer serializer,
        ParameterCollection query) where T : class
    {
        RestCallResult<T> Invalid(T identity = null) => new(result.Request, result.Response, identity, result.Raw,
            new DeserializeError("Unconfirmed Fixed Term response; reconcile writes before retrying", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        try
        {
            var root = GateSensitiveEnvelopeConverter.ReadObject(result, serializer);
            if (root == null || root.Properties().Any(p => p.Name is not ("code" or "message" or "timestamp" or "data")))
                return Invalid();

            var data = root["data"] as JObject;
            var subscribe = typeof(T) == typeof(GateEarnFixedTermLendResult);
            var redeem = typeof(T) == typeof(object);
            T identity = null;
            if (subscribe && data?.Count == 1 && GateOrderIdentity.TryRead(data["order_id"], out var id))
                identity = new GateEarnFixedTermLendResult { OrderId = id } as T;

            if (root["code"] is not JValue { Value: long code } || code < int.MinValue || code > int.MaxValue)
                return Invalid(identity);
            if (code != 0)
                return new RestCallResult<T>(result.Request, result.Response, identity, result.Raw,
                    new ServerError((int)code, root["message"]?.Type == JTokenType.String
                        ? (string)root["message"] : "Gate rejected the Fixed Term request"));

            var metadataRequired = !subscribe && !redeem && typeof(T) != typeof(GateEarnFixedTermHistoryPage);
            if (root["message"]?.Type != JTokenType.String && (metadataRequired || root["message"] != null)
                || root["timestamp"] is not JValue { Value: long } && (metadataRequired || root["timestamp"] != null))
                return Invalid(identity);

            if (root["timestamp"] is JValue { Value: long seconds }
                && (seconds < DateTimeOffset.MinValue.ToUnixTimeSeconds() || seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds()))
                return Invalid(identity);

            if (subscribe) return identity == null ? Invalid() : result.As(identity);
            if (data == null) return Invalid();
            if (redeem) return data.Count == 0 ? result.As(data as T) : Invalid();

            if (!ValidList(data, typeof(T), query)) return Invalid();
            serializer.ContractResolver = Resolver;
            serializer.Converters.Add(new GateStrictValueConverter());
            serializer.Converters.Add(new GateInstructionAmountConverter());
            serializer.DateTimeZoneHandling = DateTimeZoneHandling.Utc;
            return result.As(data.ToObject<T>(serializer));
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException or InvalidCastException)
        {
            return Invalid();
        }
    }

    private static bool ValidList(JObject data, Type type, ParameterCollection query)
    {
        if (data["list"] is not JArray rows || GateSensitiveEnvelopeConverter.HasUnexpectedNestedNames(data)
            || data.Properties().Any(p => p.Name is not ("list" or "total")))
            return false;
        var history = type == typeof(GateEarnFixedTermHistoryPage);
        var lends = type == typeof(GateEarnFixedTermLendPage);
        if ((lends || type == typeof(GateEarnFixedTermProductPage) || data["total"] != null)
            && (data["total"] is not JValue { Value: long total } || total < rows.Count)) return false;

        foreach (var item in rows)
        {
            if (item is not JObject { HasValues: true } row
                || row.Properties().Any(p => p.Name is "code" or "error" or "label" or "message" or "success"))
                return false;
            if ((history || lends) && (!MatchesFilter(row, query, "order_id") || !MatchesFilter(row, query, "product_id")))
                return false;
            if (history && (!HasIntegers(row, "id", "user_id", "product_id", "status", "create_at")
                || !HasStrings(row, "asset", "create_time"))) return false;
            if (lends && !ValidLend(row)) return false;
        }
        return true;
    }

    private static bool MatchesFilter(JObject row, ParameterCollection query, string name)
        => !query.TryGetValue(name, out var expected) || row[name] is JValue { Value: long id } && id.Equals(expected);

    private static bool ValidLend(JObject row)
    {
        if (row["product_info"]?.Type is not (null or JTokenType.Null or JTokenType.Object)
            || row["coupon_info"]?.Type is not (null or JTokenType.Null or JTokenType.Object)
            || row["bonus_info"]?.Type is not (null or JTokenType.Null or JTokenType.Object)) return false;
        if (row["product_info"] is JObject product
            && !HasIntegers(product, "pre_redeem", "reinvest", "redeem_account", "min_vip", "max_vip"))
            return false;
        if (row["coupon_info"] is JObject coupon
            && (!HasIntegers(coupon, "id", "business", "user_id", "order_id", "financial_rate_id", "rate_day", "coupon_days", "status")
                || !HasStrings(coupon, "asset", "buy_limit_low", "buy_limit_high", "rate_ratio", "coupon_principal",
                    "coupon_year_rate", "coupon_interest", "finish_time", "create_time")))
            return false;
        var ladder = (row["bonus_info"] as JObject)?["ladder_apr"];
        if (ladder?.Type is not (null or JTokenType.Null or JTokenType.Array)) return false;
        if (ladder is JArray tiers)
            foreach (var item in tiers)
                if (item is not JObject tier || !HasStrings(tier, "apr", "left", "right")) return false;
        return true;
    }

    private static bool HasIntegers(JObject row, params string[] fields)
        => fields.All(key => row[key] is JValue { Value: long });

    private static bool HasStrings(JObject row, params string[] fields)
        => fields.All(key => row[key]?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)row[key]));
}

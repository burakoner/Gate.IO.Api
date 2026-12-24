namespace Gate.IO.Api.Helpers;

// A mismatch on a write is not proof that the exchange rejected it. Never retry here.
internal static class GateOrderIdentity
{
    internal static JsonSerializer CreateSerializer()
    {
        // Reading decimal order fields via a JToken must not insert a Double conversion.
        var serializer = GateSensitiveEnvelopeConverter.CreateSerializer();
        serializer.FloatParseHandling = FloatParseHandling.Decimal;
        return serializer;
    }

    internal static void PrepareTimestamps(JObject row)
    {
        // ApiSharp's DateTimeConverter casts fractional timestamps directly to Double.
        // Keep that behavior only for its timestamp fields, never for prices or quantities.
        foreach (var field in row.Properties())
            if ((field.Name is "create_time" or "update_time" or "finish_time")
                && field.Value is JValue { Value: decimal seconds } value)
                value.Value = (double)seconds;
    }

    internal static bool TryRead(JToken token, out long id)
    {
        id = 0;
        if (token?.Type is not (JTokenType.Integer or JTokenType.String)) return false;
        var value = token.ToString();
        return value.All(c => c >= '0' && c <= '9')
            && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
    }

    internal static RestCallResult<T> Mismatch<T>(RestCallResult<T> result, HttpMethod method)
    {
        var error = new DeserializeError("Order identity not confirmed; reconcile the original request before retrying", null);
        return new RestCallResult<T>(result.Request, result.Response, method == HttpMethod.Get ? default : result.Data, result.Raw, error);
    }

    // Spot and standard Futures share the flat id/text response. Keep shared WebSocket models unchanged.
    internal static async Task<RestCallResult<T>> SendSingleOrderAsync<T>(this GateRestApiClient client,
        Uri uri, HttpMethod method, CancellationToken ct, long? orderId, string clientOrderId,
        ParameterCollection queryParameters = null, ParameterCollection bodyParameters = null) where T : class
    {
        var serializer = CreateSerializer();
        var result = await client.SendRequestInternal<JToken>(uri, method, ct, true, queryParameters, bodyParameters,
            deserializer: serializer).ConfigureAwait(false);
        RestCallResult<T> Invalid() => result.AsError<T>(new DeserializeError("Invalid single order response", null));
        if (!result.Success) return result.Error is DeserializeError ? Invalid() : result.As<T>(null);

        var data = GateSensitiveEnvelopeConverter.ReadObject(result, serializer);
        if (data == null || GateSensitiveEnvelopeConverter.HasUnexpectedNames(data)
            || !TryRead(data["id"], out var id) || data["text"]?.Type is not (null or JTokenType.String or JTokenType.Null))
            return Invalid();
        try
        {
            if (typeof(T) == typeof(GateSpotOrder) && !GateSpotOrderNumbers.Prepare(data)) return Invalid();
            PrepareTimestamps(data);
            var order = result.As(data.ToObject<T>(serializer));
            var matches = orderId.HasValue ? orderId.Value == id : clientOrderId == (string)data["text"];
            return matches ? order : Mismatch(order, method);
        }
        catch (Exception ex) when (ex is JsonException or OverflowException or FormatException or ArgumentException or InvalidCastException)
        {
            return Invalid();
        }
    }
}

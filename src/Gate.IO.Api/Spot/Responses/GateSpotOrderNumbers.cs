namespace Gate.IO.Api.Spot;

// Scoped to the REST placement and reconciliation paths. Shared snapshots and WebSocket models are unchanged.
internal static class GateSpotOrderNumbers
{
    // Parse once from Gate's original text. Json.NET can round bare numbers before binding,
    // and its default decimal parser interprets "1,00" as 100.
    internal static bool Prepare(JObject row)
    {
        foreach (var field in row.Properties())
        {
            switch (field.Name)
            {
                case "stop_profit" or "stop_loss":
                    if (!ValidProtectionPrices(field.Value)) return false;
                    continue;
                case "price" when field.Value is JValue { Value: "" }:
                    field.Value = JValue.CreateNull();
                    continue;
                case "price" or "iceberg" or "slippage" or "fill_price" or "avg_deal_price"
                    or "point_fee" or "gt_fee" or "gt_maker_fee" or "gt_taker_fee":
                    if (field.Value.Type == JTokenType.Null) continue;
                    break;
                case "amount" or "left" or "filled_amount" or "filled_total" or "fee" or "rebated_fee":
                    break;
                default:
                    continue;
            }
            if (field.Value is not JValue { Value: string text }
                || !GateFuturesOrderDecimalStringConverter.TryParseExact(text, out var value)) return false;
            field.Value = value;
        }
        return true;
    }

    // Preserve the original TP/SL text and allow unrelated response extensions.
    private static bool ValidProtectionPrices(JToken token)
    {
        if (token.Type == JTokenType.Null) return true;
        if (token is not JObject protection) return false;
        foreach (var field in protection.Properties())
        {
            if (!field.Name.Equals("trigger_price", StringComparison.OrdinalIgnoreCase)
                && !field.Name.Equals("order_price", StringComparison.OrdinalIgnoreCase)) continue;
            if (field.Name is not ("trigger_price" or "order_price")
                || field.Value is not JValue { Value: string price }
                || !GateFuturesOrderDecimalStringConverter.TryParseExact(price, out decimal _)) return false;
        }
        return true;
    }
}

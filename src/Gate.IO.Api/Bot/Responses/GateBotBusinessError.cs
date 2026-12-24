namespace Gate.IO.Api.Bot;

/// <summary>Bot business failure. Data holds the Gate label, not the response body.</summary>
public sealed class GateBotBusinessError : ServerError
{
    /// <summary>Trace ID supplied by Gate, when available.</summary>
    public string TraceId { get; }

    internal GateBotBusinessError(int code, string message, string label, string traceId)
        : base(code, message, label) => TraceId = traceId;
}

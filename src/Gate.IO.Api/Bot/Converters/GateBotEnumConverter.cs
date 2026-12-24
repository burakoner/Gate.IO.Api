namespace Gate.IO.Api.Bot;

internal sealed class GateBotEnumConverter<T> : GateExactEnumConverter<T> where T : struct, Enum { }

namespace Gate.IO.Api.Otc;

/// <summary>Gate rejected a bank operation. Data retains the HTTP label, when supplied.</summary>
public sealed class GateOtcBankBusinessError : ServerError
{
    /// <summary>Optional field errors, quota, current bank and outstanding dependencies. May contain sensitive information.</summary>
    public GateOtcBankContext Context { get; }

    internal GateOtcBankBusinessError(int code, string message, object label, GateOtcBankContext context)
        : base(code, message, label) => Context = context;
}

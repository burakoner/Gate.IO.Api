namespace Gate.IO.Api.Otc;

/// <summary>Explicit bank supplement flow. Omission lets Gate select the applicable flow.</summary>
public enum GateOtcBankSupplementType
{
    /// <summary>Ordinary materials.</summary>
    [Map("material_supplement")]
    Material = 1,

    /// <summary>Compliance evidence.</summary>
    [Map("compliance_supplement")]
    Compliance = 2,
}

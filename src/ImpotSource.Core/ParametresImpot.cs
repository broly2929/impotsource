using System;

namespace ImpotSource.Core;

/// <summary>Paramètres de l'impôt sur le revenu avant réductions : barème et quotient familial, puis décote.</summary>
public sealed record ParametresImpot
{
    public ParametresImpot(ParametresQuotientFamilial quotientFamilial, ParametresDecote decote)
    {
        ArgumentNullException.ThrowIfNull(quotientFamilial);
        ArgumentNullException.ThrowIfNull(decote);
        QuotientFamilial = quotientFamilial;
        Decote = decote;
    }

    public ParametresQuotientFamilial QuotientFamilial { get; }

    public ParametresDecote Decote { get; }
}

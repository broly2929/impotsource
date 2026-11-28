using System;

namespace ImpotSource.Core;

/// <summary>Valeur numérique d'un paramètre fiscal (montant, nombre de parts, coefficient) et sa source.</summary>
public sealed record ParametreFiscal
{
    public ParametreFiscal(decimal valeur, SourceFiscale source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Valeur = valeur;
        Source = source;
    }

    public decimal Valeur { get; }

    public SourceFiscale Source { get; }
}

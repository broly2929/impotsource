using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>
/// Tranche du barème : fraction du revenu par part au-dessus de <see cref="SeuilBas"/>, taxée à <see cref="Taux"/>.
/// Le seuil est inclus dans la tranche inférieure.
/// </summary>
public sealed record TrancheBareme
{
    public TrancheBareme(decimal seuilBas, decimal taux, SourceFiscale source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (taux < 0m || taux > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(taux), taux, "Le taux doit être compris entre 0 et 1.");
        }

        SeuilBas = seuilBas;
        Taux = taux;
        Source = source;
    }

    public decimal SeuilBas { get; }

    public decimal Taux { get; }

    public SourceFiscale Source { get; }
}

/// <summary>Règle d'arrondi de l'impôt : euro le plus proche, 0,50 compté pour 1 (CGI art. 1657, 1).</summary>
public sealed record ParametreArrondi
{
    public ParametreArrondi(SourceFiscale source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Source = source;
    }

    public SourceFiscale Source { get; }
}

/// <summary>Barème progressif (CGI art. 197 I-1) : tranches non vides, première à seuil 0, seuils strictement croissants.</summary>
public sealed record ParametresBareme
{
    public ParametresBareme(IReadOnlyList<TrancheBareme> tranches, ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(tranches);
        ArgumentNullException.ThrowIfNull(arrondi);
        if (tranches.Count == 0)
        {
            throw new ArgumentException("Le barème doit contenir au moins une tranche.", nameof(tranches));
        }

        for (var i = 0; i < tranches.Count; i++)
        {
            if (tranches[i] is null)
            {
                throw new ArgumentException($"Tranche {i} nulle.", nameof(tranches));
            }
        }

        if (tranches[0].SeuilBas != 0m)
        {
            throw new ArgumentException("La première tranche doit avoir un seuil de 0.", nameof(tranches));
        }

        for (var i = 1; i < tranches.Count; i++)
        {
            if (tranches[i].SeuilBas <= tranches[i - 1].SeuilBas)
            {
                throw new ArgumentException($"Les seuils doivent être strictement croissants (tranche {i}).", nameof(tranches));
            }
        }

        Tranches = tranches;
        Arrondi = arrondi;
    }

    public IReadOnlyList<TrancheBareme> Tranches { get; }

    public ParametreArrondi Arrondi { get; }
}

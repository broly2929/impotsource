using System.Collections.Generic;
using System.Linq;
using ImpotSource.Optimiseur;

namespace ImpotSource.Presentation;

/// <summary>Ligne de la liste classée des variantes (ordre de l'optimiseur : total payé croissant, non calculables en dernier).</summary>
public sealed record LigneVariante(
    int Rang, string Identifiant, string Description, bool Calculable, string? MessageRefus, bool EstSituationSaisie, string Marque, string Statut,
    decimal ImpotNet, decimal PrelevementsSociauxDus, decimal TotalPaye, decimal Ecart, decimal Rfr, decimal TauxPas,
    string ImpotNetAffiche, string PrelevementsSociauxAffiches, string TotalPayeAffiche, string EcartAffiche, string RfrAffiche, string TauxPasAffiche)
{
    internal static LigneVariante De(int rang, Variante v)
    {
        var c = v.Calculable;
        return new LigneVariante(
            rang, v.Identifiant, v.Description, c, v.MessageRefus, v.EstSituationSaisie, v.EstSituationSaisie ? Libelles.SituationSaisie : string.Empty,
            c ? string.Empty : Libelles.NonCalculable + v.MessageRefus, v.ImpotNet, v.PrelevementsSociauxDus, v.TotalPaye, v.Ecart, v.Rfr, v.TauxPasFoyer,
            c ? Formats.Euros(v.ImpotNet) : Libelles.Indisponible, c ? Formats.Euros(v.PrelevementsSociauxDus) : Libelles.Indisponible,
            c ? Formats.Euros(v.TotalPaye) : Libelles.Indisponible, c ? Formats.EcartEuros(v.Ecart) : Libelles.Indisponible,
            c ? Formats.Euros(v.Rfr) : Libelles.Indisponible, c ? Formats.Pourcentage(v.TauxPasFoyer) : Libelles.Indisponible);
    }
}

/// <summary>Point d'un effet marginal : montant supplémentaire, écart avec la situation saisie, écart par euro.</summary>
public sealed record PointMarginalAffiche(
    decimal MontantSupplementaire, string MontantAffiche, bool Calculable, string Statut, decimal Ecart, string EcartAffiche, decimal EcartParEuro, string EcartParEuroAffiche);

/// <summary>Effet marginal d'un levier (dons, versements PER), présenté à part du classement.</summary>
public sealed record EffetMarginalAffiche(
    string Levier, string Description, decimal PlafondDisponible, string PlafondAffiche, decimal PasEffectif, IReadOnlyList<PointMarginalAffiche> Points)
{
    internal static EffetMarginalAffiche De(EffetMarginal e) => new(
        e.Levier, e.Description, e.PlafondDisponible, Formats.Euros(e.PlafondDisponible), e.PasEffectif, e.Points.Select(Point).ToList());

    private static PointMarginalAffiche Point(PointMarginal p)
    {
        var c = p.Variante.Calculable;
        return new PointMarginalAffiche(
            p.MontantSupplementaire, Formats.Euros(p.MontantSupplementaire), c, c ? string.Empty : Libelles.NonCalculable + p.Variante.MessageRefus, p.Variante.Ecart,
            c ? Formats.EcartEuros(p.Variante.Ecart) : Libelles.Indisponible, p.EcartParEuro, c ? Formats.EcartParEuro(p.EcartParEuro) : Libelles.Indisponible);
    }
}

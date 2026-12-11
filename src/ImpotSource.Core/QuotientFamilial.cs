using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Résultat du quotient familial et de son plafonnement.</summary>
/// <param name="NombreParts">Nombre de parts N du foyer.</param>
/// <param name="PartsBase">Parts de base (1 ou 2) servant au calcul de l'impôt de référence.</param>
/// <param name="ImpotAvecParts">I = N × barème(R / N), non arrondi.</param>
/// <param name="ImpotReference">A = parts de base × barème(R / parts de base), non arrondi.</param>
/// <param name="Avantage">A − I : avantage procuré par les parts supplémentaires.</param>
/// <param name="Plafond">B : somme des plafonds des parts supplémentaires.</param>
/// <param name="Plafonne">Vrai si l'avantage dépasse le plafond (A − B &gt; I).</param>
/// <param name="ReductionComplementaire">H : réduction complémentaire (veuf, invalidité, ancien combattant), nulle si non plafonné.</param>
/// <param name="ImpotAvantArrondi">Impôt retenu I2 = max(I, A − B) − H, non arrondi.</param>
/// <param name="ImpotBrut">I2 arrondi à l'euro (CGI art. 1657, 1), avant décote.</param>
public sealed record ResultatQuotientFamilial(
    decimal NombreParts,
    decimal PartsBase,
    decimal ImpotAvecParts,
    decimal ImpotReference,
    decimal Avantage,
    decimal Plafond,
    bool Plafonne,
    decimal ReductionComplementaire,
    decimal ImpotAvantArrondi,
    decimal ImpotBrut,
    ResultatParts Parts,
    IReadOnlyList<LigneTrace> Trace);

/// <summary>Quotient familial et plafonnement de ses effets (CGI art. 197 I-2). Fonction pure.</summary>
public static class QuotientFamilial
{
    /// <summary>
    /// Calcule l'impôt brut (avant décote) d'un revenu imposable. Un seul arrondi, en fin de calcul.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif.</exception>
    public static ResultatQuotientFamilial Calculer(decimal revenuImposable, SituationFoyer situation, ParametresQuotientFamilial parametres)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(parametres);
        return CalculerPourParts(revenuImposable, Parts.Calculer(situation, parametres), parametres);
    }

    /// <summary>
    /// Même calcul à partir de parts déjà déterminées (par exemple la moitié des parts du foyer pour le taux individualisé du PAS, CGI art. 204 M) :
    /// aucune règle dupliquée, seule la source des parts change.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif.</exception>
    public static ResultatQuotientFamilial CalculerPourParts(decimal revenuImposable, ResultatParts parts, ParametresQuotientFamilial parametres)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuImposable < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuImposable), "Le revenu imposable ne peut pas être négatif.");
        }

        var n = parts.NombreParts;
        var partsBase = parts.PartsBase;
        var refBareme = parametres.Bareme.Tranches[0].Source.Reference;
        var trace = new List<LigneTrace>(parts.Trace);

        // I = N × barème(R / N)
        // Calcul exact sans division (seuils × nombre de parts) : aucune erreur de représentation avant l'arrondi final.
        var foyer = Bareme.CalculerPourParts(revenuImposable, n, parametres.Bareme);
        var impotAvecParts = foyer.ImpotFoyer;
        AjouterBareme(trace, "Impôt avec parts", foyer, n, refBareme);

        // A = parts de base × barème(R / parts de base)
        decimal impotReference;
        if (n == partsBase)
        {
            impotReference = impotAvecParts;
            trace.Add(new LigneTrace("Impôt de référence (parts de base) : identique à l'impôt avec parts", revenuImposable, partsBase, impotReference, refBareme));
        }
        else
        {
            var foyerBase = Bareme.CalculerPourParts(revenuImposable, partsBase, parametres.Bareme);
            impotReference = foyerBase.ImpotFoyer;
            AjouterBareme(trace, "Impôt de référence", foyerBase, partsBase, refBareme);
        }

        var avantage = impotReference - impotAvecParts;
        trace.Add(new LigneTrace("Avantage procuré par les parts supplémentaires (A − I)", impotReference, 0m, avantage, refBareme));

        var plafond = CalculerPlafond(parts, parametres, trace);
        // J52 (BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; simulateur officiel revenus 2024 et 2025, cas AQ0, BQ0) : second terme = arrondi(A) − arrondi(somme des plafonds), ni plafond par plafond,
        // ni troncature. La somme des plafonds est arrondie ici (0,50 compté pour 1) et A l'est avec l'impôt final : A − arrondi(B) a le même arrondi que arrondi(A) − arrondi(B), la somme arrondie
        // étant entière ; aucun effet quand la somme des plafonds est entière.
        var secondTerme = impotReference - Arrondi(plafond);
        if (Arrondi(plafond) != plafond)
        {
            trace.Add(new LigneTrace(
                "Plafond de l'avantage : somme des plafonds arrondie à l'euro (0,50 compté pour 1) avant la soustraction", plafond, 0m, Arrondi(plafond),
                "BOFiP BOI-IR-LIQ-20-20-20 § 20 et exemple § 40 ; simulateur officiel, campagne J52, cas AQ0 (2024), BQ0 (2025)"));
        }

        var plafonne = impotReference - plafond > impotAvecParts;
        var impotPlafonne = plafonne ? Math.Max(impotAvecParts, secondTerme) : impotAvecParts;
        var augmentation = plafonne ? impotPlafonne - impotAvecParts : 0m;
        var reductionMax = ReductionMaximale(parts, parametres, trace);
        var reduction = plafonne ? Math.Min(reductionMax, augmentation) : 0m;
        var refPlafond = parametres.PlafondDemiPart.Source.Reference;
        trace.Add(new LigneTrace(
            plafonne
                ? "Réduction complémentaire (plafonnement : minimum entre la réduction maximale et l'augmentation due au plafonnement)"
                : "Réduction complémentaire (aucune : foyer non plafonné)",
            reductionMax, 0m, reduction, refPlafond));

        var impotRetenu = impotPlafonne - reduction;
        trace.Add(new LigneTrace(
            plafonne ? "Impôt retenu (impôt de référence − plafond − réduction complémentaire)" : "Impôt retenu (impôt avec parts, non plafonné)",
            impotPlafonne, 0m, impotRetenu, refPlafond));

        var arrondi = Bareme.ArrondirImpot(impotRetenu, parametres.Bareme.Arrondi);
        trace.Add(arrondi.Ligne);

        return new ResultatQuotientFamilial(
            n, partsBase, impotAvecParts, impotReference, avantage, plafond, plafonne, reduction, impotRetenu, arrondi.Montant, parts, trace);
    }

    private static decimal Arrondi(decimal x) => Math.Round(x, 0, MidpointRounding.AwayFromZero);

    private static void AjouterBareme(List<LigneTrace> trace, string titre, ResultatBaremeFoyer foyer, decimal parts, string reference)
    {
        foreach (var ligne in foyer.Trace)
        {
            trace.Add(ligne with { Libelle = $"{titre} : {ligne.Libelle}" });
        }

        trace.Add(new LigneTrace(
            string.Create(CultureInfo.InvariantCulture, $"{titre} pour {parts:0.##} parts (somme des tranches, sans arrondi)"),
            parts, 0m, foyer.ImpotFoyer, reference));
    }

    /// <summary>Plafond B : par demi-part supplémentaire, selon la nature (CGI art. 197 I-2) ; moitié par quart de part.</summary>
    private static decimal CalculerPlafond(ResultatParts parts, ParametresQuotientFamilial p, List<LigneTrace> trace)
    {
        var demiPart = p.PlafondDemiPart;
        var total = 0m;
        foreach (var nature in new[] { NaturePlafond.Generale, NaturePlafond.Veuf, NaturePlafond.InvaliditeAncienCombattant, NaturePlafond.CaseL, NaturePlafond.ParentIsole })
        {
            var partsNature = parts.Majorations.Where(m => m.Nature == nature).Sum(m => m.Parts);
            if (partsNature == 0m)
            {
                continue;
            }

            decimal montant;
            ParametreFiscal source;
            switch (nature)
            {
                case NaturePlafond.CaseL:
                    source = p.PlafondCaseL;
                    montant = partsNature * 2m * source.Valeur;
                    break;
                case NaturePlafond.ParentIsole:
                    // 4 262 € pour la première part supplémentaire, puis plafond par demi-part.
                    source = p.PlafondParentIsolePremierePart;
                    montant = Math.Min(partsNature, 1m) * source.Valeur + Math.Max(partsNature - 1m, 0m) * 2m * demiPart.Valeur;
                    break;
                default:
                    source = demiPart;
                    montant = partsNature * 2m * source.Valeur;
                    break;
            }

            total += montant;
            trace.Add(new LigneTrace($"Plafond de l'avantage : {Libelle(nature)}", partsNature, 0m, montant, source.Source.Reference));
        }

        trace.Add(new LigneTrace("Plafond de l'avantage (B), total", total, 0m, total, demiPart.Source.Reference));
        return total;
    }

    /// <summary>Réduction complémentaire maximale F : veuf avec enfants et demi-parts d'invalidité / ancien combattant.</summary>
    private static decimal ReductionMaximale(ResultatParts parts, ParametresQuotientFamilial p, List<LigneTrace> trace)
    {
        var f = 0m;
        if (parts.Majorations.Any(m => m.Nature == NaturePlafond.Veuf))
        {
            f += p.ReductionVeufAvecEnfants.Valeur;
            trace.Add(new LigneTrace("Réduction complémentaire maximale : part supplémentaire du veuf", 1m, 0m, p.ReductionVeufAvecEnfants.Valeur, p.ReductionVeufAvecEnfants.Source.Reference));
        }

        var partsInvalidite = parts.Majorations.Where(m => m.Nature == NaturePlafond.InvaliditeAncienCombattant).Sum(m => m.Parts);
        if (partsInvalidite > 0m)
        {
            var montant = partsInvalidite * 2m * p.ReductionDemiPartInvaliditeAncienCombattant.Valeur;
            f += montant;
            trace.Add(new LigneTrace(
                "Réduction complémentaire maximale : invalidité ou ancien combattant", partsInvalidite, 0m, montant,
                p.ReductionDemiPartInvaliditeAncienCombattant.Source.Reference));
        }

        return f;
    }

    private static string Libelle(NaturePlafond nature) => nature switch
    {
        NaturePlafond.Generale => "demi-parts à charge",
        NaturePlafond.Veuf => "part supplémentaire du veuf",
        NaturePlafond.InvaliditeAncienCombattant => "invalidité ou ancien combattant",
        NaturePlafond.CaseL => "case L",
        NaturePlafond.ParentIsole => "parent isolé (case T)",
        _ => throw new ArgumentOutOfRangeException(nameof(nature), nature, null),
    };
}

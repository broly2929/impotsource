using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat de la réduction d'impôt pour dons (CGI art. 200).</summary>
/// <param name="Base75">Dons retenus au taux de 75 % (7UD plafonné à 1 000 €, 7UQ dans la limite de 2 000 € cumulés).</param>
/// <param name="ExcedentVers66">Excédent de 7UD et 7UQ, basculé au taux de 66 % (V58).</param>
/// <param name="Base66Brute">Reports, 7UF et excédents à 75 % avant la limite de 20 %.</param>
/// <param name="Limite">20 % du revenu imposable.</param>
/// <param name="Base66Retenue">Dons à 66 % retenus dans la limite.</param>
/// <param name="ReportGenere">Part non retenue des reports récents et des dons de l'année : reportable (trace seulement, V70).</param>
/// <param name="ReportPerdu">Part non retenue du report le plus ancien (7XS) : perdue (trace seulement, V70).</param>
/// <param name="Reduction">Réduction arrondie : un seul arrondi sur 75 % × base 75 + 66 % × base 66 retenue (V68, non sourcé).</param>
public sealed record ResultatDons(
    decimal Base75, decimal ExcedentVers66, decimal Base66Brute, decimal Limite, decimal Base66Retenue, decimal ReportGenere, decimal ReportPerdu,
    decimal Reduction, IReadOnlyList<LigneTrace> Trace);

/// <summary>Réduction d'impôt pour dons (CGI art. 200). Fonction pure.</summary>
public static class Dons
{
    /// <summary>
    /// Base 75 = min(7UD ; 1 000) + min(7UQ ; 2 000 − min(7UD ; 1 000)) ; l'excédent bascule à 66 % (V58). Base 66 = reports (7XS le plus ancien d'abord),
    /// 7UF et excédents, retenue dans la limite de 20 % du revenu imposable ; les dons à 75 % retenus ne sont pas soumis à cette limite (D20c, D20d).
    /// Réduction = arrondi(75 % × base 75 + 66 % × base 66 retenue) : un seul arrondi par dispositif (V68, NON SOURCÉ). Assiette des 20 % : revenu net
    /// imposable du moteur (V69, NON SOURCÉ avec 157 bis). Report de l'excédent et ordre d'imputation des reports : trace seulement (V70, NON SOURCÉ).
    /// </summary>
    public static ResultatDons Calculer(ReductionsCreditsFoyer cases, decimal revenuImposable, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuImposable < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuImposable), revenuImposable, "Le revenu imposable ne peut pas être négatif.");
        }

        if (!parametres.Case7UqExiste && cases.Case7UQ > 0m)
        {
            throw new ArgumentException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Case 7UQ inexistante pour les revenus {parametres.AnneeRevenus} : 7UD est plafonné seul ({parametres.DonsPlafond7Ud.Valeur:0} €) ; {parametres.DonsPlafond7Ud.Source.Reference}"),
                nameof(cases));
        }

        var utilises = cases.Case7UD + cases.Case7UQ + cases.Case7UF + cases.Case7XS + cases.Case7XT + cases.Case7XU + cases.Case7XW + cases.Case7XY;
        var trace = new List<LigneTrace>();
        if (utilises == 0m)
        {
            // Sans don saisi, seule la limite (20 % du revenu imposable) est renseignée : elle sert de plafond disponible à l'optimiseur (D24) ; trace inchangée (vide).
            return new ResultatDons(0m, 0m, 0m, parametres.DonsLimiteRevenuImposable.Valeur * revenuImposable, 0m, 0m, 0m, 0m, trace);
        }

        var taux75 = parametres.DonsTauxAidePersonnes;
        var taux66 = parametres.DonsTauxDroitCommun;
        var limiteUd = parametres.DonsPlafond7Ud;
        var limiteUq = parametres.DonsPlafond7Uq;
        var ud = Math.Min(cases.Case7UD, limiteUd.Valeur);
        var uq = Math.Min(cases.Case7UQ, limiteUq.Valeur - ud);
        var base75 = ud + uq;
        var excedent = cases.Case7UD - ud + (cases.Case7UQ - uq);
        trace.Add(new LigneTrace("Dons à " + Montants.Pct(taux75.Valeur) + " retenus (7UD plafonné à " + Montants.Eur(limiteUd.Valeur) + ", 7UQ dans le plafond cumulé de " + Montants.Eur(limiteUq.Valeur) + ")", cases.Case7UD + cases.Case7UQ, taux75.Valeur, base75, limiteUq.Source.Reference, CodesTrace.DonsBase75));
        if (excedent > 0m)
        {
            trace.Add(new LigneTrace("Excédent de 7UD et 7UQ basculé au taux de " + Montants.Pct(taux66.Valeur), excedent, taux66.Valeur, excedent, limiteUd.Source.Reference, CodesTrace.DonsExcedentVers66));
        }

        var limite = parametres.DonsLimiteRevenuImposable.Valeur * revenuImposable;
        var elements = new (decimal Montant, bool PlusAncien)[]
        {
            (cases.Case7XS, true), (cases.Case7XT, false), (cases.Case7XU, false), (cases.Case7XW, false), (cases.Case7XY, false),
            (cases.Case7UF + excedent, false),
        };
        var brute = 0m;
        var restant = limite;
        var retenu = 0m;
        var genere = 0m;
        var perdu = 0m;
        foreach (var (montant, plusAncien) in elements)
        {
            brute += montant;
            var part = Math.Min(montant, restant);
            restant -= part;
            retenu += part;
            if (plusAncien)
            {
                perdu += montant - part;
            }
            else
            {
                genere += montant - part;
            }
        }

        trace.Add(new LigneTrace("Dons à " + Montants.Pct(taux66.Valeur) + " avant limite (reports, 7UF, excédents à " + Montants.Pct(taux75.Valeur) + ")", brute, taux66.Valeur, brute, taux66.Source.Reference, CodesTrace.DonsBase66Brute));
        trace.Add(new LigneTrace(
            "Limite des dons à " + Montants.Pct(taux66.Valeur) + " : " + Montants.Pct(parametres.DonsLimiteRevenuImposable.Valeur) + " du revenu imposable",
            revenuImposable, parametres.DonsLimiteRevenuImposable.Valeur, limite, parametres.DonsLimiteRevenuImposable.Source.Reference, CodesTrace.DonsLimite));
        trace.Add(new LigneTrace("Dons à " + Montants.Pct(taux66.Valeur) + " retenus", brute, taux66.Valeur, retenu, taux66.Source.Reference, CodesTrace.DonsBase66Retenue));
        if (genere > 0m)
        {
            trace.Add(new LigneTrace(
                "Excédent de dons reportable sur les années suivantes (calcul indicatif, non affiché par le simulateur)", genere, 0m, genere,
                parametres.DonsDureeReport.Source.Reference, CodesTrace.DonsReportGenere));
        }

        if (perdu > 0m)
        {
            trace.Add(new LigneTrace(
                "Report le plus ancien (7XS) non imputé : perdu (calcul indicatif, non affiché par le simulateur)", perdu, 0m, perdu,
                parametres.DonsDureeReport.Source.Reference, CodesTrace.DonsReportPerdu));
        }

        // Un arrondi à l'euro par taux, puis somme (simulateur officiel, campagne J8, cas V68 : 1 + 1 = 2 ; D22).
        const string Ref = "simulateur officiel, campagne J8, cas V68 ; D22";
        var brut75 = taux75.Valeur * base75;
        var brut66 = taux66.Valeur * retenu;
        trace.Add(new LigneTrace("Réduction pour dons à " + Montants.Pct(taux75.Valeur) + " avant arrondi", base75, taux75.Valeur, brut75, taux75.Source.Reference + " ; " + Ref, CodesTrace.DonsReductionBrute75));
        var arrondi75 = Montants.ArrondirDispositif(brut75, parametres.Arrondi, "Dons à " + Montants.Pct(taux75.Valeur) + " — ", CodesTrace.DonsArrondi75);
        trace.Add(arrondi75.Ligne);
        trace.Add(new LigneTrace("Réduction pour dons à " + Montants.Pct(taux66.Valeur) + " avant arrondi", retenu, taux66.Valeur, brut66, taux66.Source.Reference + " ; " + Ref, CodesTrace.DonsReductionBrute66));
        var arrondi66 = Montants.ArrondirDispositif(brut66, parametres.Arrondi, "Dons à " + Montants.Pct(taux66.Valeur) + " — ", CodesTrace.DonsArrondi66);
        trace.Add(arrondi66.Ligne);
        var reduction = arrondi75.Montant + arrondi66.Montant;
        trace.Add(new LigneTrace("Réduction pour dons", brut75 + brut66, 0m, reduction, taux66.Source.Reference + " ; " + Ref, CodesTrace.DonsReduction));
        return new ResultatDons(base75, excedent, brute, limite, retenu, genere, perdu, reduction, trace);
    }
}

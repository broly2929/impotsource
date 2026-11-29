using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat du crédit d'impôt pour emploi d'un salarié à domicile (CGI art. 199 sexdecies).</summary>
/// <param name="Plafond">Plafond des dépenses applicable.</param>
/// <param name="BaseRetenue">max(0 ; 7DB − 7DR) limité au plafond.</param>
/// <param name="Credit">Crédit arrondi à l'euro.</param>
public sealed record ResultatSalarieDomicile(decimal Plafond, decimal BaseRetenue, decimal Credit, IReadOnlyList<LigneTrace> Trace);

/// <summary>Crédit d'impôt pour emploi d'un salarié à domicile (CGI art. 199 sexdecies). Fonction pure.</summary>
public static class SalarieDomicile
{
    /// <summary>
    /// Plafond : invalidité (7DG) = 20 000 € sans majoration ; sinon 12 000 € (15 000 € la première année, 7DQ) + 1 500 € par enfant à charge exclusive,
    /// par déclarant né en 1960 ou avant (plus de 65 ans au 31 décembre 2025, simulateur) et par ascendant APA (7DL) + 750 € par enfant en résidence
    /// alternée, au plus 15 000 € (18 000 € la première année). Crédit = arrondi(50 % × min(max(0 ; 7DB − 7DR) ; plafond)) ; les aides sont déduites avant le plafond.
    /// Un déclarant sans année de naissance (null) n'est pas compté âgé de plus de 65 ans, à la différence du simulateur (V74).
    /// </summary>
    public static ResultatSalarieDomicile Calculer(Foyer foyer, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        var cases = foyer.ReductionsCredits;
        if (cases.Case7DB == 0m)
        {
            return new ResultatSalarieDomicile(0m, 0m, 0m, Array.Empty<LigneTrace>());
        }

        var trace = new List<LigneTrace>();
        decimal plafond;
        if (cases.Case7DG)
        {
            plafond = parametres.SalarieDomicilePlafondInvalidite.Valeur;
            trace.Add(new LigneTrace(
                "Salarié à domicile — Plafond des dépenses en cas d'invalidité (7DG), sans majoration", plafond, 0m, plafond,
                parametres.SalarieDomicilePlafondInvalidite.Source.Reference, CodesTrace.SalarieDomicilePlafond));
        }
        else
        {
            var premiere = cases.Case7DQ;
            var baseApplicable = premiere ? parametres.SalarieDomicilePlafondPremiereAnnee : parametres.SalarieDomicilePlafondBase;
            var maximum = premiere ? parametres.SalarieDomicilePlafondMajoreMaximalPremiereAnnee : parametres.SalarieDomicilePlafondMajoreMaximal;
            var ageLimite = parametres.AnneeRevenus - (int)parametres.SalarieDomicileAgeMajoration.Valeur;
            var ages = (cases.Case0DA <= ageLimite ? 1 : 0) + (foyer.Declarant2 is not null && cases.Case0DB <= ageLimite ? 1 : 0);
            var personnes = foyer.Situation.EnfantsExclusifs + ages + cases.Case7DL;
            var majoration = parametres.SalarieDomicileMajorationParPersonne.Valeur * personnes
                + parametres.SalarieDomicileMajorationResidenceAlternee.Valeur * foyer.Situation.EnfantsResidenceAlternee;
            plafond = Math.Min(baseApplicable.Valeur + majoration, maximum.Valeur);
            trace.Add(new LigneTrace(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Salarié à domicile — Plafond des dépenses : base {Montants.Eur(baseApplicable.Valeur)} + majorations {Montants.Eur(majoration)} ({personnes} personne(s) à {Montants.Eur(parametres.SalarieDomicileMajorationParPersonne.Valeur)}, {foyer.Situation.EnfantsResidenceAlternee} enfant(s) en résidence alternée à {Montants.Eur(parametres.SalarieDomicileMajorationResidenceAlternee.Valeur)}), au plus {Montants.Eur(maximum.Valeur)}"),
                baseApplicable.Valeur + majoration, 0m, plafond, maximum.Source.Reference, CodesTrace.SalarieDomicilePlafond));
        }

        var nettes = Math.Max(0m, cases.Case7DB - cases.Case7DR);
        trace.Add(new LigneTrace(
            "Salarié à domicile — Dépenses (7DB) diminuées des aides (7DR)", cases.Case7DB, 0m, nettes, parametres.SalarieDomicilePlafondBase.Source.Reference, CodesTrace.SalarieDomicileDepensesNettes));
        var retenu = Math.Min(nettes, plafond);
        trace.Add(new LigneTrace(
            "Salarié à domicile — Dépenses retenues dans la limite du plafond", nettes, 0m, retenu, parametres.SalarieDomicilePlafondBase.Source.Reference, CodesTrace.SalarieDomicileBaseRetenue));
        var taux = parametres.SalarieDomicileTaux;
        var brut = taux.Valeur * retenu;
        trace.Add(new LigneTrace("Salarié à domicile — Crédit avant arrondi (" + Montants.Pct(taux.Valeur) + " des dépenses retenues)", retenu, taux.Valeur, brut, taux.Source.Reference, CodesTrace.SalarieDomicileCreditBrut));
        var arrondi = Montants.ArrondirDispositif(brut, parametres.Arrondi, "Salarié à domicile — ", CodesTrace.SalarieDomicileArrondi);
        trace.Add(arrondi.Ligne);
        trace.Add(new LigneTrace("Salarié à domicile — Crédit d'impôt", brut, 0m, arrondi.Montant, taux.Source.Reference, CodesTrace.SalarieDomicileCredit));
        return new ResultatSalarieDomicile(plafond, retenu, arrondi.Montant, trace);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat de la décote.</summary>
/// <param name="ImpotAvantDecote">Impôt I, déjà arrondi (fin du quotient familial).</param>
/// <param name="Forfait">Forfait applicable (897 € ou 1 483 € pour les revenus 2025).</param>
/// <param name="Decote">d = min(max(0 ; forfait − coefficient × I) ; I), arrondie à l'euro (0,50 compté pour 1) avant soustraction.</param>
/// <param name="ImpotApresDecote">I − d (d arrondie).</param>
public sealed record ResultatDecote(
    decimal ImpotAvantDecote, decimal Forfait, decimal Decote, decimal ImpotApresDecote, IReadOnlyList<LigneTrace> Trace);

/// <summary>Décote de l'impôt sur le revenu (CGI art. 197 I-4 a). Fonction pure.</summary>
public static class Decote
{
    /// <summary>
    /// Calcule la décote : d = min(max(0 ; forfait − coefficient × I) ; I) ; impôt après décote = I − arrondi(d).
    /// La décote est arrondie à l'euro (0,50 compté pour 1) AVANT soustraction : verdict du simulateur officiel (cas V08, consulté le
    /// 2026-11-28 ; I = 1 000 → décote 445, impôt 555), appui textuel partiel CGI art. 1657, 1 (arrondi étendu aux réductions).
    /// </summary>
    /// <param name="impotApresPlafonnement">Impôt I résultant du quotient familial et de son plafonnement, DÉJÀ ARRONDI à l'euro.</param>
    /// <param name="situation">Situation du foyer : le forfait dépend seulement de l'imposition commune (Marie), non du nombre de parts.</param>
    /// <exception cref="ArgumentOutOfRangeException">Impôt négatif ou non entier.</exception>
    public static ResultatDecote Calculer(decimal impotApresPlafonnement, SituationFoyer situation, ParametresDecote parametres)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(parametres);
        if (impotApresPlafonnement < 0m || impotApresPlafonnement != decimal.Truncate(impotApresPlafonnement))
        {
            throw new ArgumentOutOfRangeException(
                nameof(impotApresPlafonnement), impotApresPlafonnement, "L'impôt doit être positif ou nul et déjà arrondi à l'euro.");
        }

        var impot = impotApresPlafonnement;
        var commune = situation.Situation == SituationFamiliale.Marie;
        var forfait = commune ? parametres.ForfaitImpositionCommune : parametres.ForfaitPersonneSeule;
        var coefficient = parametres.Coefficient;
        var referenceDecote = coefficient.Source.Reference;
        var trace = new List<LigneTrace>
        {
            new("Impôt avant décote (arrondi, fin de quotient familial)", impot, 0m, impot, referenceDecote, CodesTrace.DecoteImpotAvant),
            new(
                commune ? "Forfait de la décote (imposition commune)" : "Forfait de la décote (personne seule)",
                impot, 0m, forfait.Valeur, forfait.Source.Reference, CodesTrace.DecoteForfait),
        };

        var partImpot = coefficient.Valeur * impot;
        trace.Add(new LigneTrace(
            string.Create(CultureInfo.InvariantCulture, $"Fraction de l'impôt : {coefficient.Valeur * 100:0.##} % de l'impôt"),
            impot, coefficient.Valeur, partImpot, referenceDecote, CodesTrace.DecoteFraction));

        var decoteBrute = Math.Min(Math.Max(0m, forfait.Valeur - partImpot), impot);
        trace.Add(new LigneTrace(
            "Décote = min(max(0 ; forfait − fraction de l'impôt) ; impôt), avant arrondi", forfait.Valeur, 0m, decoteBrute, referenceDecote, CodesTrace.DecoteBrute));

        // Arrondi à l'euro commun à tout l'impôt (CGI art. 1657, 1 : paramètre d'arrondi sourcé du millésime), étendu à la décote (V08).
        var arrondi = Bareme.ArrondirImpot(decoteBrute, parametres.Arrondi);
        var decote = arrondi.Montant;
        trace.Add(arrondi.Ligne with
        {
            Libelle = "Arrondi de la décote à l'euro le plus proche (0,50 compté pour 1), avant soustraction",
            Reference = string.Create(CultureInfo.InvariantCulture, $"CGI art. 197 I-4 a ; arrondi {parametres.Arrondi.Source.Reference} ; simulateur officiel V08"),
            Code = CodesTrace.DecoteArrondi,
        });

        var apres = impot - decote;
        trace.Add(new LigneTrace("Impôt après décote (impôt − décote arrondie)", impot, 0m, apres, referenceDecote, CodesTrace.DecoteImpotApres));

        return new ResultatDecote(impot, forfait.Valeur, decote, apres, trace);
    }
}

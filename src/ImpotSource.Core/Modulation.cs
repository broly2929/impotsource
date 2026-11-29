using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

public enum SensModulation
{
    Hausse,
    Identique,
    Baisse,
}

/// <summary>Modulation du prélèvement à la source (CGI art. 204 J).</summary>
/// <param name="TauxModule">Taux de foyer recalculé sur le foyer estimé (pourcentage, une décimale).</param>
/// <param name="AssietteEstimee">Assiette estimée de l'année en cours (revenus du champ du PAS déclarés du foyer estimé).</param>
/// <param name="PrelevementEstime">Taux modulé × assiette estimée.</param>
/// <param name="PrelevementSansModulation">Assiette estimée × (2/3 × taux de janvier à août + 1/3 × taux de septembre à décembre).</param>
/// <param name="EcartRelatif">(prélèvement sans modulation − prélèvement estimé) / prélèvement sans modulation ; positif pour une baisse.</param>
/// <param name="Admise">Hausse ou prélèvement identique : toujours admise ; baisse : admise si l'écart est strictement supérieur au seuil.</param>
public sealed record ResultatModulation(
    decimal TauxModule, decimal AssietteEstimee, decimal PrelevementEstime, decimal PrelevementSansModulation, SensModulation Sens, decimal EcartRelatif,
    bool Admise, ResultatTauxPas TauxEstime, IReadOnlyList<LigneTrace> Trace);

/// <summary>Modulation du taux sur une estimation des revenus de l'année en cours (CGI art. 204 J). Fonction pure.</summary>
public static class Modulation
{
    private const string Reference =
        "CGI art. 204 J III-1, III-3 et III-4 (LEGIARTI000046860839, en vigueur depuis le 2023-01-01) ; service authentifié non simulable (V83) ; D21";

    /// <summary>
    /// Taux modulé = taux de foyer recalculé par le même moteur sur le foyer estimé (paramètres du millésime), prélèvement estimé = taux modulé × assiette estimée,
    /// prélèvement sans modulation = assiette estimée × (2/3 × taux de janvier à août + 1/3 × taux de septembre à décembre), taux saisis. Une hausse est toujours admise ;
    /// une baisse n'est admise que si le prélèvement estimé est inférieur de plus de 5 % au prélèvement sans modulation (écart strictement supérieur au seuil).
    /// Aucun arrondi n'est appliqué aux prélèvements (NON SOURCÉ).
    /// </summary>
    /// <param name="foyerEstime">Foyer des revenus estimés de l'année en cours.</param>
    /// <param name="tauxJanvierAout">Taux appliqué de janvier à août, en pourcentage.</param>
    /// <param name="tauxSeptembreDecembre">Taux appliqué de septembre à décembre, en pourcentage.</param>
    /// <exception cref="ArgumentOutOfRangeException">Taux hors de [0 ; 100[.</exception>
    public static ResultatModulation Calculer(Foyer foyerEstime, ParametresFoyer parametres, decimal tauxJanvierAout, decimal tauxSeptembreDecembre)
    {
        ArgumentNullException.ThrowIfNull(foyerEstime);
        ArgumentNullException.ThrowIfNull(parametres);
        if (tauxJanvierAout < 0m || tauxJanvierAout >= 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(tauxJanvierAout), tauxJanvierAout, "Le taux est un pourcentage dans [0 ; 100[.");
        }

        if (tauxSeptembreDecembre < 0m || tauxSeptembreDecembre >= 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(tauxSeptembreDecembre), tauxSeptembreDecembre, "Le taux est un pourcentage dans [0 ; 100[.");
        }

        var pas = parametres.Pas ?? throw new ArgumentException("Les paramètres du prélèvement à la source (J7) sont absents des paramètres du foyer.", nameof(parametres));
        var impotEstime = ImpotFoyer.Calculer(foyerEstime, parametres);
        var taux = TauxPas.CalculerFoyer(impotEstime, foyerEstime, parametres);
        var assiette = taux.DenominateurF;
        var estime = taux.Taux / 100m * assiette;
        var poids1 = pas.PonderationNumerateurJanvierAout.Valeur;
        var denominateur = pas.PonderationDenominateur.Valeur;
        var tauxPondere = (poids1 * tauxJanvierAout + (denominateur - poids1) * tauxSeptembreDecembre) / denominateur;
        var sans = assiette * tauxPondere / 100m;
        var ecartAbsolu = sans - estime;
        var ecart = sans > 0m ? ecartAbsolu / sans : 0m;
        var sens = estime > sans ? SensModulation.Hausse : estime < sans ? SensModulation.Baisse : SensModulation.Identique;
        var seuil = pas.SeuilModulationBaisse;
        var admise = sens != SensModulation.Baisse || ecartAbsolu > seuil.Valeur * sans;

        var trace = new List<LigneTrace>(taux.Trace)
        {
            new("Modulation — Taux modulé : taux de foyer recalculé sur le foyer estimé", assiette, 0m, taux.Taux, Reference, CodesTrace.ModulationTauxModule),
            new("Modulation — Prélèvement estimé : taux modulé × assiette estimée", assiette, taux.Taux / 100m, estime, Reference, CodesTrace.ModulationPrelevementEstime),
            new(
                string.Create(CultureInfo.InvariantCulture, $"Modulation — Prélèvement sans modulation : assiette estimée × ({poids1:0}/{denominateur:0} × {tauxJanvierAout:0.##} % + {denominateur - poids1:0}/{denominateur:0} × {tauxSeptembreDecembre:0.##} %)"),
                assiette, tauxPondere / 100m, sans, pas.PonderationNumerateurJanvierAout.Source.Reference, CodesTrace.ModulationPrelevementSansModulation),
            new("Modulation — Écart relatif entre le prélèvement sans modulation et le prélèvement estimé", sans, ecart, ecartAbsolu, Reference, CodesTrace.ModulationEcart),
            new(
                sens switch
                {
                    SensModulation.Hausse => "Modulation — Hausse : toujours admise",
                    SensModulation.Identique => "Modulation — Prélèvement identique : admis",
                    _ => admise ? "Modulation — Baisse admise : écart strictement supérieur au seuil" : "Modulation — Baisse refusée : écart inférieur ou égal au seuil",
                },
                ecart, seuil.Valeur, admise ? 1m : 0m, seuil.Source.Reference, CodesTrace.ModulationDecision),
        };

        return new ResultatModulation(taux.Taux, assiette, estime, sans, sens, ecart, admise, taux, trace);
    }
}

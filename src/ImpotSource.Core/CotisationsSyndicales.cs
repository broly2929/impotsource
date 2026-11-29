using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat du crédit d'impôt pour cotisations syndicales (CGI art. 199 quater C).</summary>
/// <param name="Credit">Crédit du foyer, arrondi à l'euro (arrondi de la somme des déclarants, V72 non sourcé).</param>
public sealed record ResultatCotisationsSyndicales(decimal Credit, IReadOnlyList<LigneTrace> Trace);

/// <summary>Crédit d'impôt pour cotisations syndicales (CGI art. 199 quater C). Fonction pure.</summary>
public static class CotisationsSyndicales
{
    /// <summary>
    /// Par déclarant : 66 % × min(cotisations ; 1 % × (salaires + pensions de l'adhérent, avant déduction de 10 %)) ; crédit du foyer = arrondi de la somme
    /// (V72, NON SOURCÉ). Nul pour un déclarant dont les frais réels sont retenus (1AK supérieur au forfait, D19, V66b) ; crédit dû si 1AK est saisi mais
    /// inférieur au forfait (V66). 7AG (personne à charge) : hors v1.
    /// </summary>
    /// <param name="fraisReelsRetenusDeclarant1">Vrai si les frais réels du déclarant 1 sont retenus à la place de la déduction forfaitaire.</param>
    /// <param name="fraisReelsRetenusDeclarant2">Idem pour le déclarant 2.</param>
    public static ResultatCotisationsSyndicales Calculer(
        Foyer foyer, bool fraisReelsRetenusDeclarant1, bool fraisReelsRetenusDeclarant2, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        var cases = foyer.ReductionsCredits;
        var trace = new List<LigneTrace>();
        if (cases.Case7AC == 0m && cases.Case7AE == 0m)
        {
            return new ResultatCotisationsSyndicales(0m, trace);
        }

        var taux = parametres.SyndicatsTaux;
        var limite = parametres.SyndicatsLimite;
        var somme = 0m;
        somme += Declarant("Déclarant 1", cases.Case7AC, foyer.Declarant1, fraisReelsRetenusDeclarant1, CodesTrace.SyndicatsDeclarant1, parametres, trace);
        if (foyer.Declarant2 is not null)
        {
            somme += Declarant("Déclarant 2", cases.Case7AE, foyer.Declarant2, fraisReelsRetenusDeclarant2, CodesTrace.SyndicatsDeclarant2, parametres, trace);
        }

        trace.Add(new LigneTrace("Cotisations syndicales — Crédit du foyer avant arrondi", somme, taux.Valeur, somme, taux.Source.Reference, CodesTrace.SyndicatsBrut));
        var arrondi = Montants.ArrondirDispositif(somme, parametres.Arrondi, "Cotisations syndicales — ", CodesTrace.SyndicatsArrondi);
        trace.Add(arrondi.Ligne);
        trace.Add(new LigneTrace("Cotisations syndicales — Crédit d'impôt", somme, 0m, arrondi.Montant, limite.Source.Reference, CodesTrace.SyndicatsCredit));
        return new ResultatCotisationsSyndicales(arrondi.Montant, trace);
    }

    private static decimal Declarant(
        string nom, decimal cotisations, RevenusPersonne revenus, bool fraisReelsRetenus, string code, ParametresReductionsCredits parametres, List<LigneTrace> trace)
    {
        var taux = parametres.SyndicatsTaux;
        if (cotisations == 0m)
        {
            return 0m;
        }

        if (fraisReelsRetenus)
        {
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Cotisations syndicales — {nom} : frais réels retenus, aucun crédit"), cotisations, 0m, 0m, taux.Source.Reference, code));
            return 0m;
        }

        var plafond = parametres.SyndicatsLimite.Valeur * (revenus.Salaires + revenus.Pensions);
        var retenu = Math.Min(cotisations, plafond);
        var credit = taux.Valeur * retenu;
        trace.Add(new LigneTrace(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Cotisations syndicales — {nom} : {Montants.Pct(taux.Valeur)} de min(cotisations {Montants.Eur(cotisations)} ; {Montants.Pct(parametres.SyndicatsLimite.Valeur)} des salaires et pensions = {Montants.Eur(plafond)})"),
            retenu, taux.Valeur, credit, taux.Source.Reference, code));
        return credit;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>
/// Immobilisations et amortissements de la location meublée au réel (jalon J17, D43). Fonction pure, exercice = année civile. Amortissement linéaire seul (V106), départ à la date de mise
/// en service (V104), prorata en jours exacts et dernière année résiduelle (V105), frais d'acquisition ventilés entre terrain et construction (V113). Aucun arrondi : l'arrondi à l'euro
/// des lignes déclarées (2033-NOT-SD p. 6) relève de J18. Aucun seuil de faible valeur (V103) ni durée ou quote-part par défaut (D43, arbitrage 2).
/// </summary>
public static class CalculAmortissementsLmnp
{
    private const string RefBase = "CGI ann. III art. 38 quinquies 1 a ; BOI-BIC-AMT-10-30-20-20130923 § 20 (base = prix de revient, sans valeur résiduelle)";
    private const string RefFrais = "CGI ann. III art. 38 quinquies 1 a ; V113 (ventilation au prorata des valeurs d'origine, non sourcée)";
    private const string RefDotation = "BOI-BIC-AMT-10-30-20-20130923 § 30 (dotation linéaire) ; BOI-BIC-AMT-20-10-20120912 § 120, 190, 240 ; V104 (levé en principe), V105 (partiellement levé : dénominateur, dernière année, arrondi non écrits)";
    private const string RefJours = "BOI-BIC-AMT-20-10-20120912 § 240 (prorata décompté en jours) ; V104, V105 (jour de mise en service compté, jour de sortie non compté : lecture non écrite)";
    private const string RefVnc = "BOI-BIC-AMT-10-30-20-20130923 § 20 ; CGI ann. II art. 15 bis (VNC de sortie d'un composant remplacé)";
    private const string RefVncCession = "BOI-BIC-AMT-20-10-20120912 § 250, al. 1 (amortissement de la période d'utilisation jusqu'à la cession) ; CGI art. 150 VB III ; BOI-BIC-CHAMP-40-20-20260819 § 270, 280 ; V123, V128 (VNC à la cession hors résultat)";
    private const string RefTotaux = "2033-NOT-SD (tableau des immobilisations et amortissements, formulaire 2033-C) ; totaux des lignes de l'exercice";
    private const string RefExclue = "BOI-BIC-AMT-20-10-20120912 § 110 (aucune dotation avant la mise en service) ; BOI-BIC-AMT-20-10-20120912 § 250 (sortie : dotation pour la période d'utilisation) ; V104, V105";
    private const string RefCharge = "CGI ann. III art. 38 quinquies 1 a (option irrévocable : frais déduits des charges, traités en J18 ; V110)";

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);

    /// <summary>Fin du plan d'amortissement : mise en service + durée en années (29 février : 28 février d'une année non bissextile ; V104).</summary>
    public static DateOnly FinDuPlan(DateOnly miseEnService, int dureeAnnees) => miseEnService.AddYears(dureeAnnees);

    /// <summary>Calcule les amortissements de l'exercice pour l'ensemble des biens.</summary>
    /// <param name="biens">Biens meublés, chacun avec ses immobilisations ordonnées.</param>
    /// <param name="option">Option des frais d'acquisition, commune à tous les biens.</param>
    /// <param name="exercice">Année civile de l'exercice.</param>
    /// <param name="cessions">Dates de cession dans l'exercice, par identifiant de bien (V123) : chaque immobilisation dont la sortie n'est pas antérieure ou égale à la cession est amortie jusqu'à la
    /// veille de la cession (BOI-BIC-AMT-20-10-20120912 § 250, al. 1 ; jour de cession non compté, V105) ; sa VNC n'est pas une charge du résultat (V128).</param>
    /// <exception cref="ArgumentException">Identifiants en double, frais incorporés sans terrain ni construction (ou de valeur nulle), exercice hors bornes.</exception>
    public static ResultatAmortissementsLmnp Calculer(IReadOnlyList<BienMeuble> biens, OptionFraisAcquisition option, int exercice, IReadOnlyDictionary<string, DateOnly>? cessions = null)
    {
        ArgumentNullException.ThrowIfNull(biens);
        if (exercice is < 1 or > 9990)
        {
            throw new ArgumentOutOfRangeException(nameof(exercice), exercice, "L'exercice doit être une année civile valide.");
        }

        if (biens.Select(b => b.Identifiant).Distinct(StringComparer.Ordinal).Count() != biens.Count)
        {
            throw new ArgumentException("Deux biens ne peuvent pas avoir le même identifiant.", nameof(biens));
        }

        var trace = new List<LigneTrace>();
        var resultats = biens.Select(b => Bien(b, option, exercice, cessions is not null && cessions.TryGetValue(b.Identifiant, out var c) ? c : null, trace)).ToList();
        var totaux = resultats.Aggregate(Vide, (t, b) => t.Plus(b.Totaux));
        var frais = resultats.Sum(b => b.FraisPassesEnCharge);
        var vnc = resultats.Sum(b => b.VncSorties);
        TracerTotaux(totaux, exercice, trace);
        return new ResultatAmortissementsLmnp(exercice, option, resultats, totaux, frais, vnc, trace);
    }

    private static void TracerTotaux(Totaux2033C totaux, int exercice, List<LigneTrace> trace)
    {
        TracerLigne("terrains", totaux.Terrains, exercice, CodesTrace.LmnpAmortTotalTerrains, trace);
        TracerLigne("constructions", totaux.Constructions, exercice, CodesTrace.LmnpAmortTotalConstructions, trace);
        TracerLigne("agencements et travaux", totaux.Agencements, exercice, CodesTrace.LmnpAmortTotalAgencements, trace);
        TracerLigne("mobilier (autres immobilisations corporelles)", totaux.AutresImmobilisationsCorporelles, exercice, CodesTrace.LmnpAmortTotalMobilier, trace);
        TracerLigne("total", totaux.Total, exercice, CodesTrace.LmnpAmortTotal, trace);
    }

    /// <summary>Base = brut de fin, Montant = dotations de l'exercice ; les amortissements de fin figurent au libellé.</summary>
    private static void TracerLigne(string nature, LigneImmobilisations2033C ligne, int exercice, string code, List<LigneTrace> trace)
        => trace.Add(new LigneTrace(
            Texte($"2033-C {exercice} — {nature} : brut de fin {ligne.BrutFin}, dotations {ligne.Dotations}, amortissements de fin {ligne.AmortFin}"),
            ligne.BrutFin, 0m, ligne.Dotations, RefTotaux, code));

    private static readonly Totaux2033C Vide = new(Ligne0, Ligne0, Ligne0, Ligne0);

    private static LigneImmobilisations2033C Ligne0 => new(0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m);

    /// <summary>
    /// Immobilisation hors de l'exercice : mise en service après l'exercice, sortie avant l'exercice, ou (V130, lecture non sourcée) mise en service le jour de la cession ou après : aucune ligne
    /// de la 2033-C, aucune dotation, aucune VNC. Prédicat unique, partagé avec le calcul de la limite (index parallèles).
    /// </summary>
    internal static bool Exclue(Immobilisation immo, int exercice, DateOnly? cession, out string motif)
    {
        if (immo.MiseEnService.Year > exercice)
        {
            motif = "mise en service postérieure à l'exercice";
            return true;
        }

        if (immo.Sortie is { } sortie && sortie.Year < exercice)
        {
            motif = "sortie antérieure à l'exercice";
            return true;
        }

        if (cession is { } c && immo.MiseEnService >= c)
        {
            motif = "mise en service à partir de la date de cession (V130)";
            return true;
        }

        motif = string.Empty;
        return false;
    }

    private static ResultatAmortissementsBien Bien(BienMeuble bien, OptionFraisAcquisition option, int exercice, DateOnly? cession, List<LigneTrace> trace)
    {
        var parts = Ventiler(bien, option);
        var lignes = new List<AmortissementImmobilisation>();
        var totaux = Vide;
        for (var i = 0; i < bien.Immobilisations.Count; i++)
        {
            var immo = bien.Immobilisations[i];
            if (Exclue(immo, exercice, cession, out var motif))
            {
                trace.Add(new LigneTrace(Texte($"{bien.Libelle} — {immo.Libelle} — exclue de l'exercice {exercice} ({motif})"), immo.ValeurOrigine, 0m, 0m, RefExclue, CodesTrace.LmnpAmortExclue));
                continue;
            }

            var amorti = Amortir(bien, immo, parts[i], exercice, cession, trace);
            lignes.Add(amorti);
            totaux = Ajouter(totaux, immo, amorti, exercice);
        }

        // V110 : frais passés en charge déduits l'exercice d'acquisition seulement (date vide ou de l'exercice ; la date vide avec frais est refusée par le résultat).
        var charge = option == OptionFraisAcquisition.Charge && (bien.DateAcquisition is not { } acquisition || acquisition.Year == exercice) ? bien.FraisAcquisition : 0m;
        if (charge > 0m)
        {
            trace.Add(new LigneTrace(Texte($"{bien.Libelle} — frais d'acquisition passés en charge"), charge, 0m, charge, RefCharge, CodesTrace.LmnpAmortFraisCharge));
        }

        var vnc = lignes.Where(l => l.SortieDansExercice && !l.SortieParCession).Sum(l => l.Vnc);
        return new ResultatAmortissementsBien(bien.Identifiant, bien.Libelle, bien.Titulaire, lignes, totaux, charge, vnc);
    }

    /// <summary>V113 : frais incorporés répartis entre les terrains et constructions du bien au prorata des valeurs d'origine, le reste au dernier d'entre eux.</summary>
    private static decimal[] Ventiler(BienMeuble bien, OptionFraisAcquisition option)
    {
        var parts = new decimal[bien.Immobilisations.Count];
        if (option != OptionFraisAcquisition.Incorporation || bien.FraisAcquisition == 0m)
        {
            return parts;
        }

        var indices = Enumerable.Range(0, parts.Length)
            .Where(i => bien.Immobilisations[i].Nature is NatureImmobilisation.Terrain or NatureImmobilisation.Construction).ToList();
        var total = indices.Sum(i => bien.Immobilisations[i].ValeurOrigine);
        if (indices.Count == 0 || total == 0m)
        {
            throw new ArgumentException(
                Texte($"Le bien « {bien.Libelle} » a des frais d'acquisition incorporés mais aucun terrain ni aucune construction de valeur non nulle pour les recevoir : saisir le terrain et la construction, ou passer les frais en charge."),
                nameof(bien));
        }

        var reparti = 0m;
        for (var k = 0; k < indices.Count - 1; k++)
        {
            parts[indices[k]] = bien.FraisAcquisition * bien.Immobilisations[indices[k]].ValeurOrigine / total;
            reparti += parts[indices[k]];
        }

        parts[indices[^1]] = bien.FraisAcquisition - reparti;
        return parts;
    }

    private static AmortissementImmobilisation Amortir(BienMeuble bien, Immobilisation immo, decimal frais, int exercice, DateOnly? cession, List<LigneTrace> trace)
    {
        // V129 (lecture non sourcée) : une sortie saisie le jour de la cession ou après est absorbée par la cession ; seule une sortie strictement antérieure reste une sortie de composant.
        var parCession = cession is { } c && (immo.Sortie is not { } sortieSaisie || sortieSaisie >= c);
        if (cession is { } cs && immo.Sortie is { } sortieSaisieTracee && sortieSaisieTracee >= cs)
        {
            var moment = sortieSaisieTracee == cs ? "le jour de la cession" : Texte($"le {sortieSaisieTracee:yyyy-MM-dd} postérieure à la cession");
            trace.Add(new LigneTrace(
                Texte($"{bien.Libelle} — {immo.Libelle} — sortie saisie {moment} : traitée comme la cession (VNC hors résultat) (V129)"), immo.ValeurOrigine, 0m, 0m, RefVncCession, CodesTrace.LmnpAmortVnc));
        }

        var dateSortie = parCession ? cession : immo.Sortie;
        var baseAmortissable = immo.ValeurOrigine + frais;
        var prefixe = Texte($"{bien.Libelle} — {immo.Libelle}");
        var jours = 0;
        var cumulDebut = 0m;
        var dotation = 0m;
        if (immo.DureeAnnees is { } duree)
        {
            for (var a = immo.MiseEnService.Year; a < exercice; a++)
            {
                cumulDebut += Dotation(baseAmortissable, duree, immo.MiseEnService, dateSortie, a, cumulDebut, out _);
            }

            dotation = Dotation(baseAmortissable, duree, immo.MiseEnService, dateSortie, exercice, cumulDebut, out jours);
        }

        var cumulFin = cumulDebut + dotation;
        var vnc = baseAmortissable - cumulFin;
        var sortie = dateSortie is { } d && d.Year == exercice;
        if (frais > 0m)
        {
            trace.Add(new LigneTrace(Texte($"{prefixe} — frais d'acquisition incorporés"), immo.ValeurOrigine, 0m, frais, RefFrais, CodesTrace.LmnpAmortFrais));
        }

        trace.Add(new LigneTrace(Texte($"{prefixe} — base amortissable"), immo.ValeurOrigine, 0m, baseAmortissable, RefBase, CodesTrace.LmnpAmortBase));
        if (immo.DureeAnnees is { } dureeAnnees)
        {
            trace.Add(new LigneTrace(Texte($"{prefixe} — jours amortis dans l'exercice {exercice} (durée {dureeAnnees} ans)"), 0m, 0m, jours, RefJours, CodesTrace.LmnpAmortJours));
            trace.Add(new LigneTrace(Texte($"{prefixe} — dotation de l'exercice {exercice}"), baseAmortissable, 0m, dotation, RefDotation, CodesTrace.LmnpAmortDotation));
        }

        trace.Add(new LigneTrace(
            Texte($"{prefixe} — {(parCession && sortie ? "VNC à la cession : hors résultat (plus-value hors périmètre)" : sortie ? "VNC de sortie" : "VNC de fin d'exercice")}"),
            baseAmortissable, 0m, vnc, parCession && sortie ? RefVncCession : RefVnc, CodesTrace.LmnpAmortVnc));
        return new AmortissementImmobilisation(
            immo.Libelle, immo.Nature, baseAmortissable, frais, jours, cumulDebut, dotation, cumulFin, vnc, sortie, immo.MiseEnService.Year == exercice, parCession, dateSortie, immo.DureeAnnees);
    }

    /// <summary>
    /// Dotation d'une année : base × jours / (durée × jours de l'année) en une division (V105) ; l'année qui contient le jour précédant la fin du plan, si l'immobilisation n'est pas
    /// sortie avant, reçoit le résiduel (base − cumul antérieur). Rien après la fin du plan ni après la sortie.
    /// </summary>
    private static decimal Dotation(decimal baseAmortissable, int duree, DateOnly miseEnService, DateOnly? sortie, int annee, decimal cumulAnterieur, out int jours)
    {
        var debutAnnee = new DateOnly(annee, 1, 1);
        var debutSuivante = new DateOnly(annee + 1, 1, 1);
        var fin = FinDuPlan(miseEnService, duree);
        var limite = sortie is { } s && s < fin ? s : fin;
        var fenetreFin = limite < debutSuivante ? limite : debutSuivante;
        var fenetreDebut = miseEnService > debutAnnee ? miseEnService : debutAnnee;
        jours = Math.Max(0, fenetreFin.DayNumber - fenetreDebut.DayNumber);
        var joursAnnee = debutSuivante.DayNumber - debutAnnee.DayNumber;
        var sortieAvantFin = sortie is { } sf && sf < fin;
        if (!sortieAvantFin && fin.AddDays(-1).Year == annee)
        {
            return baseAmortissable - cumulAnterieur;
        }

        return jours == 0 ? 0m : baseAmortissable * jours / (duree * joursAnnee);
    }

    private static Totaux2033C Ajouter(Totaux2033C totaux, Immobilisation immo, AmortissementImmobilisation a, int exercice)
    {
        var debut = immo.MiseEnService.Year < exercice ? a.Base : 0m;
        var augmentation = immo.MiseEnService.Year == exercice ? a.Base : 0m;
        var diminution = a.SortieDansExercice ? a.Base : 0m;
        var amortDiminution = a.SortieDansExercice ? a.CumulFin : 0m;
        var ligne = new LigneImmobilisations2033C(
            debut, augmentation, diminution, debut + augmentation - diminution, a.CumulDebut, a.Dotation, amortDiminution, a.CumulDebut + a.Dotation - amortDiminution);
        return immo.Nature switch
        {
            NatureImmobilisation.Terrain => totaux with { Terrains = totaux.Terrains.Plus(ligne) },
            NatureImmobilisation.Construction => totaux with { Constructions = totaux.Constructions.Plus(ligne) },
            NatureImmobilisation.AgencementsTravaux => totaux with { Agencements = totaux.Agencements.Plus(ligne) },
            _ => totaux with { AutresImmobilisationsCorporelles = totaux.AutresImmobilisationsCorporelles.Plus(ligne) },
        };
    }
}

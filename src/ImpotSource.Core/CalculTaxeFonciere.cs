using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>
/// Recalcul et contrôle d'un avis de taxe foncière sur les propriétés bâties 2026 (jalon J25, D47). Fonction pure. Lecture retenue de V132 : cotisation de chaque collectivité arrondie à l'euro
/// (CGI art. 1657, 1, al. 4 ; 0,50 compté pour 1) ; frais de chaque catégorie de l'art. 1641 = taux total × somme des cotisations arrondies de la catégorie, arrondi à l'euro ; total = somme des
/// cotisations et des frais arrondis. Lecture retenue de V133 : total de l'avis, frais compris, strictement inférieur à 12 € : non mis en recouvrement (art. 1657, 2), montant à payer 0 €.
/// Aucun taux n'est arrondi (les taux sont saisis tels que sur l'avis). Aucun lien avec le calcul de l'impôt sur le revenu.
/// </summary>
public static class CalculTaxeFonciere
{
    private const string RefArrondi = "CGI art. 1657, 1, al. 1, 2, 4 et 5 (euro le plus proche, 0,50 compté pour 1)";
    private const string RefCotisation = "CGI art. 1388 (base nette) ; " + RefArrondi + " ; V132";
    private const string RefBaseTeom = "CGI art. 1522, I (revenu net de l'art. 1388) ; BOI-IF-AUT-90-10-20240703 § 320 (abattements des art. 1388 bis à nonies non applicables) ; CGI art. 1657, 1, al. 2";
    private const string RefCotisationTeom = "CGI art. 1522, I ; " + RefArrondi + " ; part incitative saisie, ajoutée sans arrondi (V132)";
    private const string RefSeuil = "CGI art. 1657, 2 (« inférieur à 12 € », « par article de rôle ») ; BOI-IF-AUT-90-10-20240703 § 410 (« par avis d'imposition ») ; V133";

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);

    private sealed record CategorieFraisTaxeFonciere(string Code, string Nom, string Reference, TauxFraisTaxeFonciere Taux, decimal Somme, bool Presente, decimal? Avis, CollectiviteTaxeFonciere[] Membres);

    /// <summary>Recalcule l'avis et le compare aux montants saisis (sans dispositif personnel).</summary>
    /// <exception cref="ArgumentException">Entrée invalide (montant négatif ou non entier, taux hors de 0 à 100 %, base supérieure au revenu net, collectivité en double, TEOM incohérente, avis vide).</exception>
    public static ResultatTaxeFonciere Calculer(AvisTaxeFonciere avis, ParametresTaxeFonciere parametres) => Calculer(avis, parametres, null, null);

    /// <summary>
    /// Recalcule l'avis avec les dispositifs personnels de la situation (jalon J27, D49) : maintien (base) puis exonération puis dégrèvement de l'art. 1391 B sur la cotisation restante, frais compris (V139) ;
    /// seuil de 12 € apprécié après eux (V140). Sans situation, résultat identique à <see cref="Calculer(AvisTaxeFonciere, ParametresTaxeFonciere)"/>.
    /// </summary>
    /// <exception cref="ArgumentException">Entrée invalide (avis ou situation).</exception>
    /// <exception cref="ArgumentNullException">Situation sans paramètres des dispositifs.</exception>
    public static ResultatTaxeFonciere Calculer(AvisTaxeFonciere avis, ParametresTaxeFonciere parametres, SituationTaxeFonciere? situation, ParametresDispositifsTaxeFonciere? dispositifs)
    {
        ArgumentNullException.ThrowIfNull(avis);
        ArgumentNullException.ThrowIfNull(parametres);
        Valider(avis);
        PlanDispositifsTaxeFonciere? plan = null;
        if (situation is not null)
        {
            ArgumentNullException.ThrowIfNull(dispositifs);
            plan = EvaluationDispositifsTaxeFonciere.Evaluer(situation, dispositifs);
        }

        var abattement = plan?.Abattement;

        var lignes = new List<LigneControleTaxeFonciere>();
        var trace = new List<LigneTrace>();

        void Ajouter(string code, string libelle, decimal baseCalcul, decimal taux, decimal recalcul, decimal? valeurAvis, string reference)
        {
            decimal? ecart = valeurAvis.HasValue ? recalcul - valeurAvis.Value : null;
            lignes.Add(new LigneControleTaxeFonciere(code, libelle, recalcul, valeurAvis, ecart, ecart.HasValue ? ecart.Value == 0m : null, reference));
            trace.Add(new LigneTrace(libelle, baseCalcul, taux, recalcul, reference, code));
        }

        var cotisations = new Dictionary<CollectiviteTaxeFonciere, decimal>();
        foreach (var l in avis.Collectivites.OrderBy(c => c.Collectivite))
        {
            var baseRetenue = l.Base;
            if (abattement is not null)
            {
                baseRetenue = Montants.Euro(l.Base * (abattement.Denominateur - (plan!.QuotePart * abattement.Numerateur)) / abattement.Denominateur);
                trace.Add(new LigneTrace(
                    Texte($"Taxe foncière — maintien (année {abattement.Annee}) : base de {Nom(l.Collectivite)} retenue = arrondi({l.Base} × (1 − {Montants.Pct(plan.QuotePart)} × {abattement.Numerateur}/{abattement.Denominateur})) ; la TEOM n'est jamais abattue"),
                    l.Base, plan.QuotePart, baseRetenue, EvaluationDispositifsTaxeFonciere.RefMaintien, CodesTrace.TfMaintienBase));
            }

            var cotisation = Montants.Euro(baseRetenue * l.TauxPourcent / 100m);
            cotisations[l.Collectivite] = cotisation;
            Ajouter(
                CodeCotisation(l.Collectivite),
                Texte($"Taxe foncière — {Nom(l.Collectivite)} : cotisation = base {baseRetenue} × taux {l.TauxPourcent} %, arrondie à l'euro"),
                baseRetenue, l.TauxPourcent / 100m, cotisation, l.CotisationAvis, RefCotisation);
        }

        decimal? cotisationTeom = null;
        var teom = avis.Teom is { TauxPourcent: not null } ? avis.Teom : null;
        if (teom is not null)
        {
            var taux = teom.TauxPourcent!.Value;
            Ajouter(
                CodesTrace.TfBaseTeom, Texte($"Taxe foncière — base de la TEOM = revenu net de l'art. 1388 : {avis.RevenuNet1388}"), avis.RevenuNet1388, 0m, avis.RevenuNet1388, teom.BaseAvis, RefBaseTeom);
            var part = teom.PartIncitative ?? 0m;
            cotisationTeom = Montants.Euro(avis.RevenuNet1388 * taux / 100m) + part;
            Ajouter(
                CodesTrace.TfCotisationTeom,
                Texte($"Taxe foncière — TEOM : arrondi(base {avis.RevenuNet1388} × taux {taux} %) + part incitative saisie {part}"),
                avis.RevenuNet1388, taux / 100m, cotisationTeom.Value, teom.CotisationAvis, RefCotisationTeom);
        }

        decimal Somme(params CollectiviteTaxeFonciere[] c) => c.Where(cotisations.ContainsKey).Sum(x => cotisations[x]);
        bool Presente(params CollectiviteTaxeFonciere[] c) => c.Any(cotisations.ContainsKey);
        var fraisAvis = avis.FraisAvis;
        var teomRef = teom is { CinqPremieresAnnees: true }
            ? "CGI art. 1641, I-A, h et II, 1re phrase (TEOM entière, part fixe comprise, cinq premières années de la part incitative : 3 %) ; " + RefArrondi + " ; V132"
            : "CGI art. 1641, I-B, 1, d et II, 2e phrase (TEOM : 8 %) ; " + RefArrondi + " ; V132";
        var categories = new[]
        {
            new CategorieFraisTaxeFonciere(
                CodesTrace.TfFraisTfpbGemapi, "commune, EPCI et GEMAPI",
                "CGI art. 1641, I-A, al. 1, a et g, et II, 1re phrase (3 %) ; " + RefArrondi + " ; V132", parametres.Tfpb,
                Somme(CollectiviteTaxeFonciere.Commune, CollectiviteTaxeFonciere.EpciFiscalitePropre, CollectiviteTaxeFonciere.Gemapi),
                Presente(CollectiviteTaxeFonciere.Commune, CollectiviteTaxeFonciere.EpciFiscalitePropre, CollectiviteTaxeFonciere.Gemapi), fraisAvis?.TfpbEtGemapi,
                [CollectiviteTaxeFonciere.Commune, CollectiviteTaxeFonciere.EpciFiscalitePropre, CollectiviteTaxeFonciere.Gemapi]),
            new CategorieFraisTaxeFonciere(
                CodesTrace.TfFraisSyndicatsTaxeIdf, "syndicats et taxe additionnelle d'Île-de-France",
                "CGI art. 1641, I-B, 2 et II, 2e phrase (8 %) ; " + RefArrondi + " ; V132", parametres.Syndicats,
                Somme(CollectiviteTaxeFonciere.Syndicat, CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance),
                Presente(CollectiviteTaxeFonciere.Syndicat, CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance), fraisAvis?.SyndicatsEtTaxeIdf,
                [CollectiviteTaxeFonciere.Syndicat, CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance]),
            new CategorieFraisTaxeFonciere(
                CodesTrace.TfFraisTse, "taxe spéciale d'équipement",
                "CGI art. 1641, I-B, 1 et 2, et II (9 %) ; " + RefArrondi + " ; V132", parametres.Tse,
                Somme(CollectiviteTaxeFonciere.Tse), Presente(CollectiviteTaxeFonciere.Tse), fraisAvis?.Tse, [CollectiviteTaxeFonciere.Tse]),
            new CategorieFraisTaxeFonciere(
                CodesTrace.TfFraisTeom, "TEOM", teomRef, teom is { CinqPremieresAnnees: true } ? parametres.TeomPartIncitative : parametres.Teom,
                cotisationTeom ?? 0m, cotisationTeom.HasValue, fraisAvis?.Teom, []),
        };

        var frais = new List<decimal>();
        var fraisParCode = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var fraisAlternatifs = new List<decimal>();
        foreach (var c in categories)
        {
            if (!c.Presente && c.Avis is null)
            {
                continue;
            }

            var f = Montants.Euro(c.Somme * c.Taux.Total.Valeur);
            frais.Add(f);
            fraisParCode[c.Code] = f;
            Ajouter(
                c.Code, Texte($"Taxe foncière — frais de gestion ({c.Nom}) : arrondi({c.Somme} × {Montants.Pct(c.Taux.Total.Valeur)})"), c.Somme, c.Taux.Total.Valeur, f, c.Avis, c.Reference);
            if (c.Presente)
            {
                var alternatif = FraisAlternatifs(c.Somme, c.Taux);
                fraisAlternatifs.Add(alternatif);
                trace.Add(new LigneTrace(
                    Texte($"Taxe foncière — lecture alternative de V132 (information seulement) : frais ({c.Nom}) = arrondi({c.Somme} × {Montants.Pct(c.Taux.Degrevement.Valeur)}) + arrondi({c.Somme} × {Montants.Pct(c.Taux.Assiette.Valeur)})"),
                    c.Somme, c.Taux.Total.Valeur, alternatif, c.Reference, CodesTrace.TfFraisAlternatif));
            }
        }

        var totalCotisations = cotisations.Values.Sum() + (cotisationTeom ?? 0m);
        var totalFrais = frais.Sum();
        var avant = plan is null ? 0m : Calculer(avis, parametres).Total;
        var apres = plan is null
            ? null
            : AppliquerDispositifs(
                plan, categories.Where(c => c.Membres.Length > 0 && c.Presente).ToList(), cotisations, fraisParCode, dispositifs!.Degrevement1391B.Valeur, avant - (totalCotisations + totalFrais), lignes, trace);
        var exoneration = apres?.Exoneration ?? 0m;
        var degrevement = apres?.Degrevement ?? 0m;
        var total = totalCotisations + totalFrais - exoneration - degrevement;
        Ajouter(
            CodesTrace.TfTotal,
            exoneration == 0m && degrevement == 0m
                ? Texte($"Taxe foncière — total de l'avis : cotisations {totalCotisations} + frais {totalFrais}")
                : Texte($"Taxe foncière — total de l'avis après dispositifs : cotisations {totalCotisations} + frais {totalFrais} − exonération {exoneration} − dégrèvement {degrevement}"),
            totalCotisations, 0m, total, avis.TotalAvis,
            "Somme des cotisations arrondies (CGI art. 1657, 1, al. 4) et des frais arrondis (CGI art. 1641) ; V132");

        var seuil = parametres.SeuilMiseEnRecouvrement.Valeur;
        var nonMis = total < seuil;
        var aPayer = nonMis ? 0m : total;
        trace.Add(new LigneTrace(
            nonMis
                ? Texte($"Taxe foncière — total {total} inférieur à {seuil} € : non mis en recouvrement (art. 1657, 2), montant à payer 0 €")
                : Texte($"Taxe foncière — total {total} au moins égal à {seuil} € : mis en recouvrement (art. 1657, 2)"),
            total, 0m, aPayer, RefSeuil, CodesTrace.TfSeuil));
        Ajouter(CodesTrace.TfAPayer, Texte($"Taxe foncière — montant à payer : {aPayer}"), total, 0m, aPayer, avis.MontantAPayerAvis, RefSeuil);

        var comparees = lignes.Where(l => l.Ecart.HasValue).ToList();
        var fraisAlt = fraisAlternatifs.Sum();
        var exonerationAlt = apres?.ExonerationAlternative ?? 0m;
        var degrevementAlt = apres?.DegrevementAlternatif ?? 0m;
        var totalAlternatif = totalCotisations + fraisAlt - exonerationAlt - degrevementAlt;
        if (plan is not null && (exoneration != 0m || degrevement != 0m || exonerationAlt != 0m || degrevementAlt != 0m))
        {
            trace.Add(new LigneTrace(
                Texte($"Taxe foncière — lecture alternative de V132 (information seulement) : total = cotisations {totalCotisations} + frais {fraisAlt} − exonération {exonerationAlt} − dégrèvement {degrevementAlt}, entièrement selon cette lecture (D52)"),
                totalCotisations, 0m, totalAlternatif, "V132, D52 ; CGI art. 1641, 1391, 1391 B", CodesTrace.TfTotalAlternatif));
        }

        if (plan is null)
        {
            avant = total;
        }
        else
        {
            trace.Add(new LigneTrace(Texte($"Taxe foncière — total de l'avis avant dispositifs personnels : {avant}"), avant, 0m, avant, "Recalcul sans situation (J25)", CodesTrace.TfTotalAvantDispositifs));
        }

        return new ResultatTaxeFonciere(
            lignes, totalCotisations, totalFrais, total, aPayer, nonMis, fraisAlt, totalAlternatif,
            comparees.Sum(l => Math.Abs(l.Ecart!.Value)), comparees.Count == 0 ? null : comparees.All(l => l.Conforme == true), trace)
        {
            Dispositifs = apres?.Statuts ?? [],
            Mentions = Mentions(plan, apres, situation, dispositifs),
            TotalAvantDispositifs = avant,
            Exoneration = exoneration,
            Degrevement = degrevement,
        };
    }

    private static decimal FraisAlternatifs(decimal somme, TauxFraisTaxeFonciere taux)
        => Montants.Euro(somme * taux.Degrevement.Valeur) + Montants.Euro(somme * taux.Assiette.Valeur);

    private sealed record EffetDispositifsTaxeFonciere(
        decimal Exoneration, decimal Degrevement, decimal ExonerationAlternative, decimal DegrevementAlternatif, decimal CotisationRestante, IReadOnlyList<StatutDispositifTaxeFonciere> Statuts);

    private static EffetDispositifsTaxeFonciere AppliquerDispositifs(
        PlanDispositifsTaxeFonciere plan, List<CategorieFraisTaxeFonciere> categories, Dictionary<CollectiviteTaxeFonciere, decimal> cotisations, Dictionary<string, decimal> fraisParCode,
        decimal degrevementMaximal, decimal reductionMaintien, List<LigneControleTaxeFonciere> lignes, List<LigneTrace> trace)
    {
        var qp = plan.QuotePart;
        decimal exoCotisations = 0m;
        decimal exoFrais = 0m;
        decimal restanteTotale = 0m;
        decimal exoFraisAlt = 0m;
        decimal restanteTotaleAlt = 0m;
        foreach (var c in categories)
        {
            var restante = c.Somme;
            var fraisRestants = fraisParCode[c.Code];
            if (plan.Exoneration is not null)
            {
                restante = c.Membres.Where(cotisations.ContainsKey).Sum(m => Montants.Euro(cotisations[m] * (1m - qp)));
                fraisRestants = Montants.Euro(restante * c.Taux.Total.Valeur);
            }

            exoCotisations += c.Somme - restante;
            exoFrais += fraisParCode[c.Code] - fraisRestants;
            restanteTotale += restante + fraisRestants;
            exoFraisAlt += FraisAlternatifs(c.Somme, c.Taux) - FraisAlternatifs(restante, c.Taux);
            restanteTotaleAlt += restante + FraisAlternatifs(restante, c.Taux);
        }

        var exoneration = exoCotisations + exoFrais;
        var degrevement = plan.Degrevement1391B ? Math.Min(degrevementMaximal, restanteTotale) : 0m;
        var exonerationAlt = exoCotisations + exoFraisAlt;
        var degrevementAlt = plan.Degrevement1391B ? Math.Min(degrevementMaximal, restanteTotaleAlt) : 0m;

        var statuts = new List<StatutDispositifTaxeFonciere>();
        foreach (var s in plan.Statuts)
        {
            var montant = 0m;
            if (s.Applique && plan.Exoneration is { } e && e.CodeStatut == s.Code)
            {
                montant = exoneration;
            }
            else if (s.Applique && s.Code == CodesTrace.TfDispositif1391B)
            {
                montant = degrevement;
            }
            else if (s.Applique && plan.Abattement is not null && s.Code == CodesTrace.TfDispositifMaintien)
            {
                montant = reductionMaintien;
            }

            var st = s with { Montant = montant };
            statuts.Add(st);
            trace.Add(new LigneTrace(Texte($"Taxe foncière — {st.Libelle} : {st.Detail}"), 0m, plan.QuotePart, montant, st.Reference, st.Code));
        }

        if (exoneration != 0m)
        {
            var e = plan.Exoneration!;
            lignes.Add(new LigneControleTaxeFonciere(CodesTrace.TfExoneration, e.Libelle, -exoneration, null, null, null, e.Reference));
            trace.Add(new LigneTrace(
                Texte($"Taxe foncière — {e.Libelle} : cotisations exonérées {exoCotisations} + frais afférents {exoFrais} (quote-part {Montants.Pct(qp)} ; TEOM exclue)"), restanteTotale + exoneration, qp, -exoneration, e.Reference, CodesTrace.TfExoneration));
        }

        if (degrevement != 0m)
        {
            lignes.Add(new LigneControleTaxeFonciere(CodesTrace.TfDegrevement, "Dégrèvement (art. 1391 B)", -degrevement, null, null, null, EvaluationDispositifsTaxeFonciere.Ref1391B));
            trace.Add(new LigneTrace(
                Texte($"Taxe foncière — Dégrèvement (art. 1391 B) : 100 € entiers limités à la cotisation restante frais compris {restanteTotale} (aucune quote-part, V142) ; en pratique, la condition de revenu est appréciée d'abord d'après les revenus {plan.Date.Year - 2}, puis régularisée d'après les revenus {plan.Date.Year - 1} (BOI-IF-TFB-10-55-40 § 90)"),
                restanteTotale, 0m, -degrevement, EvaluationDispositifsTaxeFonciere.Ref1391B, CodesTrace.TfDegrevement));
        }

        return new EffetDispositifsTaxeFonciere(exoneration, degrevement, exonerationAlt, degrevementAlt, restanteTotale - degrevement, statuts);
    }

    private static List<MentionTaxeFonciere> Mentions(PlanDispositifsTaxeFonciere? plan, EffetDispositifsTaxeFonciere? effet, SituationTaxeFonciere? situation, ParametresDispositifsTaxeFonciere? parametres)
    {
        var mentions = new List<MentionTaxeFonciere>();
        if (plan is null || effet is null || situation is null || parametres is null)
        {
            return mentions;
        }

        if (plan.Abattement is not null && effet.Degrevement > 0m)
        {
            mentions.Add(new MentionTaxeFonciere(
                CodesTrace.TfMentionMaintien1391B, "dans ce cas, ce dégrèvement n'est pas accordé d'office (BOI-IF-TFB-10-55-30 § 70) : l'avis peut ne pas le comporter"));
        }

        if (situation.Rfr is { } rfr && situation.Parts is { } parts && rfr <= SeuilsRevenuTaxeFonciere.DeuxiemeSeuil(parts, parametres) && effet.CotisationRestante > 0m)
        {
            mentions.Add(new MentionTaxeFonciere(CodesTrace.TfMention1391BTer, "un plafonnement en fonction du revenu peut s'appliquer ; il n'est pas calculé"));
        }

        return mentions;
    }

    private static string CodeCotisation(CollectiviteTaxeFonciere c) => c switch
    {
        CollectiviteTaxeFonciere.Commune => CodesTrace.TfCotisationCommune,
        CollectiviteTaxeFonciere.EpciFiscalitePropre => CodesTrace.TfCotisationEpci,
        CollectiviteTaxeFonciere.Syndicat => CodesTrace.TfCotisationSyndicat,
        CollectiviteTaxeFonciere.Tse => CodesTrace.TfCotisationTse,
        CollectiviteTaxeFonciere.Gemapi => CodesTrace.TfCotisationGemapi,
        CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance => CodesTrace.TfCotisationTaxeIdf,
        _ => throw new ArgumentException("Collectivité inconnue."),
    };

    private static string Nom(CollectiviteTaxeFonciere c) => c switch
    {
        CollectiviteTaxeFonciere.Commune => "la commune",
        CollectiviteTaxeFonciere.EpciFiscalitePropre => "l'EPCI à fiscalité propre",
        CollectiviteTaxeFonciere.Syndicat => "le syndicat",
        CollectiviteTaxeFonciere.Tse => "la TSE",
        CollectiviteTaxeFonciere.Gemapi => "la GEMAPI",
        CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance => "la taxe additionnelle d'Île-de-France",
        _ => throw new ArgumentException("Collectivité inconnue."),
    };

    private static void Valider(AvisTaxeFonciere avis)
    {
        ArgumentNullException.ThrowIfNull(avis.Collectivites, nameof(avis));
        Entier(avis.RevenuNet1388, "Le revenu net de l'article 1388");
        var vues = new HashSet<CollectiviteTaxeFonciere>();
        foreach (var l in avis.Collectivites)
        {
            ArgumentNullException.ThrowIfNull(l, nameof(avis));
            var nom = Nom(l.Collectivite);
            if (!vues.Add(l.Collectivite))
            {
                throw new ArgumentException($"{Majuscule(nom)} est saisie en double.");
            }

            Entier(l.Base, $"La base de {nom}");
            if (l.Base > avis.RevenuNet1388)
            {
                throw new ArgumentException($"La base de {nom} ne peut pas dépasser le revenu net de l'article 1388.");
            }

            Taux(l.TauxPourcent, $"Le taux de {nom}");
            MontantAvis(l.CotisationAvis);
        }

        var teom = avis.Teom;
        if (teom is not null)
        {
            if (teom.TauxPourcent is null)
            {
                if (teom.PartIncitative is not null || teom.CinqPremieresAnnees || teom.BaseAvis is not null || teom.CotisationAvis is not null)
                {
                    throw new ArgumentException("Une information de TEOM est saisie sans taux de TEOM.");
                }
            }
            else
            {
                Taux(teom.TauxPourcent.Value, "Le taux de la TEOM");
                if (teom.PartIncitative is { } part)
                {
                    Entier(part, "La part incitative");
                }

                MontantAvis(teom.BaseAvis);
                MontantAvis(teom.CotisationAvis);
            }
        }

        MontantAvis(avis.FraisAvis?.TfpbEtGemapi);
        MontantAvis(avis.FraisAvis?.SyndicatsEtTaxeIdf);
        MontantAvis(avis.FraisAvis?.Tse);
        MontantAvis(avis.FraisAvis?.Teom);
        MontantAvis(avis.TotalAvis);
        MontantAvis(avis.MontantAPayerAvis);

        if (avis.Collectivites.Count == 0 && teom?.TauxPourcent is null)
        {
            throw new ArgumentException("L'avis doit comporter au moins une taxe (collectivité ou TEOM).");
        }
    }

    private static string Majuscule(string texte) => char.ToUpperInvariant(texte[0]) + texte[1..];

    private static void Entier(decimal valeur, string sujet)
    {
        var feminin = sujet.StartsWith("La ", StringComparison.Ordinal);
        if (valeur < 0m)
        {
            throw new ArgumentException($"{sujet} doit être {(feminin ? "positive ou nulle" : "positif ou nul")}.");
        }

        if (valeur != decimal.Truncate(valeur))
        {
            throw new ArgumentException($"{sujet} doit être un nombre entier d'euros.");
        }
    }

    private static void Taux(decimal tauxPourcent, string sujet)
    {
        if (tauxPourcent < 0m || tauxPourcent > 100m)
        {
            throw new ArgumentException($"{sujet} doit être compris entre 0 et 100 %.");
        }
    }

    private static void MontantAvis(decimal? valeur)
    {
        if (valeur is { } v)
        {
            Entier(v, "Le montant lu sur l'avis");
        }
    }
}

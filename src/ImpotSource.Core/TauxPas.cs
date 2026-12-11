using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>
/// Taux de prélèvement à la source du foyer (CGI art. 204 H I) : A, B, C, D, E, F et taux en pourcentage (une décimale).
/// </summary>
/// <param name="ImpotA">A : impôt après décote, avant réductions et crédits, hors PFU, CEHR et CDHR ; 0 si A est strictement inférieur au seuil de mise en recouvrement.</param>
/// <param name="RevenusPasB">B : revenus du champ du PAS (salaires nets, pensions nettes, revenus fonciers nets positifs).</param>
/// <param name="RevenusTotauxC">C : total des revenus imposables avant déficits globaux, CSG déductible, charges et abattements.</param>
/// <param name="CreditD">D : crédit d'impôt égal à l'impôt étranger (0 en v1).</param>
/// <param name="NumerateurE">E = A × B / C − D, arrondi à l'euro.</param>
/// <param name="DenominateurF">F : salaires et pensions déclarés, revenus fonciers nets positifs.</param>
/// <param name="Taux">Taux en pourcentage, une décimale (9,8 pour 9,8 %) ; 0 si taux nul de l'art. 204 H II.</param>
/// <param name="ImpotNonMisEnRecouvrement">A (impôt du barème après décote) strictement inférieur au seuil de mise en recouvrement : A ramené à 0 (D22).</param>
/// <param name="TauxNul204HII">Taux nul de l'art. 204 H II appliqué.</param>
public sealed record ResultatTauxPas(
    decimal ImpotA, decimal RevenusPasB, decimal RevenusTotauxC, decimal CreditD, decimal NumerateurE, decimal DenominateurF, decimal Taux,
    bool ImpotNonMisEnRecouvrement, bool TauxNul204HII, IReadOnlyList<LigneTrace> Trace);

/// <summary>Taux individualisés des conjoints (CGI art. 204 M), en pourcentage.</summary>
/// <param name="ConjointRevenusFaibles">1 ou 2 : déclarant aux revenus personnels les plus faibles (le déclarant 2 en cas d'égalité).</param>
/// <param name="Foyer">Taux de foyer.</param>
/// <param name="ConjointFaible">Calcul du taux du conjoint aux revenus personnels les plus faibles (A, B, C, E, F propres) ; tous les montants sont nuls, trace vide, si les taux individualisés sont nuls.</param>
public sealed record ResultatTauxIndividualise(
    decimal TauxDeclarant1, decimal TauxDeclarant2, int ConjointRevenusFaibles, ResultatTauxPas Foyer, ResultatTauxPas ConjointFaible,
    IReadOnlyList<LigneTrace> Trace);

/// <summary>Taux par défaut (non personnalisé) d'une base mensuelle, en pourcentage.</summary>
public sealed record ResultatTauxNeutre(decimal Taux, decimal BaseMensuelle, ZoneGrille Zone, DateOnly GrilleApplicableDepuis, IReadOnlyList<LigneTrace> Trace);

/// <summary>Taux de prélèvement à la source : taux de foyer (204 H), taux individualisés (204 M), taux par défaut (204 H III). Fonctions pures.</summary>
public static class TauxPas
{
    private const string ReferenceFormule =
        "CGI art. 204 H I (LEGIARTI000054373568) ; fiche de calcul du taux du simulateur officiel "
        + "(https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php), consultée le 2026-11-28 ; D21";

    private const string ReferenceIndividualise = "CGI art. 204 M (LEGIARTI000048806572, en vigueur depuis le 2025-09-01) ; simulateur officiel, cas V80, V80b, ENF, I3, I4, MIX ; D21";

    private const string ReferenceNeutre = "CGI art. 204 H III (LEGIARTI000054373568), loi de finances 2026 n° 2026-103 art. 4 ; grilles de taux par défaut ; D21";

    /// <summary>Arrondit un taux en pourcentage à la décimale la plus proche, la fraction égale à 0,50 comptée pour un (CGI art. 204 H I-3).</summary>
    public static decimal ArrondirTaux(decimal tauxPourcent, ParametresPas parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        return Math.Round(tauxPourcent, (int)parametres.ArrondiTauxDecimales.Valeur, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Taux de foyer : A = impôt après décote avant réductions et crédits (hors PFU, CEHR, CDHR), 0 si A lui-même est strictement inférieur au seuil de mise en recouvrement
    /// (V79, D22) ; B = salaires nets + pensions nettes + revenus fonciers nets positifs ; C = B + revenus de capitaux et plus-values soumis au barème (avant CSG déductible, charges
    /// et 157 bis : V78, V78b) ; E = arrondi(A × B / C) (D = 0) ; F = salaires et pensions déclarés + revenus fonciers nets positifs (V77) ; taux = arrondi(E / F × 100).
    /// Taux nul de l'art. 204 H II : indicateur saisi et revenu fiscal de référence strictement inférieur au seuil par part (NON SOURCÉ, V85).
    /// </summary>
    /// <exception cref="ArgumentException">Paramètres du PAS absents de <paramref name="parametres"/>.</exception>
    public static ResultatTauxPas CalculerFoyer(ResultatImpotFoyer resultatImpot, Foyer foyer, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(resultatImpot);
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        var pas = Pas(parametres);
        var revenus = Revenus(resultatImpot, foyer);
        var seuil = parametres.ReductionsCredits.SeuilRecouvrement;
        // D22 (simulateur officiel, campagne J8, cas B35, V69, D3a, D3b) : le seuil s'apprécie sur A lui-même (impôt du barème après décote), non sur l'impôt avant crédits.
        var nonRecouvre = resultatImpot.Impot.ImpotApresDecote < seuil.Valeur;
        var impotA = nonRecouvre ? 0m : resultatImpot.Impot.ImpotApresDecote;
        var trace = new List<LigneTrace>();
        if (nonRecouvre)
        {
            trace.Add(new LigneTrace(
                "Taux PAS — A (impôt du barème après décote) inférieur au seuil de mise en recouvrement : A ramené à 0", resultatImpot.Impot.ImpotApresDecote, 0m, 0m,
                seuil.Source.Reference + " ; " + ReferenceFormule + " ; simulateur officiel, campagne J8, cas B35, V69, D3a, D3b ; D22",
                CodesTrace.PasSeuilRecouvrement));
        }

        var parts = resultatImpot.Impot.QuotientFamilial.NombreParts;
        var seuilNul = pas.SeuilTauxNulParPart.Valeur * parts;
        var tauxNul = foyer.PrelevementSource.ImpotNulDeuxDernieresAnnees && resultatImpot.RfrRetenu < seuilNul;
        var resultat = Formule("Taux PAS — ", impotA, revenus.B, revenus.C, revenus.F, nonRecouvre, tauxNul, pas, trace);
        if (tauxNul)
        {
            resultat.Trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Taux PAS — Taux nul : impôt nul les deux dernières années (saisi) et revenu fiscal de référence inférieur à {pas.SeuilTauxNulParPart.Valeur:0} € × {parts:0.##} parts"),
                resultatImpot.RfrRetenu, 0m, 0m, pas.SeuilTauxNulParPart.Source.Reference, CodesTrace.PasTauxNul));
        }

        return resultat.Resultat();
    }

    /// <summary>
    /// Taux individualisés (CGI art. 204 M, couples seulement). Le conjoint aux revenus personnels les plus faibles (revenus propres nets ; déclarant 2 en cas d'égalité)
    /// a pour base ses revenus propres + la moitié des revenus communs (capitaux, plus-values, fonciers), moins la moitié des charges et de l'abattement 157 bis
    /// (NON SOURCÉ), la moitié des parts du foyer, la décote de la personne seule ; A, B, C, E, F propres ; F inclut la moitié des revenus fonciers nets positifs.
    /// L'autre conjoint : (E du foyer − taux du conjoint faible × F propre du conjoint faible − taux de foyer × revenus communs soumis au PAS) / F propre, les taux étant ceux
    /// ARRONDIS à la décimale (simulateur officiel, campagne J8, cas T02, D2d, D2e ; D22). Si les revenus propres nets des deux conjoints sont égaux, les deux ont le taux du foyer
    /// (cas I5, T29, D2a, D2c, D2f ; égalité appréciée sur les revenus nets : NON SOURCÉ).
    /// Si l'impôt du foyer n'est pas mis en recouvrement ou si le taux nul s'applique, les deux taux sont nuls (NON SOURCÉ).
    /// </summary>
    /// <exception cref="ArgumentException">Foyer hors couple, ou paramètres du PAS absents.</exception>
    public static ResultatTauxIndividualise CalculerIndividualise(ResultatImpotFoyer resultatImpot, Foyer foyer, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(resultatImpot);
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        if (foyer.Situation.Situation != SituationFamiliale.Marie || foyer.Declarant2 is null)
        {
            throw new ArgumentException("Le taux individualisé (art. 204 M) est réservé aux couples mariés ou pacsés.", nameof(foyer));
        }

        var pas = Pas(parametres);
        var tauxFoyer = CalculerFoyer(resultatImpot, foyer, parametres);
        var revenus = Revenus(resultatImpot, foyer);
        var propres = Propres(foyer, parametres.RevenuImposable);
        var faible = propres[0].Net < propres[1].Net ? 0 : 1;
        var fort = 1 - faible;
        var trace = new List<LigneTrace>
        {
            // Base = revenus propres nets du conjoint faible ; Montant = numéro (1 ou 2) du déclarant concerné.
            new(
                string.Create(CultureInfo.InvariantCulture, $"Taux individualisé — Conjoint aux revenus propres les plus faibles : déclarant {faible + 1}"),
                propres[faible].Net, 0m, faible + 1, ReferenceIndividualise, CodesTrace.PasIndividualiseConjointFaible),
        };

        decimal tauxFaible;
        decimal tauxFort;
        ResultatTauxPas detail;
        if (tauxFoyer.ImpotNonMisEnRecouvrement || tauxFoyer.TauxNul204HII)
        {
            tauxFaible = 0m;
            tauxFort = 0m;
            // Détail du conjoint faible : aucun calcul n'est fait, tous les montants sont nuls (trace vide).
            detail = new ResultatTauxPas(0m, 0m, 0m, 0m, 0m, 0m, 0m, tauxFoyer.ImpotNonMisEnRecouvrement, tauxFoyer.TauxNul204HII, Array.Empty<LigneTrace>());
            trace.Add(new LigneTrace(
                "Taux individualisé — Impôt du foyer non recouvré ou taux nul (204 H II) : taux individualisés nuls (NON SOURCÉ)", tauxFoyer.NumerateurE, 0m, 0m, ReferenceIndividualise,
                CodesTrace.PasIndividualiseNuls));
        }
        else
        {
            // Location meublée (D42 R8, V99) : le résultat de chaque déclarant est un revenu propre (L04, L07) ; celui des personnes à charge reste commun, par moitié.
            var lmnpFaible = revenus.LmnpDeclarants[faible];
            var lmnpFort = revenus.LmnpDeclarants[fort];
            var lmnpCommun = revenus.Lmnp - lmnpFaible - lmnpFort;
            var communsSignes = revenus.RcmEtPlusValues + revenus.FoncierNet + lmnpCommun;
            var rev = resultatImpot.RevenuImposable;
            // Revenus des personnes à charge ou rattachées (art. 196, 196 A bis, 196 B) : revenus communs retenus pour la moitié de leur montant (CGI 204 M, 2 et 3 ;
            // BOI-IR-PAS-20-20-20-20250507 § 60) ; l'abattement de 196 B se partage de même. Moitié sans arrondi intermédiaire (arrondi d'une moitié impaire non établi).
            var pac = RevenusPersonnesACharge(foyer, parametres.RevenuImposable);
            var base2 = propres[faible].Net + lmnpFaible + (communsSignes + pac.Net - rev.TotalCharges - rev.AbattementSpecial - rev.AbattementRattachement) / 2m;
            var revenuImposable2 = Math.Max(0m, Montants.Euro(base2));
            var parts2 = Parts.Moitie(resultatImpot.Impot.QuotientFamilial.Parts);
            var impot2 = ImpotBrut.CalculerPourParts(revenuImposable2, parts2, new SituationFoyer(SituationFamiliale.Celibataire), parametres.Impot);
            var b2 = Math.Max(0m, propres[faible].SalairesNets) + propres[faible].PensionsNettes + (revenus.FoncierPositif + pac.Net) / 2m + lmnpFaible + lmnpCommun / 2m;
            var c2 = Math.Max(0m, propres[faible].SalairesNets) + propres[faible].PensionsNettes + (revenus.RcmEtPlusValues + revenus.FoncierPositif + lmnpCommun + pac.Net) / 2m + lmnpFaible;
            var f2 = propres[faible].Brut + (revenus.FoncierPositif + pac.Brut) / 2m + lmnpFaible + lmnpCommun / 2m;
            trace.Add(new LigneTrace(
                "Taux individualisé — Revenu imposable du conjoint faible (revenus propres + moitié des communs − moitié des charges et de l'abattement 157 bis"
                + (pac.Net > 0m || rev.AbattementRattachement > 0m ? ", dont moitié des revenus des personnes à charge ou rattachées et de l'abattement 196 B" : string.Empty) + ", arrondi)", base2, 0m,
                revenuImposable2, ReferenceIndividualise, CodesTrace.PasIndividualiseRevenuImposable));
            trace.AddRange(impot2.Trace.Select(l => l with
            {
                Libelle = "Taux individualisé — Conjoint faible : " + l.Libelle,
                Code = string.IsNullOrEmpty(l.Code) ? CodesTrace.PasIndividualiseImpotConjoint : l.Code,
            }));
            // Règle constatée au simulateur officiel (revenus 2024 et 2025, cas TA, TB, TA25 ; aucun texte, V226) : l'impôt du conjoint faible inférieur au seuil de mise en recouvrement
            // est ramené à 0 avant le calcul de son taux.
            var seuilConjoint = parametres.ReductionsCredits.SeuilRecouvrement;
            var conjointNonRecouvre = impot2.ImpotApresDecote < seuilConjoint.Valeur;
            if (conjointNonRecouvre && impot2.ImpotApresDecote > 0m)
            {
                trace.Add(new LigneTrace(
                    "Taux individualisé — Conjoint faible : A (impôt après décote) inférieur au seuil de mise en recouvrement : A ramené à 0 (constat du simulateur officiel, sans texte : V226)",
                    impot2.ImpotApresDecote, 0m, 0m, seuilConjoint.Source.Reference + " ; " + ReferenceIndividualise, CodesTrace.PasSeuilRecouvrement));
            }

            var calcul = Formule("Taux individualisé — Conjoint faible : ", conjointNonRecouvre ? 0m : impot2.ImpotApresDecote, b2, c2, f2, conjointNonRecouvre, false, pas, new List<LigneTrace>());
            detail = calcul.Resultat();
            trace.AddRange(detail.Trace.Select(l => l with { Code = CodeConjointFaible(l.Code) }));
            tauxFaible = detail.Taux;
            if (propres[0].Net == propres[1].Net)
            {
                // Revenus propres nets égaux : les deux conjoints ont le taux du foyer (simulateur officiel, campagne J8, cas I5, T29, D2a, D2c, D2f ; D22).
                // Égalité appréciée sur les revenus nets : NON SOURCÉ (nets = déclarés dans tous les golden).
                tauxFaible = tauxFoyer.Taux;
                tauxFort = tauxFoyer.Taux;
                trace.Add(new LigneTrace(
                    "Taux individualisé — Revenus propres nets égaux : taux du foyer pour les deux conjoints", propres[faible].Net, 0m, tauxFoyer.Taux,
                    ReferenceIndividualise + " ; simulateur officiel, campagne J8, cas I5, T29, D2a, D2c, D2f ; D22", CodesTrace.PasIndividualiseRevenusEgaux));
            }
            else
            {
                var fCommuns = Math.Max(0m, tauxFoyer.DenominateurF - propres[fort].Brut - lmnpFort - propres[faible].Brut - lmnpFaible);
                // Taux ARRONDIS (à la décimale) du conjoint faible et du foyer dans la déduction (simulateur officiel, campagne J8, cas T02 : 7,84 -> 7,8 ; D2d, D2e ; D22).
                var reste = tauxFoyer.NumerateurE - detail.Taux / 100m * (propres[faible].Brut + lmnpFaible) - tauxFoyer.Taux / 100m * fCommuns;
                tauxFort = propres[fort].Brut + lmnpFort > 0m ? ArrondirTaux(Math.Max(0m, reste) / (propres[fort].Brut + lmnpFort) * 100m, pas) : 0m;
            }
        }

        var taux1 = faible == 0 ? tauxFaible : tauxFort;
        var taux2 = faible == 1 ? tauxFaible : tauxFort;
        trace.Add(new LigneTrace(
            "Taux individualisé — Taux du déclarant 1", tauxFoyer.NumerateurE, 0m, taux1, ReferenceIndividualise, CodesTrace.PasIndividualiseTaux1));
        trace.Add(new LigneTrace(
            "Taux individualisé — Taux du déclarant 2", tauxFoyer.NumerateurE, 0m, taux2, ReferenceIndividualise, CodesTrace.PasIndividualiseTaux2));
        return new ResultatTauxIndividualise(taux1, taux2, faible + 1, tauxFoyer, detail, trace);
    }

    /// <summary>
    /// Taux par défaut (non personnalisé) : ligne de la grille de la zone dont la borne est inférieure ou égale à la base mensuelle ; 0 % sous la première borne.
    /// La grille est celle dont la date d'application est la plus récente à la date du premier jour du mois de versement (année et mois en paramètres, aucune horloge).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Base négative, mois hors de 1 à 12, zone inconnue, ou mois antérieur à la première grille.</exception>
    public static ResultatTauxNeutre TauxNeutre(decimal baseMensuelle, ZoneGrille zone, int annee, int mois, ParametresPas parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        if (baseMensuelle < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(baseMensuelle), baseMensuelle, "La base mensuelle ne peut pas être négative.");
        }

        if (!Enum.IsDefined(zone))
        {
            throw new ArgumentOutOfRangeException(nameof(zone), zone, "Zone inconnue.");
        }

        if (annee < 1 || annee > 9999 || mois < 1 || mois > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(mois), mois, "Mois de versement invalide.");
        }

        var date = new DateOnly(annee, mois, 1);
        var grille = parametres.Grilles.Where(g => g.Zone == zone && g.ApplicableDepuis <= date).OrderByDescending(g => g.ApplicableDepuis).FirstOrDefault()
            ?? throw new ArgumentOutOfRangeException(nameof(mois), mois, string.Create(CultureInfo.InvariantCulture, $"Aucune grille de taux par défaut applicable au {date:yyyy-MM-dd}."));
        var ligne = grille.Lignes.Last(l => l.Borne <= baseMensuelle);
        var taux = ligne.Taux * 100m;
        var trace = new List<LigneTrace>
        {
            new(
                string.Create(CultureInfo.InvariantCulture, $"Taux par défaut — Zone {zone}, grille applicable depuis le {grille.ApplicableDepuis:yyyy-MM-dd} : base mensuelle ≥ {ligne.Borne:0.##} €"),
                baseMensuelle, ligne.Taux, taux, grille.Source.Reference + " ; " + ReferenceNeutre, CodesTrace.PasTauxNeutre),
        };
        return new ResultatTauxNeutre(taux, baseMensuelle, zone, grille.ApplicableDepuis, trace);
    }

    /// <summary>Code stable de la ligne du détail du conjoint faible correspondant à un code du taux de foyer.</summary>
    private static string CodeConjointFaible(string codeFoyer) => codeFoyer switch
    {
        CodesTrace.PasImpotA => CodesTrace.ConjointFaibleImpotA,
        CodesTrace.PasRevenusB => CodesTrace.ConjointFaibleRevenusB,
        CodesTrace.PasRevenusC => CodesTrace.ConjointFaibleRevenusC,
        CodesTrace.PasCreditD => CodesTrace.ConjointFaibleCreditD,
        CodesTrace.PasNumerateurE => CodesTrace.ConjointFaibleNumerateurE,
        CodesTrace.PasDenominateurF => CodesTrace.ConjointFaibleDenominateurF,
        CodesTrace.PasTaux => CodesTrace.ConjointFaibleTaux,
        _ => throw new InvalidOperationException("Code de trace du taux de foyer inconnu pour le détail du conjoint faible : " + codeFoyer),
    };

    private static ParametresPas Pas(ParametresFoyer parametres)
        => parametres.Pas ?? throw new ArgumentException("Les paramètres du prélèvement à la source (J7) sont absents des paramètres du foyer.", nameof(parametres));

    private sealed record RevenusPas(
        decimal B, decimal C, decimal F, decimal FoncierPositif, decimal FoncierNet, decimal RcmEtPlusValues, decimal Lmnp, decimal[] LmnpDeclarants);

    private static RevenusPas Revenus(ResultatImpotFoyer r, Foyer foyer)
    {
        var rev = r.RevenuImposable;
        var foncierNet = rev.Foncier?.RevenuNet ?? 0m;
        var foncierPositif = Math.Max(0m, foncierNet);
        var rcmEtPv = (rev.Rcm?.AuBareme ?? 0m) + (rev.PlusValues?.AuBareme ?? 0m);
        // Location meublée (D42 R8, V99) : base du PAS = résultats positifs par personne moins les déficits antérieurs imputés ; elle entre dans B, C et F comme un revenu foncier.
        var lmnp = rev.Lmnp?.ResultatPas ?? 0m;
        var lmnpDeclarants = new[] { rev.Lmnp?.Personnes[0].ResultatPas ?? 0m, rev.Lmnp?.Personnes[1].ResultatPas ?? 0m };
        var b = Math.Max(0m, rev.SalairesNets) + rev.PensionsNettes + foncierPositif + lmnp;
        var c = b + rcmEtPv;
        var declares = foyer.Declarant1.Salaires + foyer.Declarant1.Pensions
            + (foyer.Declarant2?.Salaires ?? 0m) + (foyer.Declarant2?.Pensions ?? 0m)
            + foyer.PersonnesACharge.Sum(p => p.Salaires + p.Pensions)
            + foyer.RevenusRattaches.Sum(p => p.Revenus.Salaires + p.Revenus.Pensions)
            // Pensions alimentaires perçues (1AO, V210) : dénominateur F pour leur montant net imposable (golden R13 : 24 000 + 6 169).
            + rev.PensionsAlimentairesPercuesNettes;
        return new RevenusPas(b, c, declares + foncierPositif + lmnp, foncierPositif, foncierNet, rcmEtPv, lmnp, lmnpDeclarants);
    }

    /// <summary>Revenus nets (déduction de 10 %, abattement des pensions réparti comme pour les déclarants) et déclarés des personnes à charge et rattachées.</summary>
    private static (decimal Net, decimal Brut) RevenusPersonnesACharge(Foyer foyer, ParametresRevenuImposable parametres)
    {
        var autres = foyer.PersonnesACharge.Select(p => ("Personne à charge", p)).Concat(foyer.RevenusRattaches.Select(r => (r.Nom, r.Revenus))).ToList();
        var individuels = foyer.PersonnesACharge.Concat(foyer.RevenusRattaches.Select(r => r.Revenus)).Prepend(foyer.Declarant2!).Prepend(foyer.Declarant1)
            .Select(p => AbattementPensions.Individuel("Personne", p.PensionsAAbattre, parametres)).ToList();
        var foyerAbattement = AbattementPensions.Foyer(individuels, parametres);
        var coefficient = foyerAbattement.SommeAbattementsIndividuels > 0m ? foyerAbattement.Abattement / foyerAbattement.SommeAbattementsIndividuels : 0m;
        var net = 0m;
        var brut = 0m;
        for (var i = 0; i < autres.Count; i++)
        {
            var (nom, revenus) = autres[i];
            var abattement = individuels[i + 2].Abattement * coefficient;
            net += Math.Max(0m, DeductionSalaires.Calculer(nom, revenus, parametres).SalairesNets) + revenus.PensionsAAbattre - abattement;
            brut += revenus.Salaires + revenus.Pensions + RevenuImposable.NetPensionAlimentaire(revenus, abattement);
        }

        return (net, brut);
    }

    private sealed record RevenusPropres(decimal SalairesNets, decimal PensionsNettes, decimal Brut)
    {
        public decimal Net => Math.Max(0m, SalairesNets) + PensionsNettes;
    }

    /// <summary>
    /// Revenus propres des deux déclarants : salaires nets (déduction de 10 % ou frais réels), pensions nettes (plafond de l'abattement du foyer réparti au prorata
    /// des abattements individuels, NON SOURCÉ), montants déclarés.
    /// </summary>
    private static RevenusPropres[] Propres(Foyer foyer, ParametresRevenuImposable parametres)
    {
        var declarants = new[] { foyer.Declarant1, foyer.Declarant2! };
        var individuels = foyer.PersonnesACharge.Concat(foyer.RevenusRattaches.Select(r => r.Revenus)).Prepend(foyer.Declarant2!).Prepend(foyer.Declarant1)
            .Select(p => AbattementPensions.Individuel("Personne", p.PensionsAAbattre, parametres)).ToList();
        var foyerAbattement = AbattementPensions.Foyer(individuels, parametres);
        var coefficient = foyerAbattement.SommeAbattementsIndividuels > 0m ? foyerAbattement.Abattement / foyerAbattement.SommeAbattementsIndividuels : 0m;
        return declarants
            .Select((d, i) => new RevenusPropres(
                DeductionSalaires.Calculer("Déclarant " + (i + 1).ToString(CultureInfo.InvariantCulture), d, parametres).SalairesNets,
                d.PensionsAAbattre - individuels[i].Abattement * coefficient,
                d.Salaires + d.Pensions + RevenuImposable.NetPensionAlimentaire(d, individuels[i].Abattement * coefficient)))
            .ToArray();
    }

    private sealed record Calcul(
        decimal A, decimal B, decimal C, decimal D, decimal E, decimal F, decimal Taux, bool NonRecouvre, bool TauxNul, List<LigneTrace> Trace)
    {
        public ResultatTauxPas Resultat() => new(A, B, C, D, E, F, Taux, NonRecouvre, TauxNul, Trace);
    }

    /// <summary>E = arrondi(A × B / C − D), taux = arrondi(E / F × 100) ; le taux est nul si <paramref name="tauxNul"/> ; trace de chaque étape.</summary>
    private static Calcul Formule(string prefixe, decimal a, decimal b, decimal c, decimal f, bool nonRecouvre, bool tauxNul, ParametresPas pas, List<LigneTrace> trace)
    {
        const decimal creditD = 0m;
        var ratio = c > 0m ? b / c : 0m;
        var e = c > 0m ? Math.Round(a * b / c - creditD, (int)pas.ArrondiNumerateurDecimales.Valeur, MidpointRounding.AwayFromZero) : 0m;
        var tauxBrut = f > 0m ? e / f * 100m : 0m;
        var taux = tauxNul ? 0m : ArrondirTaux(tauxBrut, pas);
        trace.Add(new LigneTrace(prefixe + "A : impôt après décote avant réductions et crédits (hors PFU, CEHR, CDHR)", a, 0m, a, ReferenceFormule, CodesTrace.PasImpotA));
        trace.Add(new LigneTrace(prefixe + "B : revenus du champ du PAS (salaires et pensions nets, revenus fonciers nets positifs)", b, 0m, b, ReferenceFormule, CodesTrace.PasRevenusB));
        trace.Add(new LigneTrace(prefixe + "C : total des revenus imposables avant déficits, CSG déductible, charges et abattements", c, 0m, c, ReferenceFormule, CodesTrace.PasRevenusC));
        trace.Add(new LigneTrace(prefixe + "D : crédit d'impôt égal à l'impôt étranger (0 en v1)", 0m, 0m, creditD, ReferenceFormule, CodesTrace.PasCreditD));
        trace.Add(new LigneTrace(
            prefixe + "E = A × B / C − D, arrondi à l'euro le plus proche", a, ratio, e, pas.ArrondiNumerateurDecimales.Source.Reference, CodesTrace.PasNumerateurE));
        trace.Add(new LigneTrace(prefixe + "F : revenus du champ du PAS pour leur montant déclaré", f, 0m, f, ReferenceFormule, CodesTrace.PasDenominateurF));
        trace.Add(new LigneTrace(
            prefixe + "Taux = E / F × 100, arrondi à la première décimale (0,50 compté pour un)", e, f > 0m ? e / f : 0m, taux, pas.ArrondiTauxDecimales.Source.Reference, CodesTrace.PasTaux));
        return new Calcul(a, b, c, creditD, e, f, taux, nonRecouvre, tauxNul, trace);
    }
}

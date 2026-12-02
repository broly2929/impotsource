using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>
/// Compte de résultat de la location meublée au réel et limitation de l'amortissement (jalon J18, D43). Fonction pure, exercice = année civile, totaux annuels saisis. Montants exacts en
/// <see cref="decimal"/> ; seul l'arrondi à l'euro des lignes de la liasse (2033-NOT-SD 2026 p. 6) arrondit, lecture V119. Cessation de la location et cession (V111) : codées en J19.
/// Jalon J19 : limite appréciée globalement par titulaire (V109 levé), valeur locative hors loyer acquis (V117), charges non afférentes aux biens hors limite, période de location (V122),
/// cessation de la location et cession (V111, V123), affectation aux cases 5NA/5NM/5NY/5WE et équivalents (V124, V125), reprise de l'exercice suivant. Lectures retenues non sourcées par le BOFiP :
/// V107, V110, V111 (ordre de la cessation, cession), V112, V119 à V125 (docs/fiscal/a-verifier-simulateur.md).
/// Jalon J20 : fraction exclue répartie au prorata des loyers nets (-20 § 100, al. 2 ; V120, cas limites non sourcés) ; dotation de l'exercice de cession prorata temporis jusqu'à la veille de la cession
/// (BOI-BIC-AMT-20-10-20120912 § 250, al. 1 ; V123 ; dispense de dotation V127 et résultat de cession des meubles V128 non modélisés), VNC à la cession hors résultat.
/// </summary>
public static class CalculResultatLmnp
{
    private const string RefRecettes = "CGI art. 38 ; BOI-BIC-CHAMP-40-20-20260819 § 59 (valeur locative de l'occupation privée) ; V117";
    private const string RefCharges = "CGI art. 39, 1 ; CGI art. 39 C II, 2 (autres charges afférentes aux biens) ; 2033-NOT-SD 2026 p. 8 ; V110";
    private const string RefFrais = "CGI ann. III art. 38 quinquies 1 a (option irrévocable, frais déduits l'exercice d'acquisition) ; CGI art. 39 C II, 2 ; V110";
    private const string RefVnc = "CGI ann. II art. 15 bis (la VNC du composant remplacé passe en charges) ; V110";
    private const string RefDotation = "CGI art. 39, 1, 2° ; CGI art. 39 B (amortissement au moins linéaire, jamais réduit)";
    private const string RefPlafond = "CGI art. 39 C II, 2 (loyer acquis diminué des autres charges afférentes à ces biens) ; BOI-BIC-AMT-20-40-10-20-20170301 § 100 (limite appréciée globalement pour l'ensemble des biens loués du titulaire), § 50 (loyer acquis, hors valeur locative de l'occupation privée), § 60 (charges afférentes) ; V109 (levé), V117";
    private const string RefRepartition = "BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2 (fraction exclue répartie entre les biens dont l'amortissement excède le loyer net, au prorata du loyer net de chaque bien concerné) ; V120 (cas limites : poids nul, part plafonnée, reliquat : lecture non sourcée)";
    private const string RefNonAfferentes = "BOI-BIC-AMT-20-40-10-20-20170301 § 70 (charges de l'activité non afférentes aux biens : comptabilité, honoraires juridiques, domiciliation ; déductibles hors limite) ; 2033-NOT-SD 2026 p. 8 (ligne 242 pour les autres charges externes, lecture tracée)";
    private const string RefPeriode = "BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 (seule la fraction de l'amortissement correspondant aux périodes de location est limitée) ; V122 (une seule période, prorata en jours : lecture non sourcée)";
    private const string RefCessation = "BOI-BIC-AMT-20-40-10-30-20120912 § 130 à 150, § 200 (premier exercice entier sans location : stock imputé sur le bénéfice du titulaire sans créer de déficit) ; V111 (ordre d'imputation : lecture non sourcée)";
    private const string RefCession = "CGI art. 150 VB III (immeuble LMNP : plus-value des particuliers, seul l'amortissement admis réduit le prix d'acquisition) ; BOI-BIC-CHAMP-40-20-20260819 § 270 ; BOI-BIC-AMT-20-10-20120912 § 250, al. 1 (dotation de l'exercice de cession : amortissement de la période d'utilisation jusqu'à la date de cession, jour de cession non compté : V105) ; V111, V123 (stock éteint : lecture non sourcée), V127 (dispense de dotation non modélisée), V128 (résultat de cession des meubles non modélisé)";
    private const string RefAffectation = "2042 C PRO (5NA, 5NM, 5NY, 5WE ; 5OA, 5OM, 5OY, 5XE ; 5PA, 5PM, 5PY, 5YE) ; CSS art. L. 611-1, 6° (LEGIARTI000042683852, en vigueur au 2025-12-31) ; brochure IR 2026 p. 173-174 ; V124 (choix saisi par titulaire : lecture non sourcée)";
    private const string RefAlerte = "CSS art. L. 611-1, 6° (LEGIARTI000042683852) ; brochure IR 2026 p. 173-174 ; V125 (seuil de 23 000 € : ParametresLmnp.SeuilCotisationsSociales, distinct de SeuilLmp)";
    private const string RefReprise = "BOI-BIC-AMT-20-40-10-40-20130826 § 1 (suivi par bien des amortissements différés) ; CGI art. 39 C II, 3 (reportés sans terme) ; V123 (biens cédés exclus)";
    private const string RefRepriseDeficits = "CGI art. 156 I 1° ter (déficit LMNP imputé sur les revenus de même nature des dix années suivantes) ; règle de J15 (D42 R5, V97 : plus ancien d'abord, solde de dix ans perdu)";
    private const string RefSuivi = "BOI-BIC-AMT-20-40-10-40-20130826 § 1 (suivi par bien des amortissements différés ; modèle BOI-FORM-000038-20130826) ; V112 ; V121 (ordre entre origines et entre biens : lecture non sourcée)";
    private const string RefOrdre = "CGI art. 39 C II, 2 et 3 ; BOI-BIC-AMT-20-40-10-30-20120912 § 10, 40 (différés déduits en sus de l'annuité normale : dotation de l'exercice d'abord ; V108 levé)";
    private const string RefDifferes = "CGI art. 39 C II, 3 (déduits des exercices suivants dans les mêmes limites, sans terme) ; BOI-BIC-AMT-20-40-10-30-20120912 § 10, 40 (dans le reste de la limite globale) ; V121 (du plus ancien au plus récent, tous biens confondus : lecture non sourcée)";
    private const string RefResultat = "CGI art. 38 ; 2033-NOT-SD 2026 (lignes 310, 318, 350, 352, 354) ; V112 (lignes 318 et 350 non sourcées)";
    private const string RefCumul = "LF 2025 art. 84 ; CGI art. 150 VB III (affichage, aucun calcul de plus-value) ; D43 arbitrage 8";
    private const string RefLiasse = "2033-NOT-SD 2026 p. 8 (lignes 218, 242, 244, 254, 294, 310, 318, 350, 352, 354) ; V112";
    private const string RefArrondi = "2033-NOT-SD 2026 p. 6 (euro le plus proche, 0,50 compté pour 1) ; V119 (arrondi de chaque ligne, résultat recalculé : lecture non sourcée)";
    private const string RefSuperSimplifiee = "CGI art. 302 septies A ter A ; V107 (totaux annuels saisis : aucun effet de calcul)";

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);

    /// <summary>Arrondit un montant positif ou nul à l'euro le plus proche, 0,50 compté pour 1 (2033-NOT-SD 2026 p. 6).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Montant négatif (arrondir la valeur absolue d'un déficit).</exception>
    public static decimal ArrondirALEuro(decimal montantPositif)
    {
        if (montantPositif < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(montantPositif), montantPositif, "L'arrondi s'applique à un montant positif ; arrondir la valeur absolue d'un déficit.");
        }

        return Math.Round(montantPositif, 0, MidpointRounding.AwayFromZero);
    }

    private static decimal ArrondirSigne(decimal montant) => montant < 0m ? -ArrondirALEuro(-montant) : ArrondirALEuro(montant);

    /// <summary>Un différé antérieur d'un bien, suivi par année d'origine pendant l'imputation.</summary>
    private sealed class LigneDiffere(Etat bien, int origine, decimal montant)
    {
        public Etat Bien { get; } = bien;

        public int Origine { get; } = origine;

        public decimal Montant { get; } = montant;

        public decimal Impute { get; set; }

        public decimal Restant => Montant - Impute;
    }

    /// <summary>État de calcul d'un bien : montants de l'exercice, part de la fraction exclue et suivi des différés.</summary>
    private sealed class Etat
    {
        public Etat(int index, BienMeuble bien, ResultatAmortissementsBien amort, ExerciceBienMeuble? donnees, OptionFraisAcquisition option, int exercice)
        {
            Index = index;
            Bien = bien;
            Amort = amort;
            var charges = donnees?.Charges ?? [];
            Loyers = donnees?.Loyers ?? 0m;
            ValeurLocative = donnees?.ValeurLocativeOccupationPrivee ?? 0m;
            Externes = charges.Where(c => c.Nature == NatureChargeLmnp.AutresChargesExternes).Sum(c => c.Montant);
            Impots = charges.Where(c => c.Nature == NatureChargeLmnp.ImpotsTaxes).Sum(c => c.Montant);
            Financieres = charges.Where(c => c.Nature == NatureChargeLmnp.ChargesFinancieres).Sum(c => c.Montant);
            Frais = FraisImputables(bien, option, exercice);
            Vnc = amort.VncSorties;
            Dotation = amort.Immobilisations.Sum(a => a.Dotation);
            var premierJour = new DateOnly(exercice, 1, 1);
            var dernierJour = new DateOnly(exercice, 12, 31);
            JoursAnnee = dernierJour.DayNumber - premierJour.DayNumber + 1;
            foreach (var (date, nom) in new[] { (donnees?.DebutLocation, "Le début de la période de location"), (donnees?.FinLocation, "La fin de la période de location"), (donnees?.Cession, "La date de cession") })
            {
                if (date is { } d && d.Year != exercice)
                {
                    throw new ArgumentException(Texte($"{nom} du bien « {bien.Libelle} » ({d:yyyy-MM-dd}) doit appartenir à l'exercice {exercice}."), nameof(donnees));
                }
            }

            Cessation = donnees?.NonLoue ?? false;
            Cede = donnees?.Cession is not null;
            // V123 : la période de location retenue pour la limite ne va pas au-delà de la veille de la cession (jour de cession non compté).
            var finLocation = donnees?.FinLocation ?? dernierJour;
            if (donnees?.Cession is { } cession)
            {
                VeilleCession = cession.AddDays(-1);
                if (VeilleCession.Value < finLocation)
                {
                    FinRamenee = finLocation;
                    FinImplicite = donnees.FinLocation is null;
                    finLocation = VeilleCession.Value;
                }
            }

            var debutLocation = donnees?.DebutLocation ?? premierJour;
            JoursLoues = Cessation ? 0 : Math.Max(0, finLocation.DayNumber - debutLocation.DayNumber + 1);
            DotationLimitee = Limitee(bien, amort, debutLocation, finLocation, Cessation, exercice, donnees?.Cession);
            StockDebut = (donnees?.DifferesAnterieurs ?? []).OrderBy(d => d.AnneeOrigine).ToList();
            Lignes = StockDebut.Select(d => new LigneDiffere(this, d.AnneeOrigine, d.Montant)).ToList();
            var cumulDebut = amort.Immobilisations.Sum(a => a.CumulDebut);
            var repris = StockDebut.Sum(d => d.Montant);
            if (repris > cumulDebut)
            {
                throw new ArgumentException(
                    Texte($"Le stock différé repris du bien « {bien.Libelle} » ({repris}) dépasse le cumul des amortissements pratiqués au début de l'exercice {exercice} ({cumulDebut}) : le cumul des amortissements admis en déduction serait négatif ; vérifier la reprise (le cumul ne compte que les immobilisations non sorties avant l'exercice)."),
                    nameof(donnees));
            }
        }

        public int Index { get; }

        public BienMeuble Bien { get; }

        public ResultatAmortissementsBien Amort { get; }

        public decimal Loyers { get; }

        public decimal ValeurLocative { get; }

        public decimal Externes { get; }

        public decimal Impots { get; }

        public decimal Financieres { get; }

        public decimal Frais { get; }

        public decimal Vnc { get; }

        public decimal Dotation { get; }

        public decimal Recettes => Loyers + ValeurLocative;

        /// <summary>Autres charges afférentes au bien (art. 39 C II, 2) : saisies, frais d'acquisition en charge, VNC des sorties.</summary>
        public decimal Autres => Externes + Impots + Financieres + Frais + Vnc;

        /// <summary>Loyer acquis diminué des autres charges afférentes (V117 : hors valeur locative).</summary>
        public decimal LoyerNet => Loyers - Autres;

        /// <summary>Bien sans aucun jour de location sur l'exercice : cessation de la location (V111), dotation hors limite.</summary>
        public bool Cessation { get; }

        /// <summary>Bien cédé dans l'exercice : stock différé éteint (V111, V123).</summary>
        public bool Cede { get; }

        /// <summary>Fin de location postérieure à la veille de la cession, ramenée à cette veille (trace J21) : fin saisie, ou fin d'exercice implicite (voir <see cref="FinImplicite"/>) ; absente sinon.</summary>
        public DateOnly? FinRamenee { get; }

        /// <summary>Fin de location ramenée : vrai si elle n'était pas saisie (fin d'exercice implicite).</summary>
        public bool FinImplicite { get; }

        /// <summary>Veille de la cession (fin de location retenue au plus tard), renseignée dès que le bien est cédé dans l'exercice.</summary>
        public DateOnly? VeilleCession { get; }

        public int JoursAnnee { get; }

        /// <summary>Jours de location de l'exercice (une seule période : V122).</summary>
        public int JoursLoues { get; }

        /// <summary>
        /// Dotation soumise à la limite : par immobilisation, dotation × (jours loués ∩ jours amortis de l'exercice) / jours amortis de l'exercice (-20 § 1, al. 2 ; V122 bis) ; aucune pour un bien
        /// en cessation ni pour une immobilisation sans jour amorti.
        /// </summary>
        public decimal DotationLimitee { get; }

        private static decimal Limitee(BienMeuble bien, ResultatAmortissementsBien amort, DateOnly debutLocation, DateOnly finLocation, bool cessation, int exercice, DateOnly? cession)
        {
            if (cessation)
            {
                return 0m;
            }

            var debutExercice = new DateOnly(exercice, 1, 1);
            var finExercice = new DateOnly(exercice + 1, 1, 1);
            var total = 0m;
            var rang = 0;
            foreach (var immo in bien.Immobilisations)
            {
                if (CalculAmortissementsLmnp.Exclue(immo, exercice, cession, out _))
                {
                    continue;
                }

                var a = amort.Immobilisations[rang++];
                if (immo.DureeAnnees is not { } duree || a.Jours == 0 || a.Dotation == 0m)
                {
                    continue;
                }

                // Fenêtre amortie [début, fin[ : mêmes bornes que CalculAmortissementsLmnp.Dotation.
                var fin = CalculAmortissementsLmnp.FinDuPlan(immo.MiseEnService, duree);
                var limite = a.DateSortie is { } s && s < fin ? s : fin;
                var fenetreFin = limite < finExercice ? limite : finExercice;
                var fenetreDebut = immo.MiseEnService > debutExercice ? immo.MiseEnService : debutExercice;
                var debutCommun = fenetreDebut > debutLocation ? fenetreDebut : debutLocation;
                var finCommune = fenetreFin < finLocation.AddDays(1) ? fenetreFin : finLocation.AddDays(1);
                var joursLoues = Math.Max(0, finCommune.DayNumber - debutCommun.DayNumber);
                total += joursLoues >= a.Jours ? a.Dotation : a.Dotation * joursLoues / a.Jours;
            }

            return total;
        }

        public decimal Exclue { get; set; }

        /// <summary>Détail de la répartition (trace) : bien concerné, poids, part proportionnelle, part issue du reliquat.</summary>
        public bool Concerne { get; set; }

        public decimal Poids { get; set; }

        public decimal PartProportionnelle { get; set; }

        public decimal PartReliquat { get; set; }

        public IReadOnlyList<AmortissementDiffere> StockDebut { get; }

        public List<LigneDiffere> Lignes { get; }
    }

    /// <summary>Calcule le résultat de l'exercice pour l'ensemble des biens.</summary>
    /// <param name="biens">Biens meublés.</param>
    /// <param name="option">Option des frais d'acquisition.</param>
    /// <param name="exercice">Année civile.</param>
    /// <param name="exercices">Données de l'exercice par bien (au plus une par bien ; un bien sans donnée a des recettes et charges nulles).</param>
    /// <param name="comptabiliteSuperSimplifiee">Case d'option (V107), sans effet de calcul.</param>
    /// <param name="titulaires">Données de l'exercice par titulaire (charges non afférentes aux biens) ; au plus une par titulaire ayant au moins un bien.</param>
    /// <param name="parametres">Paramètres LMNP du millésime ; facultatifs : seule l'alerte d'information au-delà de 23 000 € de recettes (V125) les utilise.</param>
    /// <exception cref="ArgumentException">Identifiant inconnu ou en double, titulaire en double ou sans bien, frais d'acquisition en charge sans date d'acquisition,
    /// stock différé repris supérieur au cumul des amortissements pratiqués.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Année d'origine d'un différé non antérieure à l'exercice.</exception>
    public static ResultatLmnpReel Calculer(
        IReadOnlyList<BienMeuble> biens, OptionFraisAcquisition option, int exercice, IReadOnlyList<ExerciceBienMeuble> exercices, bool comptabiliteSuperSimplifiee,
        IReadOnlyList<ExerciceTitulaireLmnp>? titulaires = null, ParametresLmnp? parametres = null)
    {
        ArgumentNullException.ThrowIfNull(biens);
        ArgumentNullException.ThrowIfNull(exercices);
        var donneesTitulaires = titulaires ?? [];
        var identifiants = biens.Select(b => b.Identifiant).ToHashSet(StringComparer.Ordinal);
        var vus = new HashSet<string>(StringComparer.Ordinal);
        foreach (var e in exercices)
        {
            if (!identifiants.Contains(e.IdentifiantBien))
            {
                throw new ArgumentException(Texte($"Les données d'exercice portent sur un bien inconnu : « {e.IdentifiantBien} »."), nameof(exercices));
            }

            if (!vus.Add(e.IdentifiantBien))
            {
                throw new ArgumentException(Texte($"Le bien « {e.IdentifiantBien} » a plusieurs jeux de données d'exercice : un seul est admis."), nameof(exercices));
            }

            var recent = e.DifferesAnterieurs.FirstOrDefault(d => d.AnneeOrigine >= exercice);
            if (recent is not null)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(exercices), recent.AnneeOrigine, Texte($"Un amortissement différé antérieur doit avoir une année d'origine inférieure à l'exercice {exercice}."));
            }
        }

        // Dictionnaire construit après le contrôle des doublons : le message français prime sur celui de ToDictionary.
        var cessions = exercices.Where(e => e.Cession is { } c && c.Year == exercice).ToDictionary(e => e.IdentifiantBien, e => e.Cession!.Value, StringComparer.Ordinal);
        var amortissements = CalculAmortissementsLmnp.Calculer(biens, option, exercice, cessions);
        var titulairesDesBiens = biens.Select(b => b.Titulaire).ToHashSet();
        var titulairesVus = new HashSet<TitulaireLmnp>();
        foreach (var t in donneesTitulaires)
        {
            if (!titulairesVus.Add(t.Titulaire))
            {
                throw new ArgumentException(Texte($"Le titulaire {t.Titulaire} a plusieurs jeux de données d'exercice : un seul est admis."), nameof(titulaires));
            }

            if (!titulairesDesBiens.Contains(t.Titulaire))
            {
                throw new ArgumentException(Texte($"Le titulaire {t.Titulaire} n'a aucun bien : ses charges non afférentes aux biens ne se rattachent à aucune liasse."), nameof(titulaires));
            }
        }

        var trace = new List<LigneTrace>(amortissements.Trace);
        trace.Add(new LigneTrace(
            Texte($"Comptabilité super-simplifiée : {(comptabiliteSuperSimplifiee ? "oui" : "non")} (totaux annuels saisis)"), 0m, 0m, 0m, RefSuperSimplifiee, CodesTrace.LmnpResSuperSimplifiee));
        var etats = new List<Etat>();
        for (var i = 0; i < biens.Count; i++)
        {
            var donnees = exercices.FirstOrDefault(e => string.Equals(e.IdentifiantBien, biens[i].Identifiant, StringComparison.Ordinal));
            etats.Add(new Etat(i, biens[i], amortissements.Biens[i], donnees, option, exercice));
        }

        var resultats = new ResultatBienLmnp[biens.Count];
        var liasses = new List<LiasseLmnp>();
        var limites = new List<LimiteTitulaireLmnp>();
        foreach (var groupe in etats.GroupBy(e => e.Bien.Titulaire).OrderBy(g => g.Key))
        {
            var donneesTitulaire = donneesTitulaires.FirstOrDefault(t => t.Titulaire == groupe.Key);
            var etatsTitulaire = groupe.ToList();
            var limite = Limiter(groupe.Key, etatsTitulaire, donneesTitulaire, exercice, trace);
            limites.Add(limite);
            var resultatsTitulaire = new List<ResultatBienLmnp>();
            foreach (var etat in etatsTitulaire)
            {
                var resultat = Resultat(etat, exercice, trace);
                resultats[etat.Index] = resultat;
                resultatsTitulaire.Add(resultat);
            }

            liasses.Add(Liasse(groupe.Key, resultatsTitulaire, donneesTitulaire, parametres, exercice, trace));
        }

        return new ResultatLmnpReel(exercice, option, comptabiliteSuperSimplifiee, amortissements, resultats, liasses, limites, trace);
    }

    /// <summary>
    /// Reprise de l'exercice N + 1 à partir du résultat de l'exercice N (fonction pure). Stocks : stock de fin de chaque bien non cédé, par année d'origine. Déficits : résultat réel du foyer =
    /// somme des liasses arrondies (compensation entre titulaires) ; imputation, solde perdu et déficit de l'année selon la règle de J15 (<c>CalculLmnp</c>, V97), réutilisée sans duplication.
    /// Hors périmètre : le résultat du micro-BIC éventuel du foyer (il relève du calcul de J15).
    /// </summary>
    /// <param name="resultat">Résultat de l'exercice N.</param>
    /// <param name="deficitsAnterieurs">Déficits antérieurs du foyer saisis pour l'exercice N (5GA = N − 10 à 5GJ = N − 1).</param>
    /// <param name="parametres">Paramètres LMNP du millésime N (durée du report).</param>
    /// <exception cref="ArgumentException">Millésime des paramètres différent de l'exercice, durée du report incompatible avec les cases 5GA à 5GJ.</exception>
    public static RepriseLmnp RepriseExerciceSuivant(ResultatLmnpReel resultat, DeficitsAnterieursLmnp deficitsAnterieurs, ParametresLmnp parametres)
    {
        ArgumentNullException.ThrowIfNull(resultat);
        ArgumentNullException.ThrowIfNull(deficitsAnterieurs);
        ArgumentNullException.ThrowIfNull(parametres);
        if (parametres.AnneeRevenus != resultat.Exercice)
        {
            throw new ArgumentException(
                Texte($"Les paramètres LMNP du millésime {parametres.AnneeRevenus} ne correspondent pas à l'exercice {resultat.Exercice} dont la reprise est demandée."), nameof(parametres));
        }

        var trace = new List<LigneTrace>();
        var suivant = resultat.Exercice + 1;
        var stocks = resultat.Biens.Where(b => !b.Cede).Select(b => new StockDiffereBien(b.Identifiant, b.StockFin)).ToList();
        foreach (var (stock, bien) in stocks.Zip(resultat.Biens.Where(b => !b.Cede)))
        {
            var total = stock.Stock.Sum(d => d.Montant);
            trace.Add(new LigneTrace(
                Texte($"Reprise {suivant} — {bien.Libelle} : stock différé repris {total}{Origines(stock.Stock.ToList())}"), total, 0m, total, RefReprise, CodesTrace.LmnpResReprise));
        }

        var foyer = resultat.Liasses.Sum(l => l.Arrondies.ResultatFiscal);
        var report = CalculLmnp.Reports(deficitsAnterieurs, foyer, resultat.Exercice, parametres.DureeReportAnnees.Valeur);
        var m = report.Restants.Select(x => x.Restant).ToArray();
        var deficits = new DeficitsAnterieursLmnp(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9]);
        trace.Add(new LigneTrace(
            Texte($"Reprise {suivant} — déficits antérieurs LMNP du foyer : résultat réel {foyer}, imputés {report.Imputes} (du plus ancien au plus récent), solde perdu {report.Perdu}, déficit de l'année {m[9]} ; années d'origine décalées d'un an"),
            foyer, 0m, m.Sum(), RefRepriseDeficits, CodesTrace.LmnpResReprise));
        return new RepriseLmnp(suivant, stocks, deficits, foyer, report.Imputes, report.Perdu, trace);
    }

    /// <summary>
    /// Limite de l'art. 39 C II, 2 d'un titulaire : appréciée globalement (-20 § 100). La fraction exclue est répartie entre les biens (V120) ; le reste de la limite reçoit les différés antérieurs,
    /// du plus ancien au plus récent tous biens confondus, à origine égale dans l'ordre de saisie des biens (V121).
    /// </summary>
    private static LimiteTitulaireLmnp Limiter(TitulaireLmnp titulaire, List<Etat> etats, ExerciceTitulaireLmnp? donnees, int exercice, List<LigneTrace> trace)
    {
        var nonAfferentes = donnees?.ChargesNonAfferentes.Sum(c => c.Montant) ?? 0m;
        var loues = etats.Where(e => !e.Cessation).ToList();
        var loyers = loues.Sum(e => e.Loyers);
        var afferentes = loues.Sum(e => e.Autres);
        var plafond = Math.Max(0m, loues.Sum(e => e.LoyerNet));
        var dotations = loues.Sum(e => e.DotationLimitee);
        var exclue = Math.Max(0m, dotations - plafond);
        Repartir(loues, exclue);

        var reste = Math.Max(0m, plafond - dotations);
        var disponible = reste;
        foreach (var ligne in loues.Where(e => !e.Cede).SelectMany(e => e.Lignes).OrderBy(l => l.Origine))
        {
            ligne.Impute = Math.Min(ligne.Montant, disponible);
            disponible -= ligne.Impute;
        }

        var imputes = etats.SelectMany(e => e.Lignes).Sum(l => l.Impute);
        var horsLimite = etats.Sum(e => e.Dotation - e.DotationLimitee);
        var avantCessation = etats.Sum(e => e.Recettes - e.Autres - (e.Dotation - e.Exclue) - e.Lignes.Sum(l => l.Impute)) - nonAfferentes;
        var disponibleCessation = Math.Max(0m, avantCessation);
        foreach (var ligne in etats.Where(e => e.Cessation && !e.Cede).SelectMany(e => e.Lignes).OrderBy(l => l.Origine))
        {
            ligne.Impute = Math.Min(ligne.Montant, disponibleCessation);
            disponibleCessation -= ligne.Impute;
        }

        var imputesCessation = etats.Where(e => e.Cessation).SelectMany(e => e.Lignes).Sum(l => l.Impute);
        var p = Texte($"{titulaire} — ");
        trace.Add(new LigneTrace(
            Texte($"{p}limite de l'art. 39 C II appréciée globalement : loyers acquis {loyers} − autres charges afférentes {afferentes} = plafond {plafond} ; dotations soumises à la limite {dotations} (hors limite {horsLimite}) ; fraction exclue {exclue}"),
            loyers, 0m, plafond, RefPlafond, CodesTrace.LmnpResLimiteTitulaire));
        if (exclue > 0m)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}fraction exclue {exclue} répartie au prorata des loyers nets des biens concernés (dotation limitée > loyer net) : {string.Join(" ; ", loues.Select(DetailRepartition))}"),
                exclue, 0m, exclue, RefRepartition, CodesTrace.LmnpResRepartitionExclue));
        }

        if (donnees is not null && nonAfferentes > 0m)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}charges de l'activité non afférentes aux biens, déduites hors limite : {string.Join(" ; ", donnees.ChargesNonAfferentes.Select(c => Texte($"{c.Libelle} {c.Montant}")))}"),
                nonAfferentes, 0m, nonAfferentes, RefNonAfferentes, CodesTrace.LmnpResChargesNonAfferentes));
        }

        if (etats.Any(e => e.Cessation))
        {
            trace.Add(new LigneTrace(
                Texte($"{p}cessation de la location ({string.Join(" ; ", etats.Where(e => e.Cessation).Select(e => e.Bien.Libelle))}) : résultat avant imputation {avantCessation}, stocks imputés sans créer de déficit, du plus ancien au plus récent : {imputesCessation}"),
                avantCessation, 0m, imputesCessation, RefCessation, CodesTrace.LmnpResCessationLocation));
        }

        return new LimiteTitulaireLmnp(titulaire, loyers, afferentes, nonAfferentes, plafond, dotations, exclue, reste, imputes, horsLimite, avantCessation, imputesCessation);
    }

    /// <summary>
    /// V120 : la fraction exclue est répartie entre les biens concernés au prorata de leur loyer net (BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2). Cas limites (lecture non sourcée) :
    /// (i) biens concernés = dotation limitée strictement supérieure au loyer net ; (ii) poids = max(0 ; loyer net) ; (iii) une part ne dépasse jamais la dotation limitée du bien, l'excédent est
    /// redistribué avec les mêmes poids entre les biens non plafonnés, jusqu'à épuisement ; (iv) le reliquat (poids nuls ou tous plafonnés) est réparti au prorata de la dotation limitée restante,
    /// entre les biens concernés puis entre les autres biens loués ; (v) calcul exact en decimal, reliquat d'arrondi porté par le dernier bien ayant une part, sans dépasser sa dotation limitée.
    /// </summary>
    private static void Repartir(List<Etat> etats, decimal exclue)
    {
        var parts = new decimal[etats.Count];
        if (exclue > 0m)
        {
            var concernes = Enumerable.Range(0, etats.Count).Where(i => etats[i].DotationLimitee > etats[i].LoyerNet).ToList();
            var reste = exclue;
            var actifs = concernes.Where(i => etats[i].LoyerNet > 0m).ToList();
            var sommeInitiale = actifs.Sum(i => etats[i].LoyerNet);
            foreach (var i in concernes)
            {
                etats[i].Concerne = true;
                etats[i].Poids = Math.Max(0m, etats[i].LoyerNet);
                etats[i].PartProportionnelle = sommeInitiale > 0m ? exclue * etats[i].Poids / sommeInitiale : 0m;
            }

            var epuise = false;
            while (reste > 0m && actifs.Count > 0 && !epuise)
            {
                var somme = actifs.Sum(i => etats[i].LoyerNet);
                var instantane = reste;
                var plafonnes = new List<int>();
                foreach (var i in actifs)
                {
                    var place = etats[i].DotationLimitee - parts[i];
                    var proposition = instantane * etats[i].LoyerNet / somme;
                    var ajout = Math.Min(proposition, place);
                    parts[i] += ajout;
                    reste -= ajout;
                    if (proposition >= place)
                    {
                        plafonnes.Add(i);
                    }
                }

                epuise = plafonnes.Count == 0;
                actifs = actifs.Except(plafonnes).ToList();
            }

            if (!epuise)
            {
                reste = Reliquat(etats, parts, concernes, reste);
                reste = Reliquat(etats, parts, Enumerable.Range(0, etats.Count).Except(concernes).ToList(), reste);
            }

            Ajuster(etats, parts, exclue);
        }

        for (var i = 0; i < parts.Length; i++)
        {
            etats[i].Exclue = parts[i];
        }
    }

    /// <summary>Détail d'un bien dans la trace de la répartition (V120) : concerné ou non, loyer net, poids, part proportionnelle, reliquat, plafonnement, part retenue.</summary>
    private static string DetailRepartition(Etat e)
    {
        // Affichage seulement : montants arrondis à 2 décimales (arrondi explicite), toujours écrits avec deux décimales (« 7000.00 »), calcul exact inchangé.
        static decimal Arrondi(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);
        static string R(decimal x) => Arrondi(x).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        if (!e.Concerne)
        {
            var reliquat = e.PartReliquat > 0m ? Texte($", dont reliquat {R(e.PartReliquat)}") : string.Empty;
            return Texte($"{e.Bien.Libelle} : non concerné (dotation limitée {R(e.DotationLimitee)} ≤ loyer net {R(e.LoyerNet)}){reliquat}, part retenue {R(e.Exclue)}");
        }

        var texte = Texte($"{e.Bien.Libelle} : dotation limitée {R(e.DotationLimitee)} > loyer net {R(e.LoyerNet)}, poids {R(e.Poids)}, part proportionnelle {R(e.PartProportionnelle)}");
        if (e.PartReliquat > 0m)
        {
            texte += Texte($", dont reliquat {R(e.PartReliquat)}");
        }

        var recu = e.Exclue - e.PartProportionnelle - e.PartReliquat;
        if (Arrondi(recu) > 0m)
        {
            texte += Texte($", excédent redistribué reçu {R(recu)}");
        }

        // « Plafonnée » seulement si la part a été écrêtée : la part proportionnelle dépasse la dotation limitée, ou la part retenue l'atteint en recevant un excédent ou un reliquat ;
        // une part proportionnelle égale à la dotation limitée, sans rien reçu, n'est pas plafonnée (J23b).
        if (e.PartProportionnelle > e.DotationLimitee || (e.Exclue >= e.DotationLimitee && Arrondi(e.Exclue) > Arrondi(e.PartProportionnelle)))
        {
            texte += e.PartProportionnelle > e.DotationLimitee
                ? Texte($", plafonnée à la dotation limitée {R(e.DotationLimitee)} (excédent {R(e.PartProportionnelle - e.DotationLimitee)} redistribué)")
                : Texte($", plafonnée à la dotation limitée {R(e.DotationLimitee)}");
        }

        return texte + Texte($", part retenue {R(e.Exclue)}");
    }

    /// <summary>Répartit un reliquat entre des biens au prorata de leur dotation limitée restante (jamais au-delà) et renvoie ce qui reste à répartir.</summary>
    private static decimal Reliquat(List<Etat> etats, decimal[] parts, List<int> candidats, decimal reste)
    {
        var restantes = candidats.ToDictionary(i => i, i => etats[i].DotationLimitee - parts[i]);
        var total = restantes.Values.Sum();
        if (reste <= 0m || total <= 0m)
        {
            return reste;
        }

        var aRepartir = Math.Min(reste, total);
        foreach (var i in candidats)
        {
            var ajout = aRepartir * restantes[i] / total;
            parts[i] += ajout;
            etats[i].PartReliquat += ajout;
        }

        return reste - aRepartir;
    }

    /// <summary>Reliquat d'arrondi (positif ou négatif) porté par le dernier bien ayant une part, sans dépasser sa dotation limitée ; la somme des parts vaut exactement la fraction exclue.</summary>
    private static void Ajuster(List<Etat> etats, decimal[] parts, decimal exclue)
    {
        var ecart = exclue - parts.Sum();
        for (var i = parts.Length - 1; i >= 0 && ecart != 0m; i--)
        {
            if (parts[i] <= 0m)
            {
                continue;
            }

            var ajout = ecart > 0m ? Math.Min(ecart, etats[i].DotationLimitee - parts[i]) : Math.Max(ecart, -parts[i]);
            parts[i] += ajout;
            ecart -= ajout;
        }
    }

    private static ResultatBienLmnp Resultat(Etat e, int exercice, List<LigneTrace> trace)
    {
        var bien = e.Bien;
        var recettes = e.Recettes;
        var autres = e.Autres;
        var dotation = e.Dotation;
        var plafond = e.Cessation ? 0m : Math.Max(0m, e.LoyerNet);
        var differe = e.Exclue;
        var deduite = dotation - differe;
        var imputes = e.Lignes.Where(l => l.Impute > 0m).Select(l => new AmortissementDiffere(l.Origine, l.Impute)).ToList();
        var reportable = e.Lignes.Where(l => l.Restant > 0m).Select(l => new AmortissementDiffere(l.Origine, l.Restant)).ToList();
        if (differe > 0m)
        {
            reportable.Add(new AmortissementDiffere(exercice, differe));
        }

        // V111, V123 : le stock d'un bien cédé (reports de l'année compris) est éteint, affiché, non déductible.
        var stock = e.Cede ? [] : reportable;
        var eteint = e.Cede ? reportable : [];

        var totalImputes = imputes.Sum(d => d.Montant);
        var comptable = recettes - autres - dotation;
        var fiscal = recettes - autres - deduite - totalImputes;
        var stockFin = stock.Sum(d => d.Montant);
        var cumulPratique = e.Amort.Immobilisations.Sum(a => a.CumulFin);
        var totalEteint = eteint.Sum(d => d.Montant);
        var cumulAdmis = cumulPratique - stockFin - totalEteint;

        var p = Texte($"{bien.Libelle} — ");
        trace.Add(new LigneTrace(
            Texte($"{p}recettes (loyers {e.Loyers}, valeur locative {e.ValeurLocative})"), e.Loyers, 0m, recettes, RefRecettes, CodesTrace.LmnpResRecettes));
        trace.Add(new LigneTrace(
            Texte($"{p}autres charges (externes {e.Externes}, impôts {e.Impots}, financières {e.Financieres})"), recettes, 0m, e.Externes + e.Impots + e.Financieres, RefCharges, CodesTrace.LmnpResCharges));
        if (e.Frais > 0m)
        {
            trace.Add(new LigneTrace(Texte($"{p}frais d'acquisition passés en charge de l'exercice {exercice}"), bien.FraisAcquisition, 0m, e.Frais, RefFrais, CodesTrace.LmnpResFraisAcquisition));
        }

        if (e.Vnc > 0m)
        {
            trace.Add(new LigneTrace(Texte($"{p}VNC des immobilisations sorties (charge)"), e.Vnc, 0m, e.Vnc, RefVnc, CodesTrace.LmnpResVncSorties));
        }

        trace.Add(new LigneTrace(Texte($"{p}dotation comptabilisée"), dotation, 0m, dotation, RefDotation, CodesTrace.LmnpResDotation));
        if (e.Cessation)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}aucun jour de location sur l'exercice : cessation de la location, dotation {dotation} hors limite, bien exclu de la limite globale"), 0m, 0m, 0m, RefPeriode, CodesTrace.LmnpResPeriodeLocation));
        }
        else if (e.DotationLimitee != dotation)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}période de location : {e.JoursLoues} jours sur {e.JoursAnnee} ; fraction de la dotation soumise à la limite {e.DotationLimitee}, fraction hors limite {dotation - e.DotationLimitee} déduite sans limite"),
                dotation, 0m, e.DotationLimitee, RefPeriode, CodesTrace.LmnpResPeriodeLocation));
        }

        if (e.FinRamenee is { } saisie && e.VeilleCession is { } veille)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}fin de location {(e.FinImplicite ? "implicite" : "saisie")} ({saisie:yyyy-MM-dd}) postérieure à la veille de la cession : ramenée au {veille:yyyy-MM-dd}"), 0m, 0m, 0m, RefPeriode, CodesTrace.LmnpResPeriodeLocation));
        }

        trace.Add(new LigneTrace(
            Texte($"{p}loyer net du bien = max(0 ; loyers acquis {e.Loyers} − autres charges afférentes {autres}) (valeur locative exclue : V117)"), e.Loyers, 0m, plafond, RefPlafond, CodesTrace.LmnpResPlafond));
        trace.Add(new LigneTrace(
            Texte($"{p}dotation déduite = dotation {dotation} − fraction exclue de la limite globale {differe}, différé de l'exercice {differe}"), dotation, 0m, deduite, RefOrdre, CodesTrace.LmnpResDotationDeduite));
        trace.Add(new LigneTrace(
            Texte($"{p}différés antérieurs imputés dans le reste de la limite globale{Origines(imputes)}"), 0m, 0m, totalImputes, RefDifferes, CodesTrace.LmnpResDifferes));
        trace.Add(new LigneTrace(Texte($"{p}stock différé de fin d'exercice{Origines(stock)}"), 0m, 0m, stockFin, RefDifferes, CodesTrace.LmnpResStockFin));
        trace.Add(new LigneTrace(
            Texte($"{p}suivi des différés : stock de début {e.StockDebut.Sum(d => d.Montant)}{Origines(e.StockDebut.ToList())}, différé de l'exercice {differe}, imputé {totalImputes}, stock de fin {stockFin}"),
            e.StockDebut.Sum(d => d.Montant), 0m, stockFin, RefSuivi, CodesTrace.LmnpResSuivi));
        if (e.Cede)
        {
            trace.Add(new LigneTrace(
                Texte($"{p}cession du bien : stock différé éteint {totalEteint}{Origines(eteint)}, affiché et non déductible ; plus-value de cession hors périmètre du module (CGI art. 150 VB III : seul l'amortissement admis en déduction réduit le prix d'acquisition) ; VNC à la cession : hors résultat (plus-value hors périmètre)"),
                totalEteint, 0m, totalEteint, RefCession, CodesTrace.LmnpResCession));
        }

        trace.Add(new LigneTrace(
            Texte($"{p}résultat comptable {comptable}, réintégration {differe}, déduction {totalImputes}, résultat fiscal"), comptable, 0m, fiscal, RefResultat, CodesTrace.LmnpResResultat));
        trace.Add(new LigneTrace(
            Texte($"{p}cumul des amortissements pratiqués {cumulPratique}, admis en déduction (pratiqué − stock différé {stockFin} − stock éteint {totalEteint})"), cumulPratique, 0m, cumulAdmis, RefCumul, CodesTrace.LmnpResCumul));

        foreach (var sorti in e.Amort.Immobilisations.Where(a => a.SortieDansExercice && !a.SortieParCession))
        {
            trace.Add(new LigneTrace(
                Texte($"{p}composant sorti dans l'exercice ({sorti.Libelle}) : son amortissement ({sorti.CumulFin}) est compris dans le cumul de l'exercice et ne le sera plus à l'exercice suivant : la baisse du cumul affiché est un simple affichage"),
                sorti.CumulFin, 0m, sorti.CumulFin, RefCumul, CodesTrace.LmnpResCumul));
        }

        foreach (var ancien in bien.Immobilisations.Where(i => i.Sortie is { } d && d.Year < exercice))
        {
            trace.Add(new LigneTrace(
                Texte($"{p}composant sorti avant l'exercice ({ancien.Libelle}) : son amortissement n'est plus compris dans le cumul affiché (simple affichage, sans effet sur le résultat)"),
                0m, 0m, 0m, RefCumul, CodesTrace.LmnpResCumul));
        }

        var suivi = new SuiviDifferesBien(e.StockDebut, differe, imputes, eteint, stock);
        return new ResultatBienLmnp(
            bien.Identifiant, bien.Libelle, bien.Titulaire, recettes, e.Externes, e.Impots, e.Financieres, e.Frais, e.Vnc, dotation, plafond, deduite, differe, imputes, stock,
            comptable, fiscal, differe, totalImputes, cumulPratique, cumulAdmis, ArrondirSigne(cumulPratique), ArrondirSigne(cumulAdmis), suivi, dotation - e.DotationLimitee, e.JoursLoues, e.Cessation, e.Cede);
    }

    private static string Origines(List<AmortissementDiffere> liste)
        => liste.Count == 0 ? string.Empty : " (" + string.Join(" ; ", liste.Select(d => Texte($"origine {d.AnneeOrigine} : {d.Montant}"))) + ")";

    /// <summary>Frais d'acquisition passés en charge, déduits l'exercice de l'acquisition seulement (V110).</summary>
    private static decimal FraisImputables(BienMeuble bien, OptionFraisAcquisition option, int exercice)
    {
        if (option != OptionFraisAcquisition.Charge || bien.FraisAcquisition <= 0m)
        {
            return 0m;
        }

        if (bien.DateAcquisition is not { } acquisition)
        {
            throw new ArgumentException(
                Texte($"La date d'acquisition est obligatoire pour déterminer l'exercice de déduction des frais d'acquisition passés en charge (bien « {bien.Libelle} »)."), nameof(bien));
        }

        return acquisition.Year == exercice ? bien.FraisAcquisition : 0m;
    }

    private static LiasseLmnp Liasse(
        TitulaireLmnp titulaire, List<ResultatBienLmnp> biens, ExerciceTitulaireLmnp? donnees, ParametresLmnp? parametres, int exercice, List<LigneTrace> trace)
    {
        var chargesNonAfferentes = donnees?.ChargesNonAfferentes ?? [];
        var nonAfferentes = chargesNonAfferentes.Sum(c => c.Montant);
        var recettes = biens.Sum(b => b.Recettes);
        var externes = biens.Sum(b => b.ChargesExternes) + chargesNonAfferentes.Where(c => c.Nature == NatureChargeLmnp.AutresChargesExternes).Sum(c => c.Montant);
        var impots = biens.Sum(b => b.ImpotsTaxes) + chargesNonAfferentes.Where(c => c.Nature == NatureChargeLmnp.ImpotsTaxes).Sum(c => c.Montant);
        var financieres = biens.Sum(b => b.ChargesFinancieres) + chargesNonAfferentes.Where(c => c.Nature == NatureChargeLmnp.ChargesFinancieres).Sum(c => c.Montant);
        var frais = biens.Sum(b => b.FraisAcquisitionEnCharge);
        var vnc = biens.Sum(b => b.VncSorties);
        var dotations = biens.Sum(b => b.Dotation);
        var comptable = biens.Sum(b => b.ResultatComptable) - nonAfferentes;
        var reintegration = biens.Sum(b => b.Reintegration);
        var deduction = biens.Sum(b => b.Deduction);
        var fiscal = biens.Sum(b => b.ResultatFiscal) - nonAfferentes;
        var exactes = new Lignes2033BLmnp(recettes, externes, impots, financieres, frais, vnc, dotations, comptable, reintegration, deduction, fiscal);

        var r218 = ArrondirALEuro(recettes);
        var r242 = ArrondirALEuro(externes);
        var r244 = ArrondirALEuro(impots);
        var r294 = ArrondirALEuro(financieres);
        var rFrais = ArrondirALEuro(frais);
        var rVnc = ArrondirALEuro(vnc);
        var r254 = ArrondirALEuro(dotations);
        var r318 = ArrondirALEuro(reintegration);
        var r350 = ArrondirALEuro(deduction);
        var r310 = r218 - r242 - r244 - r294 - rFrais - rVnc - r254;
        var arrondies = new Lignes2033BLmnp(r218, r242, r244, r294, rFrais, rVnc, r254, r310, r318, r350, r310 + r318 - r350);

        var p = Texte($"2033-B {exercice} — {titulaire} — ");
        trace.Add(new LigneTrace(
            Texte($"{p}lignes exactes : 218 {recettes}, 242 {externes}, 244 {impots}, 294 {financieres}, frais {frais}, VNC {vnc}, 254 {dotations}, 310 {comptable}, 318 {reintegration}, 350 {deduction}"),
            recettes, 0m, fiscal, RefLiasse, CodesTrace.LmnpResLiasse));
        trace.Add(new LigneTrace(
            Texte($"{p}lignes arrondies : 218 {r218}, 242 {r242}, 244 {r244}, 294 {r294}, frais {rFrais}, VNC {rVnc}, 254 {r254}, 310 {r310}, 318 {r318}, 350 {r350} ; résultat fiscal {arrondies.ResultatFiscal} (352 {arrondies.L352Benefice}, 354 {arrondies.L354Deficit})"),
            r218, 0m, arrondies.ResultatFiscal, RefArrondi, CodesTrace.LmnpResArrondi));
        var affectation = Affecter(titulaire, exactes, arrondies, donnees?.RecettesSoumisesCotisationsSociales ?? false, parametres, trace, p);
        return new LiasseLmnp(titulaire, exactes, arrondies, ArrondirSigne(fiscal), affectation);
    }

    private static readonly string[][] CasesBenefice = [["5NA", "5OA", "5PA"], ["5NM", "5OM", "5PM"]];
    private static readonly string[][] CasesDeficit = [["5NY", "5OY", "5PY"], ["5WE", "5XE", "5YE"]];

    /// <summary>
    /// V124 : le résultat est affecté aux cases du titulaire selon le choix SAISI « recettes soumises aux cotisations sociales » (aucun critère automatique : CSS art. L. 611-1, 6° dépend de la durée
    /// de location, des recettes et de l'option du loueur). V125 : alerte d'information, sans effet de calcul, si les recettes du titulaire dépassent le seuil de 23 000 €.
    /// </summary>
    private static AffectationResultatLmnp Affecter(
        TitulaireLmnp titulaire, Lignes2033BLmnp exactes, Lignes2033BLmnp arrondies, bool cotisations, ParametresLmnp? parametres, List<LigneTrace> trace, string prefixe)
    {
        var benefice = arrondies.ResultatFiscal >= 0m;
        var colonne = (int)titulaire;
        var ligne = cotisations ? 1 : 0;
        var caseDeclaration = (benefice ? CasesBenefice : CasesDeficit)[ligne][colonne];
        var montant = benefice ? arrondies.L352Benefice : arrondies.L354Deficit;
        var seuil = parametres?.SeuilCotisationsSociales.Valeur;
        var alerte = seuil is { } s && exactes.L218Recettes > s;
        trace.Add(new LigneTrace(
            Texte($"{prefixe}{(benefice ? "bénéfice" : "déficit")} de {montant} à déclarer en {caseDeclaration} (recettes {(cotisations ? "soumises" : "non soumises")} aux cotisations sociales, choix saisi)"),
            arrondies.ResultatFiscal, 0m, montant, RefAffectation, CodesTrace.LmnpResAffectation));
        if (alerte)
        {
            trace.Add(new LigneTrace(
                Texte($"{prefixe}information : recettes de {exactes.L218Recettes} au-delà de {seuil} € ; le rattachement des recettes aux cotisations sociales ou aux prélèvements sociaux relève du choix saisi (CSS art. L. 611-1, 6°), aucun effet de calcul"),
                exactes.L218Recettes, 0m, 0m, RefAlerte, CodesTrace.LmnpResAlerteCotisations));
        }

        return new AffectationResultatLmnp(caseDeclaration, montant, benefice, cotisations, alerte);
    }
}

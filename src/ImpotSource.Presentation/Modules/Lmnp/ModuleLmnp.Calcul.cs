using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Modules.Lmnp;

public sealed partial class ModuleLmnp
{
    private EtatCalcul _etat;
    private string _messageEtat = string.Empty;
    private string? _messageRefus;
    private IReadOnlyList<ErreurLmnp> _erreurs = [];
    private IReadOnlyList<ResultatBienAffiche> _resultatsBiens = [];
    private IReadOnlyList<ResultatTitulaireAffiche> _resultatsTitulaires = [];
    private IReadOnlyList<Ligne2033CAffichee> _immobilisations2033C = [];
    private string _cumulPratiqueTotal = Formats.Euros(0m);
    private string _cumulAdmisTotal = Formats.Euros(0m);
    private RepriseAffichee? _reprise;
    private IReadOnlyList<LigneTraceAffichee> _trace = [];
    private IReadOnlyList<string> _alertesCotisations = [];
    private ReprisePourIr? _casesPourIr;
    private IReadOnlyList<ControleCumulAffiche> _controleCumulComptable = [];

    private const string NoteEcartFaible = "Écart faible : il peut venir du décompte des jours de la première année (cas V105, voir l'onglet Aide, limites de l'outil).";
    private const string NoteEcartImportant = "Écart important : une valeur, une durée ou une date de mise en service diffère en général de celles du comptable.";

    /// <summary>État du calcul : incomplet (champs invalides ou obligatoires vides), refusé par le moteur, ou à jour.</summary>
    public EtatCalcul EtatCalcul => _etat;

    public bool EstIncomplet => _etat == EtatCalcul.Incomplet;

    public bool EstRefuse => _etat == EtatCalcul.Refuse;

    public bool EstCalcule => _etat == EtatCalcul.Calcule;

    /// <summary>« Saisie incomplète… », « Calcul refusé : … », « Aucun bien saisi… » ou « Calcul à jour. ».</summary>
    public string MessageEtat => _messageEtat;

    /// <summary>Message du moteur si celui-ci refuse la saisie ; null sinon.</summary>
    public string? MessageRefus => _messageRefus;

    /// <summary>Erreurs de saisie (par champ dans <see cref="ChampLmnp.Erreur"/> ; liste globale avec le contexte ici).</summary>
    public IReadOnlyList<ErreurLmnp> Erreurs => _erreurs;

    /// <summary>Résultat par bien (recettes, charges, dotation, limite, déduit, différé, imputé, résultat, cumuls, suivi des différés) ; vide sans résultat.</summary>
    public IReadOnlyList<ResultatBienAffiche> ResultatsBiens => _resultatsBiens;

    /// <summary>Résultat par titulaire (liasse 2033-B et case d'affectation 5NA, 5NY, 5NM, 5WE…) ; vide sans résultat.</summary>
    public IReadOnlyList<ResultatTitulaireAffiche> ResultatsTitulaires => _resultatsTitulaires;

    /// <summary>
    /// Chiffres clés du bloc en tête de la colonne de droite (J45) : au plus 3 lignes, une par titulaire qui a une activité. Régime réel : le résultat fiscal déjà mis en forme de <see cref="ResultatsTitulaires"/> ;
    /// régime simplifié : le net micro lu dans le résultat du moteur de l'impôt, mis en forme par <see cref="Formats"/>. Lecture seule, rien n'est recalculé ; vide sans résultat.
    /// </summary>
    public IReadOnlyList<LigneChiffreCle> ChiffresCles
    {
        get
        {
            var micro = ResultatIr?.Resultat?.Moteur.RevenuImposable.Lmnp?.Personnes ?? [];
            var lignes = new List<LigneChiffreCle>();
            foreach (var titulaire in ChoixModuleLmnp.Titulaires.Select(c => c.Valeur))
            {
                var rang = (int)titulaire;
                var nom = ChoixModuleLmnp.Libelle(titulaire);
                if (_resultatsTitulaires.FirstOrDefault(t => t.Titulaire == titulaire) is { } reel)
                {
                    lignes.Add(new LigneChiffreCle(nom + " — " + Libelles.ChiffresClesLmnpRegimeReel, reel.ResultatFiscal));
                }
                // Le moteur renvoie toujours trois entrées (déclarant 1, déclarant 2, personnes à charge, dans l'ordre de ChoixModuleLmnp.Titulaires) : le rang du titulaire est l'index.
                // Recettes micro nulles = pas d'activité au micro pour ce titulaire : aucune ligne.
                else if (rang < micro.Count && micro[rang].RecettesMicro > decimal.Zero)
                {
                    lignes.Add(new LigneChiffreCle(nom + " — " + Libelles.ChiffresClesLmnpRegimeSimplifie, Formats.Euros(micro[rang].MicroNet)));
                }
            }

            return lignes;
        }
    }

    /// <summary>Quand <see cref="ChiffresCles"/> est vide : le message de refus s'il y en a un, le message d'état si la saisie est commencée mais incomplète, sinon la phrase qui dit quoi faire ; vide quand il y a des chiffres.</summary>
    public string MessageChiffresCles => ChiffresCles.Count > 0 ? string.Empty : _messageRefus ?? (EstIncomplet ? MessageEtat : Libelles.ChiffresClesLmnpACompleter);

    /// <summary>Immobilisations et amortissements (2033-C) : terrains, constructions, agencements, autres immobilisations corporelles, total ; vide sans résultat.</summary>
    public IReadOnlyList<Ligne2033CAffichee> Immobilisations2033C => _immobilisations2033C;

    /// <summary>Total des amortissements pratiqués à la clôture, tous biens.</summary>
    public string CumulPratiqueTotal => _cumulPratiqueTotal;

    /// <summary>Total des amortissements admis en déduction (pratiqués diminués des différés), tous biens.</summary>
    public string CumulAdmisTotal => _cumulAdmisTotal;

    /// <summary>Reprise de l'exercice suivant (stocks différés par bien, déficits antérieurs décalés) ; null sans résultat.</summary>
    public RepriseAffichee? Reprise => _reprise;

    /// <summary>Trace complète du calcul et de la reprise (libellé, montant, référence) ; vide sans résultat.</summary>
    public IReadOnlyList<LigneTraceAffichee> Trace => _trace;

    /// <summary>Alertes d'information au-delà du seuil des cotisations sociales (CSS art. L. 611-1, 6°) ; sans effet sur le calcul.</summary>
    public IReadOnlyList<string> AlertesCotisations => _alertesCotisations;

    /// <summary>
    /// Contrôle du cumul des amortissements repris du comptable (J23b) : une ligne par bien dont le champ « Cumul des amortissements du comptable au 31/12/N-1 » est renseigné ; vide sinon ou sans résultat.
    /// Contrôle seulement : l'écart (calculé − saisi) n'entre dans aucun calcul.
    /// </summary>
    public IReadOnlyList<ControleCumulAffiche> ControleCumulComptable => _controleCumulComptable;

    /// <summary>Au moins un bien a un cumul du comptable saisi et le calcul est à jour (affichage du tableau de contrôle).</summary>
    public bool AControleCumulComptable => _controleCumulComptable.Count > 0;

    /// <summary>Cases à reprendre dans le module IR ; null si le calcul n'est pas à jour ou sans bien.</summary>
    public ReprisePourIr? CasesPourIr => _casesPourIr;

    private static readonly string[] CasesReelBenefice = ["5NA", "5OA", "5PA", "5NM", "5OM", "5PM"];

    private static readonly string[] CasesReelDeficit = ["5NY", "5OY", "5PY", "5WE", "5XE", "5YE"];

    private IReadOnlyList<ErreurLmnp> CollecterErreurs()
    {
        var erreurs = new List<ErreurLmnp>();
        void Ajouter(string prefixe, IEnumerable<(string Contexte, ChampLmnp Champ)> champs)
        {
            foreach (var (contexte, champ) in champs)
            {
                if (champ.Erreur is { } message)
                {
                    erreurs.Add(new ErreurLmnp(prefixe + " — " + contexte, message));
                }
            }
        }

        for (var i = 0; i < Biens.Count; i++)
        {
            var nom = Biens[i].Libelle.EstVide ? string.Create(CultureInfo.InvariantCulture, $"Logement n° {i + 1}") : $"Logement « {Biens[i].Libelle.Texte.Trim()} »";
            Ajouter(nom, Biens[i].Champs);
        }

        foreach (var t in Titulaires)
        {
            Ajouter(t.Nom, t.Champs);
        }

        Ajouter("Déficits antérieurs", Deficits.SelectMany(d => d.Champs));
        return erreurs;
    }

    private static string Nettoyer(string message)
    {
        // Les exceptions d'argument ajoutent « (Parameter 'x') » et « Actual value was … » en anglais : le message français s'arrête avant.
        var fin = message.IndexOf(" (Parameter '", StringComparison.Ordinal);
        return fin >= 0 ? message[..fin] : message;
    }

    private void Recalculer()
    {
        var erreurs = CollecterErreurs();
        if (erreurs.Count > 0)
        {
            Appliquer(EtatCalcul.Incomplet, string.Create(CultureInfo.InvariantCulture, $"{Libelles.SaisieIncomplete} : corriger les champs signalés ({erreurs.Count})."), null, erreurs, null, null);
            return;
        }

        if (Biens.Count == 0)
        {
            Appliquer(EtatCalcul.Calcule, "Aucun logement saisi : ajouter un logement pour calculer.", null, erreurs, null, null);
            return;
        }

        ResultatLmnpReel resultat;
        RepriseLmnp reprise;
        var biens = new List<BienMeuble>();
        try
        {
            var exercices = new List<ExerciceBienMeuble>();
            for (var i = 0; i < Biens.Count; i++)
            {
                var b = Biens[i];
                var id = IdentifiantBien(i);
                var immobilisations = b.Immobilisations
                    .Select(x => new Immobilisation(x.Libelle.Texte.Trim(), x.Nature, x.Valeur.Montant ?? 0m, x.DureeAnnees.Entier, x.MiseEnService.Date ?? default, x.Sortie.Date))
                    .ToList();
                biens.Add(new BienMeuble(id, b.Libelle.Texte.Trim(), b.Titulaire, b.FraisAcquisition.Montant ?? 0m, immobilisations, b.DateAcquisition.Date));
                exercices.Add(new ExerciceBienMeuble(
                    id, b.Loyers.Montant ?? 0m, b.ValeurLocative.Montant ?? 0m, b.Charges.Select(Charge).ToList(),
                    b.Differes.Select(d => new AmortissementDiffere(d.AnneeOrigine.Entier ?? 0, d.Montant.Montant ?? 0m)).ToList(),
                    b.NonLoueSurExercice, b.DebutLocation.Date, b.FinLocation.Date, b.DateCession.Date, b.Libelle.Texte.Trim()));
            }

            var titulaires = new List<ExerciceTitulaireLmnp>();
            foreach (var t in Titulaires)
            {
                var aDesBiens = biens.Any(b => b.Titulaire == t.Titulaire);
                if (t.ChargesNonAfferentes.Count > 0 || (t.RecettesSoumisesCotisations && aDesBiens))
                {
                    titulaires.Add(new ExerciceTitulaireLmnp(t.Titulaire, t.ChargesNonAfferentes.Select(Charge).ToList(), t.RecettesSoumisesCotisations));
                }
            }

            resultat = CalculResultatLmnp.Calculer(biens, _optionFrais, _exercice, exercices, _comptabiliteSuperSimplifiee, titulaires, _parametres);
            var deficits = new DeficitsAnterieursLmnp(
                Deficit(0), Deficit(1), Deficit(2), Deficit(3), Deficit(4), Deficit(5), Deficit(6), Deficit(7), Deficit(8), Deficit(9));
            reprise = CalculResultatLmnp.RepriseExerciceSuivant(resultat, deficits, _parametres);
        }
        catch (ArgumentException e)
        {
            // Refus du moteur (ou d'un constructeur du modèle) : message en français, aucun résultat périmé.
            Appliquer(EtatCalcul.Refuse, "Calcul refusé : " + Nettoyer(e.Message), Nettoyer(e.Message), erreurs, null, null);
            return;
        }

        Appliquer(EtatCalcul.Calcule, Libelles.CalculAJour, null, erreurs, resultat, reprise);
    }

    private static string IdentifiantBien(int index) => string.Create(CultureInfo.InvariantCulture, $"B{index + 1}");

    private static ChargeLmnp Charge(ChargeSaisie c) => new(c.Libelle.Texte.Trim(), c.Nature, c.Montant.Montant ?? 0m);

    private decimal Deficit(int index) => Deficits[index].Montant.Entier ?? 0;

    private void Appliquer(EtatCalcul etat, string message, string? refus, IReadOnlyList<ErreurLmnp> erreurs, ResultatLmnpReel? resultat, RepriseLmnp? reprise)
    {
        _etat = etat;
        _messageEtat = message;
        _messageRefus = refus;
        _erreurs = erreurs;
        _resultatsBiens = resultat is null ? [] : resultat.Biens.Select(AfficherBien).ToList();
        _resultatsTitulaires = resultat is null ? [] : resultat.Liasses.Select(l => AfficherTitulaire(l, resultat)).ToList();
        _immobilisations2033C = resultat is null ? [] : Afficher2033C(resultat.Amortissements.Totaux);
        _cumulPratiqueTotal = Formats.Euros(resultat?.Biens.Sum(b => b.CumulPratique) ?? 0m);
        _cumulAdmisTotal = Formats.Euros(resultat?.Biens.Sum(b => b.CumulAdmis) ?? 0m);
        _reprise = resultat is null || reprise is null ? null : AfficherReprise(resultat, reprise);
        _trace = resultat is null || reprise is null
            ? []
            : resultat.Trace.Concat(reprise.Trace).Select(l => ResultatDetaille.LigneDeTrace(SectionTrace.LocationMeublee, l)).ToList();
        _alertesCotisations = resultat is null ? [] : resultat.Liasses.Where(l => l.Affectation.RecettesAuDessusSeuil).Select(l => Alerte(l)).ToList();
        _casesPourIr = resultat is null ? null : Cases(resultat);
        _controleCumulComptable = resultat is null ? [] : ControlerCumulComptable(resultat);
        MessageReprise = string.Empty;
        foreach (var nom in new[]
        {
            nameof(EtatCalcul), nameof(EstIncomplet), nameof(EstRefuse), nameof(EstCalcule), nameof(MessageEtat), nameof(MessageRefus), nameof(Erreurs), nameof(ResultatsBiens),
            nameof(ResultatsTitulaires), nameof(Immobilisations2033C), nameof(CumulPratiqueTotal), nameof(CumulAdmisTotal), nameof(Reprise), nameof(Trace), nameof(AlertesCotisations),
            nameof(CasesPourIr), nameof(PeutReprendreDansIr), nameof(MessageBlocageReprise), nameof(InfobulleReprendreDansIr), nameof(MessageReprise), nameof(EstVide), nameof(MentionCessionHorsPerimetre), nameof(ACessionSaisie),
            nameof(ControleCumulComptable), nameof(AControleCumulComptable), nameof(ChiffresCles), nameof(MessageChiffresCles),
        })
        {
            Notifier(nom);
        }
    }

    /// <summary>
    /// Écart par bien entre le cumul calculé au 31/12/N-1 (somme des amortissements cumulés de début d'exercice de ses immobilisations, comme la colonne « Amort. début ») et le cumul saisi du comptable.
    /// Note : écart arrondi au centime (<see cref="MidpointRounding.AwayFromZero"/>, affichage) nul : aucune ; 0 &lt; |écart| ≤ un mois d'annuités pleines du bien (somme base / durée des immobilisations
    /// amortissables, divisée par 12) : « écart faible » ; au-delà : « écart important ». Seuil d'affichage : choix de présentation, sans effet de calcul, sans règle fiscale.
    /// </summary>
    private IReadOnlyList<ControleCumulAffiche> ControlerCumulComptable(ResultatLmnpReel resultat)
    {
        var lignes = new List<ControleCumulAffiche>();
        for (var i = 0; i < Biens.Count; i++)
        {
            if (Biens[i].CumulComptable.Montant is not { } saisi)
            {
                continue;
            }

            var id = IdentifiantBien(i);
            var amortissements = resultat.Amortissements.Biens.First(b => string.Equals(b.Identifiant, id, StringComparison.Ordinal)).Immobilisations;
            var calcule = amortissements.Sum(a => a.CumulDebut);
            var ecart = Math.Round(calcule - saisi, 2, MidpointRounding.AwayFromZero);
            var moisAnnuites = amortissements.Where(a => a.DureeAnnees is > 0).Sum(a => a.Base / a.DureeAnnees!.Value) / 12m;
            var note = ecart == 0m ? string.Empty : Math.Abs(ecart) <= moisAnnuites ? NoteEcartFaible : NoteEcartImportant;
            var nom = Biens[i].Libelle.Texte.Trim();
            lignes.Add(new ControleCumulAffiche(nom, Formats.Euros(calcule), Formats.Euros(saisi), Formats.Euros(ecart), note));
        }

        return lignes;
    }

    private static IReadOnlyList<OrigineAffichee> Origines(IEnumerable<AmortissementDiffere> differes) => differes.Select(d => new OrigineAffichee(d.AnneeOrigine, Formats.Euros(d.Montant))).ToList();

    private ResultatBienAffiche AfficherBien(ResultatBienLmnp b)
    {
        var s = b.Suivi;
        var suivi = new SuiviDifferesAffiche(
            Formats.Euros(s.TotalStockDebut), Formats.Euros(s.DiffereExercice), Formats.Euros(s.TotalImputes), Formats.Euros(s.TotalEteint), Formats.Euros(s.TotalStockFin),
            new ListeAffichee<OrigineAffichee>(Origines(s.StockDebut)), new ListeAffichee<OrigineAffichee>(Origines(s.Imputes)), new ListeAffichee<OrigineAffichee>(Origines(s.Eteint)),
            new ListeAffichee<OrigineAffichee>(Origines(s.StockFin)), s.TotalStockFin);
        return new ResultatBienAffiche(
            b.Identifiant, b.Libelle, b.Titulaire, ChoixModuleLmnp.Libelle(b.Titulaire), Formats.Euros(b.Recettes), Formats.Euros(b.AutresCharges), Formats.Euros(b.ResultatComptable),
            Formats.Euros(b.Dotation), Formats.Euros(b.Plafond), Formats.Euros(b.DotationDeduite), Formats.Euros(b.DiffereExercice), Formats.Euros(b.TotalDifferesImputes),
            Formats.Euros(b.ResultatFiscal), Formats.Euros(b.CumulPratique), Formats.Euros(b.CumulAdmis), b.JoursLoues, b.EnCessationLocation, b.Cede, suivi);
    }

    private static ResultatTitulaireAffiche AfficherTitulaire(LiasseLmnp l, ResultatLmnpReel resultat)
    {
        var limite = resultat.Limites.FirstOrDefault(x => x.Titulaire == l.Titulaire);
        var e = l.Exactes;
        var a = l.Affectation;
        // L318 et L350 sont volontairement affichés deux fois : « Differe » (différé de l'exercice) = « Reintegration » (ligne 318), « DifferesImputes » (imputé) = « Deduction » (ligne 350) ;
        // deux libellés de l'écran (résultat par titulaire et liasse 2033-B) pour un même montant exact.
        return new ResultatTitulaireAffiche(
            l.Titulaire, ChoixModuleLmnp.Libelle(l.Titulaire), Formats.Euros(e.L218Recettes),
            Formats.Euros(e.L242AutresChargesExternes + e.L244ImpotsTaxes + e.L294ChargesFinancieres + e.FraisAcquisitionEnCharge + e.VncSorties), Formats.Euros(e.L254Dotations),
            Formats.Euros(e.L310ResultatComptable), Formats.Euros(limite?.Plafond ?? 0m), Formats.Euros(e.L254Dotations - e.L318Reintegration), Formats.Euros(e.L318Reintegration),
            Formats.Euros(e.L350Deduction), Formats.Euros(e.L318Reintegration), Formats.Euros(e.L350Deduction), Formats.Euros(l.Arrondies.ResultatFiscal), a.Case, Formats.Euros(a.Montant),
            a.Benefice, a.SoumisCotisationsSociales, a.RecettesAuDessusSeuil, e.L218Recettes, e.L242AutresChargesExternes + e.L244ImpotsTaxes + e.L294ChargesFinancieres + e.FraisAcquisitionEnCharge + e.VncSorties, e.L254Dotations,
            e.L254Dotations - e.L318Reintegration, limite?.Plafond ?? 0m, e.L318Reintegration, e.L350Deduction, a.Montant);
    }

    private static IReadOnlyList<Ligne2033CAffichee> Afficher2033C(Totaux2033C t) =>
    [
        Ligne("Terrains", t.Terrains), Ligne("Constructions", t.Constructions), Ligne("Agencements, installations, travaux", t.Agencements),
        Ligne("Autres immobilisations corporelles", t.AutresImmobilisationsCorporelles), Ligne("Total", t.Total),
    ];

    private static Ligne2033CAffichee Ligne(string libelle, LigneImmobilisations2033C l) => new(
        libelle, Formats.Euros(l.BrutDebut), Formats.Euros(l.Augmentations), Formats.Euros(l.Diminutions), Formats.Euros(l.BrutFin), Formats.Euros(l.AmortDebut),
        Formats.Euros(l.Dotations), Formats.Euros(l.AmortDiminutions), Formats.Euros(l.AmortFin));

    private RepriseAffichee AfficherReprise(ResultatLmnpReel resultat, RepriseLmnp r)
    {
        var anneeInitiale = r.Exercice - (int)_parametres.DureeReportAnnees.Valeur;
        var stocks = r.Stocks
            .Select(s => new StockBienAffiche(
                resultat.Biens.First(b => string.Equals(b.Identifiant, s.IdentifiantBien, StringComparison.Ordinal)).Libelle, new ListeAffichee<OrigineAffichee>(Origines(s.Stock)),
                Formats.Euros(s.Stock.Sum(d => d.Montant))))
            .ToList();
        var deficits = r.Deficits.ParAnnee.Select((m, i) => new DeficitAffiche("5G" + (char)('A' + i), anneeInitiale + i, Formats.Euros(m), m)).ToList();
        return new RepriseAffichee(
            r.Exercice, new ListeAffichee<StockBienAffiche>(stocks), new ListeAffichee<DeficitAffiche>(deficits), Formats.Euros(r.ResultatFoyer), Formats.Euros(r.DeficitsImputes),
            Formats.Euros(r.SoldePerdu), r.DeficitsImputes, r.SoldePerdu);
    }

    private string Alerte(LiasseLmnp l)
    {
        var cotisations = l.Affectation.SoumisCotisationsSociales;
        return $"Information : les recettes de {ChoixModuleLmnp.Libelle(l.Titulaire)} ({Formats.Euros(l.Exactes.L218Recettes)}) dépassent {Formats.Euros(_parametres.SeuilCotisationsSociales.Valeur)} ; " +
            "l'affiliation aux cotisations sociales des non-salariés dépend de la durée de location et de l'option du loueur (CSS art. L. 611-1, 6°) et le rattachement des recettes suit le choix saisi pour ce titulaire " +
            $"(actuellement : recettes {(cotisations ? "soumises" : "non soumises")} aux cotisations sociales, case {l.Affectation.Case}). Aucun effet sur le calcul.";
    }

    private ReprisePourIr Cases(ResultatLmnpReel resultat)
    {
        var valeurs = CasesReelBenefice.Concat(CasesReelDeficit).ToDictionary(c => c, _ => string.Empty, StringComparer.Ordinal);
        foreach (var l in resultat.Liasses.Where(l => l.Affectation.Montant > 0m))
        {
            valeurs[l.Affectation.Case] = l.Affectation.Montant.ToString("0", CultureInfo.InvariantCulture);
        }

        var cases = valeurs.Select(v => new CaseIr(v.Key, v.Value)).ToList();
        cases.AddRange(Deficits.Select(d => new CaseIr(d.Code, d.Montant.Entier is > 0 ? d.Montant.Entier.Value.ToString(CultureInfo.InvariantCulture) : string.Empty)));
        return new ReprisePourIr(cases);
    }
}

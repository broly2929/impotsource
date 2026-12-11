using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Optimiseur;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Modules;
using ImpotSource.Regles;

namespace ImpotSource.Presentation;

/// <summary>État du panneau de résultat.</summary>
public enum EtatCalcul
{
    /// <summary>La saisie comporte des erreurs ou des champs obligatoires vides : aucun résultat.</summary>
    Incomplet,

    /// <summary>La saisie est valide mais le moteur la refuse (message affiché).</summary>
    Refuse,

    /// <summary>Résultat à jour de la saisie.</summary>
    Calcule,
}

/// <summary>Groupe de champs d'une section de l'interface.</summary>
public sealed record GroupeChamps(SectionSaisie Section, string Titre, IReadOnlyList<ChampSaisie> Champs);

/// <summary>
/// ViewModel principal (D27) : sections de champs, recalcul automatique à chaque modification (moteur avec PAS, puis optimiseur), résultat détaillé, trace, variantes.
/// Saisie invalide : état « incomplet » et erreurs, jamais de résultat périmé. Refus du moteur (<see cref="ArgumentException"/>) : message affiché. Aucune règle
/// fiscale ici : tout montant vient du moteur ou de l'optimiseur.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ParametresFoyer _parametres;
    private readonly Func<EntreeOptimisation, ParametresFoyer, ResultatOptimisation> _optimiser;
    private readonly string _titreBase;
    private string _titreFenetre;
    private DocumentFoyer? _document;
    private readonly List<ISectionEnregistrable> _sections = [];
    private string _messageVariantes = string.Empty;
    private EtatCalcul _etat;
    private string _messageEtat = string.Empty;
    private string? _messageRefus;
    private IReadOnlyList<string> _messagesRefusMoteur = Array.Empty<string>();
    private ResultatDetaille? _resultat;
    private IReadOnlyList<LigneResultat> _lignes = Array.Empty<LigneResultat>();
    private IReadOnlyList<LigneTraceAffichee> _trace = Array.Empty<LigneTraceAffichee>();
    private IReadOnlyList<LigneResultat> _lignesCles = Array.Empty<LigneResultat>();
    private IReadOnlyList<LigneTraceAffichee> _traceImpot = Array.Empty<LigneTraceAffichee>();
    private IReadOnlyList<LigneTraceAffichee> _tracePas = Array.Empty<LigneTraceAffichee>();
    private IReadOnlyList<LigneVariante> _variantes = Array.Empty<LigneVariante>();
    private IReadOnlyList<EffetMarginalAffiche> _effets = Array.Empty<EffetMarginalAffiche>();

    /// <summary>ViewModel du millésime des revenus 2025 (imposition 2026).</summary>
    public MainViewModel()
        : this(FabriqueParametres.Foyer(2025))
    {
    }

    /// <param name="parametres">Paramètres du millésime ; ceux du prélèvement à la source sont obligatoires.</param>
    public MainViewModel(ParametresFoyer parametres)
        : this(parametres, ImpotSource.Optimiseur.Optimiseur.Optimiser)
    {
    }

    /// <param name="parametres">Paramètres du millésime ; ceux du prélèvement à la source sont obligatoires.</param>
    /// <param name="optimiser">Optimiseur appelé après le moteur ; injecté pour tester le refus de l'optimiseur seul (le moteur ayant accepté la saisie, l'optimiseur réel ne la refuse pas).</param>
    public MainViewModel(ParametresFoyer parametres, Func<EntreeOptimisation, ParametresFoyer, ResultatOptimisation> optimiser)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        ArgumentNullException.ThrowIfNull(optimiser);
        _optimiser = optimiser;
        if (parametres.Pas is null)
        {
            throw new ArgumentException("Les paramètres du prélèvement à la source sont obligatoires.", nameof(parametres));
        }

        _parametres = parametres;
        var annee = parametres.ReductionsCredits.AnneeRevenus;
        Formulaire = new FormulaireSaisie(annee);
        Millesime = string.Create(CultureInfo.InvariantCulture, $"Revenus {annee} — imposition {annee + 1}");
        _titreBase = InformationsApplication.Nom + " " + InformationsApplication.Version + " \u2014 " + Millesime;
        APropos = new APropos(Millesime);
        _titreFenetre = _titreBase;
        SectionFoyer = Groupe(SectionSaisie.Foyer, "Foyer");
        SectionRevenus = Groupe(SectionSaisie.Revenus, "Revenus");
        SectionLocationMeublee = Groupe(SectionSaisie.LocationMeublee, "Location meublée");
        SectionCharges = Groupe(SectionSaisie.Charges, "Charges");
        SectionReductionsCredits = Groupe(SectionSaisie.ReductionsCredits, "Réductions et crédits d'impôt");
        SectionPas = Groupe(SectionSaisie.Pas, "Prélèvement à la source");
        Sections = [SectionFoyer, SectionRevenus, SectionLocationMeublee, SectionCharges, SectionReductionsCredits, SectionPas];
        SectionVariantes = new GroupeChamps(SectionSaisie.Variantes, "Données pour les variantes", Formulaire.ChampsVariantes);
        Formulaire.SaisieModifiee += (_, _) => Recalculer();
        Recalculer();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Mention légale de SPEC § 1, à afficher en permanence (bandeau non masquable).</summary>
    public string MentionLegale => ImpotSource.Optimiseur.Optimiseur.MentionLegale;

    /// <summary>« Revenus 2025 — imposition 2026 ».</summary>
    public string Millesime { get; }

    /// <summary>Contenu de la fenêtre « À propos » (D30).</summary>
    public APropos APropos { get; }

    /// <summary>
    /// Titre de la fenêtre : « ImpotSource 0.39.0 — Revenus 2025 — imposition 2026 » (version : D30) ; avec un document attaché (<see cref="AttacherDocument"/>) : « foyer.impotsource* — ImpotSource 0.39.0 — … »
    /// (nom du fichier ou « Sans titre », suffixé d'un astérisque si la saisie est modifiée).
    /// </summary>
    public string TitreFenetre => _titreFenetre;

    /// <summary>Document courant (D28) ; null tant qu'<see cref="AttacherDocument"/> n'a pas été appelé.</summary>
    public DocumentFoyer? Document => _document;

    /// <summary>
    /// Attache l'enregistrement du foyer (D28) : stockage, protection du compte et dialogues fournis par App (ou des doubles en test), et presse-papiers pour l'empreinte anonymisée
    /// (D34 ; sans presse-papiers, « Copier » signale une erreur). Une seule fois.
    /// </summary>
    public DocumentFoyer AttacherDocument(IStockageFoyer stockage, IProtectionCompte compte, IDialogues dialogues, IPressePapiers? pressePapiers = null)
    {
        if (_document is not null)
        {
            throw new InvalidOperationException("Un document est déjà attaché.");
        }

        _document = new DocumentFoyer(this, stockage, compte, dialogues, pressePapiers);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Document)));
        return _document;
    }

    /// <summary>Sections de fichier fournies par les autres modules (D40, J19), dans l'ordre d'enregistrement.</summary>
    internal IReadOnlyList<ISectionEnregistrable> SectionsFichier => _sections;

    /// <summary>Enregistre la section d'un module dans le fichier du foyer (contenu 2 si elle n'est pas vide) ; avant <see cref="AttacherDocument"/>, clé unique.</summary>
    internal void EnregistrerSection(ISectionEnregistrable section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (_document is not null)
        {
            throw new InvalidOperationException("Les sections doivent être enregistrées avant l'attache du document.");
        }

        if (_sections.Any(s => string.Equals(s.CleSection, section.CleSection, StringComparison.Ordinal)))
        {
            throw new ArgumentException("Une section de même clé est déjà enregistrée.", nameof(section));
        }

        _sections.Add(section);
    }

    /// <summary>Année des revenus du formulaire.</summary>
    internal int AnneeRevenus => Formulaire.AnneeRevenus;

    /// <summary>Taux de la déduction forfaitaire des salaires du millésime, en pourcentage (0,10 donne 10) : seulement transmis au parcours par questions pour ses textes, jamais utilisé dans un calcul (D50).</summary>
    internal decimal TauxDeductionForfaitairePourcent => _parametres.RevenuImposable.TauxDeductionSalaires.Valeur * PourCent;

    private const decimal PourCent = 100m;

    /// <summary>Paramètres de la location meublée du millésime (ceux injectés, sinon ceux du millésime).</summary>
    internal ParametresLmnp ParametresLmnp => _parametres.Categories.Lmnp ?? FabriqueParametres.Lmnp(Formulaire.AnneeRevenus);

    /// <summary>Paramètres du millésime que l'adaptateur de l'avis d'impôt sur le revenu applique au détail des revenus (J54, étape 2a) : forfait de 10 %, micro-BIC, scolarité, quotient familial.</summary>
    internal Import.Avis.ParametresLectureAvis ParametresLectureAvis => Import.Avis.ParametresLectureAvis.De(_parametres, ParametresLmnp);

    internal void DefinirTitreDocument(string nom, bool modifie)
    {
        var titre = nom + (modifie ? "*" : string.Empty) + " \u2014 " + _titreBase;
        if (!string.Equals(titre, _titreFenetre, StringComparison.Ordinal))
        {
            _titreFenetre = titre;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TitreFenetre)));
        }
    }

    public FormulaireSaisie Formulaire { get; }

    /// <summary>Section « Foyer » (liaison nommée de la vue).</summary>
    public GroupeChamps SectionFoyer { get; }

    /// <summary>Section « Revenus ».</summary>
    public GroupeChamps SectionRevenus { get; }

    /// <summary>Section « Location meublée » (J15, D42) : cases 5N*, 5O*, 5P* et déficits 5GA à 5GJ de la 2042 C PRO.</summary>
    public GroupeChamps SectionLocationMeublee { get; }

    /// <summary>Section « Charges ».</summary>
    public GroupeChamps SectionCharges { get; }

    /// <summary>Section « Réductions et crédits d'impôt ».</summary>
    public GroupeChamps SectionReductionsCredits { get; }

    /// <summary>Section « Prélèvement à la source ».</summary>
    public GroupeChamps SectionPas { get; }

    /// <summary>Sections de saisie dans l'ordre de l'interface : foyer, revenus, location meublée, charges, réductions et crédits, PAS.</summary>
    public IReadOnlyList<GroupeChamps> Sections { get; }

    /// <summary>Champs d'alternatives de l'optimiseur.</summary>
    public GroupeChamps SectionVariantes { get; }

    /// <summary>En-tête de l'onglet « Foyer » de la vue experte (premier onglet, sélectionné par défaut).</summary>
    public const string OngletFoyer = "Foyer";

    /// <summary>En-tête de l'onglet « Revenus » de la vue experte.</summary>
    public const string OngletRevenus = "Revenus";

    /// <summary>En-tête de l'onglet « Location meublée » de la vue experte.</summary>
    public const string OngletLocationMeublee = "Location meublée";

    /// <summary>En-tête de l'onglet « Charges » de la vue experte.</summary>
    public const string OngletCharges = "Charges";

    /// <summary>En-tête de l'onglet « Réductions et crédits » de la vue experte.</summary>
    public const string OngletReductions = "Réductions et crédits";

    /// <summary>En-tête de l'onglet « Prélèvement à la source » de la vue experte.</summary>
    public const string OngletPas = "Prélèvement à la source";

    /// <summary>En-tête de l'onglet « Récapitulatif » de la vue experte.</summary>
    public const string OngletRecapitulatif = "Récapitulatif";

    /// <summary>En-tête de l'onglet « Variantes » de la vue experte (J47 : la tâche « Comparer des options » l'ouvre).</summary>
    public const string OngletVariantes = "Variantes";

    /// <summary>Onglets de la vue experte de l'IR que peut viser un renvoi (J50), dans l'ordre de l'écran ; source unique des en-têtes (un test les compare au XAML).</summary>
    public static IReadOnlyList<string> OngletsExperts { get; } = [OngletFoyer, OngletRevenus, OngletLocationMeublee, OngletCharges, OngletReductions, OngletPas, OngletRecapitulatif, OngletVariantes];

    private string _ongletActif = OngletFoyer;

    /// <summary>En-tête de l'onglet sélectionné de la vue experte de l'IR (lié à la sélection du TabControl, dans les deux sens) ; aucun calcul, non enregistré dans le fichier du foyer.</summary>
    public string OngletActif
    {
        get => _ongletActif;
        set
        {
            // Une sélection transitoirement nulle (liaison de sélection) est ignorée.
            if (value is null || string.Equals(_ongletActif, value, StringComparison.Ordinal))
            {
                return;
            }

            _ongletActif = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OngletActif)));
        }
    }

    public EtatCalcul Etat => _etat;

    public bool EstIncomplet => _etat == EtatCalcul.Incomplet;

    public bool EstRefuse => _etat == EtatCalcul.Refuse;

    public bool EstCalcule => _etat == EtatCalcul.Calcule;

    /// <summary>Message d'état du panneau de résultat : « Saisie incomplète… », « Calcul refusé : … » ou « Calcul à jour. ».</summary>
    public string MessageEtat => _messageEtat;

    /// <summary>Message du moteur si celui-ci refuse la saisie ; null sinon.</summary>
    public string? MessageRefus => _messageRefus;

    /// <summary>
    /// Textes des motifs typés du refus des plafonds d'épargne retraite (D51, J31 ; M3 seul, ou M1 puis M2), repris du moteur ; vide pour tout autre état ou refus. La présentation ne refait jamais la
    /// condition : le résultat en phrases affiche ces textes à la place de la phrase neutre.
    /// </summary>
    public IReadOnlyList<string> MessagesRefusMoteur => _messagesRefusMoteur;

    /// <summary>Erreurs de saisie (par champ dans <see cref="ChampSaisie.Erreur"/> ; liste globale ici).</summary>
    public IReadOnlyList<ErreurSaisie> Erreurs => Formulaire.Erreurs;

    /// <summary>Résultat détaillé ; null si la saisie est incomplète ou refusée.</summary>
    public ResultatDetaille? Resultat => _resultat;

    /// <summary>Résultat de la location meublée (résultat, assiette des PS, reports restants, alertes) ; null sans résultat ou sans case de location meublée saisie (J15, D42).</summary>
    public LmnpAffiche? Lmnp => _resultat?.Lmnp;

    /// <summary>Vrai si <see cref="Lmnp"/> est affiché.</summary>
    public bool AfficheLmnp => Lmnp is not null;

    /// <summary>Lignes du résultat détaillé ; vide sans résultat.</summary>
    public IReadOnlyList<LigneResultat> Lignes => _lignes;

    /// <summary>Trace formatée : impôt puis prélèvement à la source ; vide sans résultat.</summary>
    public IReadOnlyList<LigneTraceAffichee> Trace => _trace;

    /// <summary>Lignes clés du panneau de résultat (impôt net, prélèvements sociaux, RFR, taux de PAS, montant à payer, montant remboursé) ; vide sans résultat.</summary>
    public IReadOnlyList<LigneResultat> LignesCles => _lignesCles;

    /// <summary>
    /// Chiffres clés du bloc en tête de la colonne de droite (J45) : impôt net, taux de prélèvement, puis le montant remboursé s'il est non nul, sinon le montant à payer. Lecture seule : ce sont les lignes
    /// de <see cref="LignesCles"/> (mêmes montants et mêmes textes d'affichage ; libellés courts pour tenir dans le bloc), rien n'est recalculé ; vide sans résultat.
    /// </summary>
    public IReadOnlyList<LigneResultat> LignesEnTete
    {
        get
        {
            if (_lignesCles.Count == 0)
            {
                return Array.Empty<LigneResultat>();
            }

            var rembourse = _lignesCles.First(l => l.Cle == ClesResultat.MontantRembourse);
            var troisieme = rembourse.Valeur != decimal.Zero ? rembourse : _lignesCles.First(l => l.Cle == ClesResultat.MontantAPayer);
            var libelleTroisieme = rembourse.Valeur != decimal.Zero ? Libelles.ChiffresClesIrRemboursement : Libelles.ChiffresClesIrResteAPayer;
            return
            [
                _lignesCles.First(l => l.Cle == ClesResultat.ImpotNet) with { Libelle = Libelles.ChiffresClesIrImpotNet },
                _lignesCles.First(l => l.Cle == ClesResultat.TauxPas) with { Libelle = Libelles.ChiffresClesIrTauxPrelevement },
                troisieme with { Libelle = libelleTroisieme },
            ];
        }
    }

    /// <summary>Partie « impôt » de la trace ; vide sans résultat.</summary>
    public IReadOnlyList<LigneTraceAffichee> TraceImpot => _traceImpot;

    /// <summary>Partie « prélèvement à la source » de la trace ; vide sans résultat.</summary>
    public IReadOnlyList<LigneTraceAffichee> TracePas => _tracePas;

    /// <summary>Variantes classées par l'optimiseur ; vide sans résultat.</summary>
    public IReadOnlyList<LigneVariante> Variantes => _variantes;

    /// <summary>Effets marginaux, hors classement ; vide sans résultat.</summary>
    public IReadOnlyList<EffetMarginalAffiche> EffetsMarginaux => _effets;

    /// <summary>Message affiché dans l'onglet Variantes si l'optimiseur refuse les données d'alternatives ; vide sinon. Le résultat principal reste affiché.</summary>
    public string MessageVariantes => _messageVariantes;

    /// <summary>Regroupe plusieurs modifications de champs : un seul recalcul à la fin.</summary>
    public IDisposable GrouperModifications() => Formulaire.GrouperModifications();

    /// <summary>Recalcule à partir de la saisie courante ; appelé automatiquement à chaque modification.</summary>
    public void Recalculer()
    {
        if (!Formulaire.EstValide)
        {
            Appliquer(EtatCalcul.Incomplet, string.Create(CultureInfo.InvariantCulture, $"{Libelles.SaisieIncomplete} : corriger les champs signalés ({Formulaire.Erreurs.Count})."), null, null, null, string.Empty);
            return;
        }

        // Seule ArgumentException (et ses dérivées) est un refus de saisie par le moteur ; le try ne couvre que les appels du moteur, de sorte que toute exception de
        // la présentation (mise en forme, Ligne(cle), indexeur) ou tout autre type d'exception, défaut du moteur compris, se propage.
        Foyer foyer;
        ResultatImpotFoyer moteur;
        try
        {
            foyer = CorrespondanceFoyer.Construire(Formulaire, _parametres);
            moteur = ImpotFoyer.Calculer(foyer, _parametres);
        }
        catch (ArgumentException e)
        {
            var motifs = e is RefusEpargneRetraiteException r ? r.Motifs.Select(RefusEpargneRetraiteException.Texte).ToArray() : Array.Empty<string>();
            Appliquer(EtatCalcul.Refuse, "Calcul refusé : " + e.Message, e.Message, null, null, string.Empty, motifs);
            return;
        }

        // L'optimiseur a son propre refus (ArgumentException sur ses données d'alternatives) : le résultat principal reste affiché, les variantes sont vides et un
        // message est montré dans l'onglet Variantes. Son InvalidOperationException (situation saisie refusée) est inatteignable ici, le moteur ayant déjà accepté
        // la même situation : si elle survenait, ce serait un défaut, donc elle n'est pas interceptée.
        ResultatOptimisation? optimisation = null;
        var messageVariantes = string.Empty;
        try
        {
            optimisation = _optimiser(new EntreeOptimisation(foyer, CorrespondanceFoyer.Alternatives(Formulaire), null), _parametres);
        }
        catch (ArgumentException e)
        {
            messageVariantes = "Variantes indisponibles : " + e.Message;
        }

        Appliquer(EtatCalcul.Calcule, Libelles.CalculAJour, null, ResultatDetaille.Construire(moteur, _parametres.Categories.Lmnp), optimisation, messageVariantes);
    }

    private static readonly string[] LignesClesAffichees =
    [
        ClesResultat.ImpotNet, ClesResultat.PrelevementsSociaux, ClesResultat.Rfr, ClesResultat.TauxPas, ClesResultat.MontantAPayer, ClesResultat.MontantRembourse,
    ];

    private GroupeChamps Groupe(SectionSaisie section, string titre) => new(section, titre, Formulaire.Champs.Where(c => c.Section == section).ToList());

    private void Appliquer(EtatCalcul etat, string message, string? refus, ResultatDetaille? resultat, ResultatOptimisation? optimisation, string messageVariantes, IReadOnlyList<string>? messagesRefusMoteur = null)
    {
        _etat = etat;
        _messagesRefusMoteur = messagesRefusMoteur ?? Array.Empty<string>();
        _messageEtat = message;
        _messageRefus = refus;
        _messageVariantes = messageVariantes;
        _resultat = resultat;
        _lignes = resultat?.Lignes ?? Array.Empty<LigneResultat>();
        _trace = resultat?.Trace ?? Array.Empty<LigneTraceAffichee>();
        _lignesCles = resultat is null ? Array.Empty<LigneResultat>() : LignesClesAffichees.Select(resultat.Ligne).ToList();
        _traceImpot = _trace.Where(l => l.Section == SectionTrace.Impot).ToList();
        _tracePas = _trace.Where(l => l.Section == SectionTrace.PrelevementSource).ToList();
        _variantes = optimisation?.Variantes.Select((v, i) => LigneVariante.De(i + 1, v)).ToList() ?? new List<LigneVariante>();
        _effets = optimisation?.EffetsMarginaux.Select(EffetMarginalAffiche.De).ToList() ?? new List<EffetMarginalAffiche>();
        foreach (var nom in new[]
        {
            nameof(Etat), nameof(EstIncomplet), nameof(EstRefuse), nameof(EstCalcule), nameof(MessageEtat), nameof(MessageRefus), nameof(MessagesRefusMoteur), nameof(Erreurs), nameof(Resultat),
            nameof(Lignes), nameof(Lmnp), nameof(AfficheLmnp), nameof(LignesCles), nameof(LignesEnTete), nameof(Trace), nameof(TraceImpot), nameof(TracePas), nameof(Variantes), nameof(EffetsMarginaux), nameof(MessageVariantes),
        })
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
        }
    }
}

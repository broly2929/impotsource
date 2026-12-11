using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Logement proposé par le sélecteur du parcours : rang (à partir de un), libellé affiché, bien du module.</summary>
public sealed record LogementProposeLmnp(int Rang, string Libelle, BienSaisie Bien);

/// <summary>Partie d'une section propre à une personne (vous, conjoint ou partenaire, personnes à charge) : titre, questions, visible si l'une de ses questions l'est, groupe répétable éventuel (frais de l'activité), visible quand la porte est « oui ».</summary>
public sealed class PartieLmnp : INotifyPropertyChanged
{
    private readonly Func<bool>? _groupeVisible;
    private bool _visible;
    private bool _dernierGroupeVisible;

    internal PartieLmnp(string titre, IReadOnlyList<Question> questions, GroupeRepetable? groupe, Func<bool>? groupeVisible)
    {
        Titre = titre;
        Questions = questions;
        Groupe = groupe;
        _groupeVisible = groupeVisible;
        _visible = questions.Any(q => q.Visible);
        _dernierGroupeVisible = GroupeVisible;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Titre { get; }

    public IReadOnlyList<Question> Questions { get; }

    /// <summary>Vrai si l'une des questions de la partie est affichée.</summary>
    public bool Visible => Questions.Any(q => q.Visible);

    public GroupeRepetable? Groupe { get; }

    /// <summary>Vrai si le groupe répétable est affiché (la porte de la partie est « oui »).</summary>
    public bool GroupeVisible => _groupeVisible?.Invoke() ?? false;

    internal void Actualiser()
    {
        if (Visible != _visible)
        {
            _visible = Visible;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Visible)));
        }

        if (GroupeVisible != _dernierGroupeVisible)
        {
            _dernierGroupeVisible = GroupeVisible;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(GroupeVisible)));
        }
    }
}

/// <summary>
/// Parcours par questions du module « Location meublée » (D50, J32) : régime de chaque personne (aucun, régime simplifié, réel calculé par ImpotSource, réel déjà calculé), loyers et résultat déjà calculé écrits dans les cases de l'impôt sur le revenu
/// au travers de l'interface neutre fournie par la coquille, questions par logement (le « logement affiché » du sélecteur) pour les loyers, les charges, les achats et les cas particuliers, frais de l'activité, déficits des années passées.
/// Il lit et écrit le texte des champs du module (une seule saisie partagée avec la vue experte) ; le champ reste seul juge de la validité. Il ne calcule rien, ne porte aucune constante fiscale (les années viennent du module, donc des paramètres du
/// millésime) et ne pose aucune question selon un âge, un seuil ou un montant. Un régime est exclusif par personne ; ce que la vue experte a saisi hors du parcours (valeur locative, dates de sortie, immobilisations supplémentaires, colonne
/// mêlant régime simplifié et réel, 5EY, 5FY, 5GY…) est affiché en lecture seule et jamais effacé par une question, sauf par les portes avec confirmation.
/// </summary>
public sealed class ParcoursLmnp : ParcoursBase
{
    /// <summary>Titre de l'écran du renvoi : ce que le parcours ne demande pas.</summary>
    public const string TitreRenvoi = "Ce que ce parcours ne demande pas";

    /// <summary>Titre de l'écran de la lecture seule (même texte que les parcours de l'IR et de la taxe foncière).</summary>
    public const string TitreLectureSeule = "Saisies faites dans la vue experte";

    /// <summary>Titre du glossaire repliable.</summary>
    public const string TitreGlossaire = "Glossaire";

    /// <summary>Libellé affiché pour une réponse vide (régime d'une colonne mixte).</summary>
    public const string LibelleSansReponse = "Sans réponse";

    /// <summary>Libellé du bouton de reprise dans l'impôt sur le revenu (même commande que le module).</summary>
    public const string LibelleReprise = TextesParcoursLmnp.LibelleReprise;

    /// <summary>Mention de l'option des frais d'achat (A4), placée en tête de la section des achats.</summary>
    public const string MentionPourTousLesLogements = "(pour tous vos logements)";

    private const string LibelleSansNom = "Logement sans nom";

    private readonly ModuleLmnp _module;
    private readonly string _annee;
    private readonly string _avant;
    private readonly string _apres;
    private readonly List<GroupeRepetable> _groupes = [];
    private bool _aideIntroductionDepliee;
    private string _dernierMessageSansLogement = string.Empty;
    private string _dernierLogement = string.Empty;
    private string _dernierEtat = string.Empty;

    /// <param name="module">Module dont les champs sont lus et écrits ; fournit l'année des revenus du millésime.</param>
    /// <param name="ir">Saisie de l'impôt sur le revenu fournie par la coquille (cases du régime simplifié et du réel déjà calculé, couple).</param>
    public ParcoursLmnp(ModuleLmnp module, ISaisieParcours ir)
        : base(new SaisieLmnp(module ?? throw new ArgumentNullException(nameof(module)), ir), DefinitionsParcoursLmnp.Sections(module), [], GlossaireLmnp.Construire())
    {
        _module = module;
        _annee = module.Exercice.ToString(CultureInfo.InvariantCulture);
        _avant = (module.Exercice - 1).ToString(CultureInfo.InvariantCulture);
        _apres = (module.Exercice + 1).ToString(CultureInfo.InvariantCulture);
        Logiciel.Confirmer = ConfirmerEffacement;
        AutresCharges = new GroupeRepetable(this, DefinitionsParcoursLmnp.AutresCharges(module), new SourceChargesLogement(Logiciel));
        Differes = new GroupeRepetable(this, DefinitionsParcoursLmnp.Differes(module), new SourceDifferesLogement(Logiciel));
        _groupes.Add(AutresCharges);
        _groupes.Add(Differes);
        foreach (var c in IdsColonne.Toutes)
        {
            _groupes.Add(new GroupeRepetable(this, DefinitionsParcoursLmnp.FraisActivite(module, c), new SourceFraisTitulaire(Logiciel, c.Colonne)));
        }

        PartiesRegimes = Parties(c => [c.A1, c.A2, c.A2c, c.A3], null);
        PartiesMicro = Parties(c => c.Micro, null);
        PartiesReelCalcule = Parties(c => c.Calcule, null);
        PartiesFrais = Parties(c => [c.A5, c.A5a], c => this[c.A5.ToString()].Reponse == "oui");
        foreach (var id in new[] { nameof(IdQuestionLmnp.I6), nameof(IdQuestionLmnp.I24), nameof(IdQuestionLmnp.I8), nameof(IdQuestionLmnp.I11), nameof(IdQuestionLmnp.I13b) })
        {
            this[id].DefinirComplement(() => DeductionDureePour(id));
        }

        _dernierLogement = Libelles();
        Actualiser();
    }

    private SaisieLmnp Logiciel => (SaisieLmnp)Saisie;

    private IReadOnlyList<PartieLmnp> Parties(Func<IdsColonne, IEnumerable<IdQuestionLmnp>> ids, Func<IdsColonne, bool>? groupeVisible) =>
        [.. IdsColonne.Toutes.Select(c => new PartieLmnp(
            DefinitionsParcoursLmnp.TitrePartie(c.Colonne), [.. ids(c).Select(i => this[i.ToString()])],
            groupeVisible is null ? null : _groupes.First(g => g.Id == c.A5.ToString()), groupeVisible is null ? null : () => groupeVisible(c)))];

    // --- Introduction, renvoi, reprise -------------------------------------------------------------------------------------------------------------------

    /// <summary>Introduction du parcours.</summary>
    public string Introduction => TextesParcoursLmnp.Introduction;

    /// <summary>Aide de l'introduction.</summary>
    public string AideIntroduction => TextesParcoursLmnp.AideIntroduction;

    /// <summary>Vrai si l'aide de l'introduction est dépliée (état de session de l'écran, jamais enregistré) ; modifiable : le bouton « ? » (ToggleButton) y est lié en TwoWay, la notification n'a lieu qu'au changement (J49).</summary>
    public bool AideIntroductionDepliee
    {
        get => _aideIntroductionDepliee;
        set
        {
            if (_aideIntroductionDepliee == value)
            {
                return;
            }

            _aideIntroductionDepliee = value;
            Notifier(nameof(AideIntroductionDepliee));
        }
    }

    /// <summary>Nom accessible du bouton « ? » de l'introduction : « Aide : » suivi de l'introduction.</summary>
    public string NomAccessibleAideIntroduction => "Aide : " + Introduction;

    /// <summary>Déplie ou replie l'aide de l'introduction.</summary>
    public void BasculerAideIntroduction() => AideIntroductionDepliee = !_aideIntroductionDepliee;

    /// <summary>Texte d'accompagnement du bouton « Reprendre dans l'impôt sur le revenu » du module.</summary>
    public string TexteReprise => TextesParcoursLmnp.TexteReprise;

    /// <summary>Renvoi de fin de parcours : ce que le parcours ne demande pas, à saisir dans la vue experte.</summary>
    public string Renvoi => TextesParcoursLmnp.Renvoi;

    /// <summary>Renvoi en trois segments (J50) : texte, lien « la vue experte », texte ; remis bout à bout ils redonnent <see cref="Renvoi"/>.</summary>
    public TexteAvecLiens SegmentsRenvoi { get; } = TexteAvecLiens.Decouper(TextesParcoursLmnp.Renvoi, "la vue experte");

    /// <summary>Destination du lien : la vue experte de la location meublée, onglet « Logements » (tout ce que le parcours ne demande pas s'y saisit).</summary>
    public DestinationRenvoi DestinationVueExperte { get; } = new(ModuleLmnp.IdentifiantLmnp, VueRenvoi.Experte, "Logements");

    // --- Passe B : ce que la vue lit ------------------------------------------------------------------------------------------------------------------

    /// <summary>Titre de la zone du sélecteur de logement.</summary>
    public string TitreSelecteur => TextesParcoursLmnp.TitreSelecteur;

    public SectionParcours SectionRegimes => Section(nameof(IdSectionLmnp.Regimes));

    public SectionParcours SectionMicro => Section(nameof(IdSectionLmnp.Micro));

    public SectionParcours SectionReelCalcule => Section(nameof(IdSectionLmnp.ReelCalcule));

    public SectionParcours SectionLocation => Section(nameof(IdSectionLmnp.Location));

    public SectionParcours SectionCharges => Section(nameof(IdSectionLmnp.Charges));

    public SectionParcours SectionBien => Section(nameof(IdSectionLmnp.Bien));

    public SectionParcours SectionFrais => Section(nameof(IdSectionLmnp.Frais));

    public SectionParcours SectionCasParticuliers => Section(nameof(IdSectionLmnp.CasParticuliers));

    /// <summary>Parties par personne des quatre sections qui en ont (régimes, régime simplifié, réel déjà calculé, frais de l'activité), dans l'ordre des personnes.</summary>
    public IReadOnlyList<PartieLmnp> Parties(IdSectionLmnp section) => section switch
    {
        IdSectionLmnp.Regimes => PartiesRegimes,
        IdSectionLmnp.Micro => PartiesMicro,
        IdSectionLmnp.ReelCalcule => PartiesReelCalcule,
        IdSectionLmnp.Frais => PartiesFrais,
        _ => [],
    };

    public IReadOnlyList<PartieLmnp> PartiesRegimes { get; private set; } = [];

    public IReadOnlyList<PartieLmnp> PartiesMicro { get; private set; } = [];

    public IReadOnlyList<PartieLmnp> PartiesReelCalcule { get; private set; } = [];

    public IReadOnlyList<PartieLmnp> PartiesFrais { get; private set; } = [];

    /// <summary>Vrai si une question de la section « Vos loyers au régime simplifié » est affichée.</summary>
    public bool MicroVisible => PartiesMicro.Any(p => p.Visible);

    public bool ReelCalculeVisible => PartiesReelCalcule.Any(p => p.Visible);

    public bool FraisVisible => PartiesFrais.Any(p => p.Visible);

    /// <summary>Vrai si la section des cas particuliers est proposée (une personne a un régime).</summary>
    public bool CasParticuliersVisible => QuestionsCasAvant.Any(q => q.Visible);

    /// <summary>Vrai si une personne a répondu « régime réel » : la zone du sélecteur et les sections de logement sont proposées.</summary>
    public bool SelecteurVisible => IdsColonne.Toutes.Any(c => Logiciel.Regime(c.Colonne) == RegimeLmnp.Reel);

    /// <summary>Vrai si le groupe des autres charges est affiché (C6 est « oui »).</summary>
    public bool AutresChargesVisible => this[nameof(IdQuestionLmnp.C6)].Reponse == "oui";

    /// <summary>Vrai si le groupe des amortissements différés est affiché (P2 est « oui »).</summary>
    public bool DifferesVisible => this[nameof(IdQuestionLmnp.P2)].Reponse == "oui";

    /// <summary>Libellé du logement affiché (libellé de repli sans nom) ; vide sans logement.</summary>
    public string LibelleLogementAffiche => Logiciel.Logement is { } b ? Libelle(b, _module.Biens.IndexOf(b) + 1) : string.Empty;

    /// <summary>Question P0 (cas particuliers), avant les questions du logement.</summary>
    public IReadOnlyList<Question> QuestionsCasAvant => Questions.Where(q => q.Id == nameof(IdQuestionLmnp.P0)).ToList();

    /// <summary>Questions du logement affiché dans les cas particuliers : vente (P1, P1a) et amortissements mis de côté (P2).</summary>
    public IReadOnlyList<Question> QuestionsCasLogement => Questions.Where(q => q.Id is nameof(IdQuestionLmnp.P1) or nameof(IdQuestionLmnp.P1a) or nameof(IdQuestionLmnp.P2)).ToList();

    /// <summary>Déficits des années passées (P3 et P3a à P3j).</summary>
    public IReadOnlyList<Question> QuestionsCasApres => SectionCasParticuliers.Questions.Where(q => q.Id != nameof(IdQuestionLmnp.P0) && !QuestionsCasLogement.Contains(q)).ToList();

    // --- Sélecteur de logement ---------------------------------------------------------------------------------------------------------------------------

    public string LibelleSelecteur => TextesParcoursLmnp.LibelleSelecteur;

    public string LibelleAjouterLogement => TextesParcoursLmnp.LibelleAjouterLogement;

    public string LibelleSupprimerLogement => TextesParcoursLmnp.LibelleSupprimerLogement;

    /// <summary>Phrase sous le message « sans logement » (J46) : renvoie au bouton d'import de la barre du module ; vide quand le message l'est.</summary>
    public string PhraseImportSansLogement => MessageSansLogement.Length > 0 ? TextesParcoursLmnp.PhraseImportSansLogement : string.Empty;

    /// <summary>Message affiché quand une personne a répondu « régime réel » et qu'aucun logement n'existe ; vide sinon.</summary>
    public string MessageSansLogement =>
        Logiciel.Logement is null && IdsColonne.Toutes.Any(c => Logiciel.Regime(c.Colonne) == RegimeLmnp.Reel) ? TextesParcoursLmnp.MessageSansLogement : string.Empty;

    /// <summary>Logements du module (libellé de repli « Logement sans nom », suivi du rang, pour un logement sans nom).</summary>
    public IReadOnlyList<LogementProposeLmnp> Logements => [.. _module.Biens.Select((b, i) => new LogementProposeLmnp(i + 1, Libelle(b, i + 1), b))];

    /// <summary>Logement affiché : celui des questions de logement ; nul sans logement.</summary>
    public BienSaisie? LogementAffiche => Logiciel.Logement;

    /// <summary>Rang (à partir de zéro) du logement affiché ; -1 sans logement.</summary>
    public int IndexLogementAffiche => Logiciel.Logement is { } b ? _module.Biens.IndexOf(b) : -1;

    /// <summary>Confirmation de la suppression d'un logement (texte du rapport) fournie par la coquille ; sans dialogue, la suppression est refusée.</summary>
    public Func<string, bool>? ConfirmationSuppression { get; set; }

    /// <summary>Texte de la confirmation de suppression du logement affiché ; vide sans logement.</summary>
    public string TexteConfirmationSuppression =>
        Logiciel.Logement is { } b ? TextesParcoursLmnp.ConfirmationSuppression.Replace(TextesParcoursLmnp.MarqueurLibelle, Libelle(b, _module.Biens.IndexOf(b) + 1), StringComparison.Ordinal) : string.Empty;

    /// <summary>Affiche le logement de ce rang (à partir de zéro) ; un rang inconnu est ignoré.</summary>
    public void AfficherLogement(int index)
    {
        if (index < 0 || index >= _module.Biens.Count)
        {
            return;
        }

        var bien = _module.Biens.ElementAt(index);
        if (ReferenceEquals(bien, Logiciel.Logement))
        {
            return;
        }

        Logiciel.Logement = bien;
        OublierSessionsDeLogement();
        Actualiser();
    }

    /// <summary>Ajoute un logement au nom de la première personne au régime réel (déclarant 1 sinon) et l'affiche.</summary>
    public BienSaisie? AjouterLogement()
    {
        var colonne = IdsColonne.Toutes.Select(c => c.Colonne).FirstOrDefault(c => Logiciel.Regime(c) == RegimeLmnp.Reel);
        BienSaisie bien;
        using (Logiciel.GrouperModifications())
        {
            bien = _module.AjouterBien();
            if (colonne is not null)
            {
                bien.TitulaireCode = colonne.Titulaire;
            }
        }

        Logiciel.Logement = bien;
        OublierSessionsDeLogement();
        Actualiser();
        return bien;
    }

    /// <summary>Supprime le logement affiché, avec tout ce qui est saisi pour lui, après confirmation ; faux si refusé, sans dialogue ou sans logement.</summary>
    public bool SupprimerLogementAffiche()
    {
        if (Logiciel.Logement is not { } bien || ConfirmationSuppression is not { } confirmer || !confirmer(TexteConfirmationSuppression))
        {
            return false;
        }

        var retire = _module.SupprimerBien(bien);
        Logiciel.Logement = _module.Biens.FirstOrDefault();
        OublierSessionsDeLogement();
        Actualiser();
        return retire;
    }

    /// <summary>Les portes « vente », « travaux » et « autres immobilisations du bilan » répondent « oui » sans case par un état de session : il ne suit pas le logement affiché.</summary>
    private void OublierSessionsDeLogement()
    {
        foreach (var id in new[] { nameof(IdQuestionLmnp.P1), nameof(IdQuestionLmnp.I13), nameof(IdQuestionLmnp.I25) })
        {
            this[id].OublierSession();
        }
    }

    // --- Groupes répétables -----------------------------------------------------------------------------------------------------------------------------

    /// <summary>Groupes répétables : autres charges du logement affiché, amortissements différés du logement affiché, puis frais de l'activité de chaque personne.</summary>
    public IReadOnlyList<GroupeRepetable> Groupes => _groupes;

    /// <summary>Autres charges du logement affiché (C6a à C6c).</summary>
    public GroupeRepetable AutresCharges { get; }

    /// <summary>Amortissements différés du logement affiché (P2a, P2b).</summary>
    public GroupeRepetable Differes { get; }

    /// <summary>Frais de l'activité d'une personne (colonne N, O ou P ; A5xb à A5xd).</summary>
    public GroupeRepetable FraisActivite(string colonne) => _groupes.First(g => g.Id == IdsColonne.Toutes.First(c => c.Colonne.Nom == colonne).A5.ToString());

    /// <summary>Zone « Je n'ai pas la durée » de la question de durée (I6, I8, I11, I13b, I24) : celle de l'immobilisation concernée du logement affiché ; nulle si elle n'existe pas encore.</summary>
    public DeductionDuree? DeductionDureePour(string idQuestion) => idQuestion switch
    {
        nameof(IdQuestionLmnp.I6) or nameof(IdQuestionLmnp.I24) => Logiciel.Immobilisation("Construction", false)?.DeductionDuree,
        nameof(IdQuestionLmnp.I8) => Logiciel.Immobilisation("AgencementsTravaux", false)?.DeductionDuree,
        nameof(IdQuestionLmnp.I11) => Logiciel.Immobilisation("Mobilier", false)?.DeductionDuree,
        nameof(IdQuestionLmnp.I13b) => Logiciel.Immobilisation("AgencementsTravaux", true)?.DeductionDuree,
        _ => null,
    };

    // --- Socle -----------------------------------------------------------------------------------------------------------------------------------------------

    private bool ConfirmerEffacement(IReadOnlyList<ChangementCaseIr> changements) => Confirmation is { } confirmer && confirmer(changements);

    /// <summary>Un régime ne se partage pas : « réel » et « réel déjà calculé » s'excluent d'une personne à l'autre.</summary>
    protected override IReadOnlyList<OptionChoix> OptionsProposees(Question question, IReadOnlyList<OptionChoix> options)
    {
        var colonne = IdsColonne.Toutes.FirstOrDefault(c => question.Id == c.A1.ToString());
        if (colonne is null)
        {
            return options;
        }

        var autres = IdsColonne.Toutes.Where(c => c != colonne).Select(c => Logiciel.Regime(c.Colonne)).ToList();
        var courant = Logiciel.Regime(colonne.Colonne);
        return [.. options.Where(o => o.Valeur == courant || (!(o.Valeur == RegimeLmnp.ReelCalcule && autres.Contains(RegimeLmnp.Reel)) && !(o.Valeur == RegimeLmnp.Reel && autres.Contains(RegimeLmnp.ReelCalcule))))];
    }

    protected override void ApresActualisation()
    {
        foreach (var g in _groupes)
        {
            g.Actualiser();
        }

        var message = MessageSansLogement;
        if (!string.Equals(message, _dernierMessageSansLogement, StringComparison.Ordinal))
        {
            _dernierMessageSansLogement = message;
            Notifier(nameof(MessageSansLogement));
            Notifier(nameof(PhraseImportSansLogement));
        }

        foreach (var partie in PartiesRegimes.Concat(PartiesMicro).Concat(PartiesReelCalcule).Concat(PartiesFrais))
        {
            partie.Actualiser();
        }

        var etat = string.Join("|", new[] { MicroVisible, ReelCalculeVisible, FraisVisible, CasParticuliersVisible, SelecteurVisible, AutresChargesVisible, DifferesVisible }.Select(b => b ? "oui" : "non")) + LibelleLogementAffiche;
        if (!string.Equals(etat, _dernierEtat, StringComparison.Ordinal))
        {
            _dernierEtat = etat;
            foreach (var nom in new[] { nameof(MicroVisible), nameof(ReelCalculeVisible), nameof(FraisVisible), nameof(CasParticuliersVisible), nameof(SelecteurVisible), nameof(AutresChargesVisible), nameof(DifferesVisible), nameof(LibelleLogementAffiche) })
            {
                Notifier(nom);
            }
        }

        var libelles = Libelles();
        if (!string.Equals(libelles, _dernierLogement, StringComparison.Ordinal))
        {
            _dernierLogement = libelles;
            Notifier(nameof(Logements));
            Notifier(nameof(LogementAffiche));
            Notifier(nameof(IndexLogementAffiche));
            Notifier(nameof(TexteConfirmationSuppression));
        }
    }

    private string Libelles() => string.Join("|", Logements.Select(l => l.Libelle)) + "#" + IndexLogementAffiche.ToString(CultureInfo.InvariantCulture);

    private static string Libelle(BienSaisie bien, int rang) =>
        bien.Libelle.Texte.Trim() is { Length: > 0 } nom ? nom : LibelleSansNom + " " + rang.ToString(CultureInfo.InvariantCulture);

    /// <summary>Désignation d'une case dans la confirmation : le libellé de la case de l'impôt ou du module.</summary>
    protected override string Designation(IChampParcours champ) => champ.Libelle;

    // --- Lecture seule -----------------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Lecture seule : tout ce que la vue experte a saisi et que les questions ne montrent pas (une phrase par donnée) : colonne mêlant régime simplifié et réel (cases de l'impôt), cases refusées par le moteur, valeur de l'occupation privée,
    /// logement loué aucun jour de l'année, dates de sortie, immobilisations supplémentaires, dates de mise en service différentes, comptabilité super simplifiée. Les autres champs sont demandés par les questions.
    /// </summary>
    protected override IReadOnlyList<ElementLectureSeule> ConstruireLectureSeule(IReadOnlyList<IChampParcours> remplis)
    {
        var saisie = (SaisieLmnp)Saisie;
        var elements = new List<ElementLectureSeule>();
        string Valeur(IChampParcours c) => c.Coche ? Cochee : ValidationSaisie.Normaliser(c.Texte);

        void Ir(IChampParcours c) => elements.Add(new ElementLectureSeule(c.Code, c.Libelle, Valeur(c), "Renseigné dans la vue experte : " + c.Libelle + " (case " + c.Code + ") : " + Valeur(c)));

        foreach (var colonne in ColonneLmnp.Toutes.Where(saisie.Mixte))
        {
            foreach (var c in saisie.CasesRemplies(colonne.Micro.Concat(colonne.Calcule)))
            {
                Ir(saisie[c]);
            }
        }

        foreach (var c in new[] { "5EY", "5FY", "5GY" }.Select(code => saisie[code]).Where(c => !c.EstVide))
        {
            Ir(c);
        }

        var forme = TextesParcoursLmnp.FormeLectureSeule;
        void Module(string code, string logement, string nom, string valeur) =>
            elements.Add(new ElementLectureSeule(code, nom, valeur, forme.Replace("{libellé}", logement, StringComparison.Ordinal).Replace("{nom du champ}", nom, StringComparison.Ordinal).Replace("{valeur}", valeur, StringComparison.Ordinal)));

        foreach (var (bien, rang) in saisie.Module.Biens.Select((b, i) => (b, i + 1)))
        {
            var nom = Libelle(bien, rang);
            if (bien.NonLoueSurExercice)
            {
                Module("logement.non-loue", nom, "loué aucun jour de l'année", Cochee);
            }

            if (!bien.ValeurLocative.EstVide)
            {
                Module("logement.valeur-locative", nom, "valeur des périodes où vous occupez vous-même le logement (occupation privée)", ValidationSaisie.Normaliser(bien.ValeurLocative.Texte));
            }

            var premieres = new HashSet<ImmobilisationSaisie>();
            foreach (var natureCode in new[] { "Terrain", "Construction", "AgencementsTravaux", "Mobilier" })
            {
                var deja = bien.Immobilisations.Where(i => i.NatureCode == natureCode).ToList();
                foreach (var i in deja.Take(natureCode == "AgencementsTravaux" ? 1 + 1 : 1))
                {
                    premieres.Add(i);
                }
            }

            foreach (var i in bien.Immobilisations)
            {
                if (!premieres.Contains(i))
                {
                    Module("logement.immobilisation", nom, "immobilisation supplémentaire « " + i.Libelle.Texte.Trim() + " »", string.Concat(ValidationSaisie.Normaliser(i.Valeur.Texte), ", durée ", ValidationSaisie.Normaliser(i.DureeAnnees.Texte), " ans, mise en service le ", ValidationSaisie.Normaliser(i.MiseEnService.Texte)));
                }

                if (!i.Sortie.EstVide)
                {
                    Module("logement.sortie", nom, "date de sortie de l'immobilisation « " + i.Libelle.Texte.Trim() + " »", ValidationSaisie.Normaliser(i.Sortie.Texte));
                }
            }

            var origines = new[] { ("Terrain", "du terrain"), ("Construction", "de la construction"), ("AgencementsTravaux", "des agencements") }
                .Select(n => (Immobilisation: bien.Immobilisations.FirstOrDefault(i => i.NatureCode == n.Item1), Nom: n.Item2)).Where(o => o.Immobilisation is not null).ToList();
            if (origines.Select(o => ValidationSaisie.Normaliser(o.Immobilisation!.MiseEnService.Texte)).Distinct(StringComparer.Ordinal).Count() > 1)
            {
                foreach (var o in origines)
                {
                    Module("logement.mise-en-service", nom, "date de mise en service " + o.Nom, ValidationSaisie.Normaliser(o.Immobilisation!.MiseEnService.Texte));
                }
            }
        }

        if (saisie.Module.ComptabiliteSuperSimplifiee)
        {
            elements.Add(new ElementLectureSeule("comptabilite-super-simplifiee", "Comptabilité super simplifiée", Cochee, forme.Replace("logement « {libellé} », ", string.Empty, StringComparison.Ordinal).Replace("{nom du champ}", "comptabilité super simplifiée", StringComparison.Ordinal).Replace("{valeur}", Cochee, StringComparison.Ordinal)));
        }

        return elements;
    }
}

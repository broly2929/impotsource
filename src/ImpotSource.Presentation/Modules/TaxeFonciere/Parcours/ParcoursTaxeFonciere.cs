using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

/// <summary>
/// Parcours par questions du module « Taxe foncière » (D50, J31) : lire l'avis (T1 à T11), puis décrire sa situation (S1 à S7b, facultative). Il lit et écrit le texte des champs du module (une seule saisie partagée avec
/// la vue experte) ; le champ du module reste seul juge de la validité et son message d'erreur est affiché. Il ne calcule rien (le module recalcule à chaque modification), ne porte aucune constante fiscale (l'année des revenus,
/// l'année de la taxe et la date d'appréciation lui sont fournies par le module, depuis les paramètres du millésime) et ne pose aucune question selon un âge ou un seuil. Ce qui est saisi dans la vue experte sur une case que le
/// parcours ne demande pas (base de la taxe des ordures lue, part incitative, cinq premières années, maintien) est affiché en lecture seule et jamais effacé par une question, sauf par la réponse « non » à T5, qui efface après
/// confirmation toutes les cases de la taxe d'enlèvement des ordures ménagères (le maintien n'est effacé par aucune question) ; la valeur locative cadastrale, qui n'est jamais enregistrée, reste dans la vue experte.
/// Aucun code de case n'est affiché : ni dans les questions, ni dans la lecture seule, ni dans la confirmation d'effacement.
/// </summary>
public sealed class ParcoursTaxeFonciere : ParcoursBase
{
    private static readonly string[] Mois = ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    private static readonly string[] CodesMaintien = ["situation.maintien-origine", "situation.maintien-annee"];

    /// <summary>Titre de l'écran du renvoi : ce que le parcours ne demande pas.</summary>
    public const string TitreRenvoi = "Ce que ce parcours ne demande pas";

    /// <summary>Titre de l'écran de la lecture seule (même texte que le parcours de l'IR).</summary>
    public const string TitreLectureSeule = "Saisies faites dans la vue experte";

    /// <summary>Titre du glossaire repliable (même texte que le parcours de l'IR).</summary>
    public const string TitreGlossaire = "Glossaire";

    /// <summary>Libellé du choix vide de la question S4 (l'occupation) : il vide la liste du module.</summary>
    public const string LibelleSansReponse = DefinitionsParcoursTaxeFonciere.LibelleSansReponse;

    /// <summary>Libellé du bouton « Reprendre de l'impôt sur le revenu » (celui du bouton de la vue experte ; même commande du module).</summary>
    public const string LibelleReprise = "Reprendre de l'impôt sur le revenu";

    private readonly string _annee;
    private bool _aideIntroductionDepliee;
    private string _dernierMessageSansAvis = string.Empty;

    /// <param name="module">Module dont les champs sont lus et écrits ; fournit l'année des revenus, l'année de la taxe et la date d'appréciation du millésime.</param>
    public ParcoursTaxeFonciere(ModuleTaxeFonciere module)
        : this(module ?? throw new ArgumentNullException(nameof(module)), Annee(module.AnneeRevenus), Annee(module.AnneeImposition), DateLongue(module.DateAppreciation))
    {
    }

    private ParcoursTaxeFonciere(ModuleTaxeFonciere module, string annee, string taxe, string date)
        : base(new SaisieTaxeFonciere(module), DefinitionsParcoursTaxeFonciere.Injecter(DefinitionsParcoursTaxeFonciere.Sections(), annee, taxe, date), [], GlossaireTaxeFonciere.Construire())
    {
        _annee = annee;
    }

    /// <summary>Section « Lire votre avis de taxe foncière » : T1 à T11.</summary>
    public SectionParcours SectionAvis => Section(nameof(IdSectionTaxeFonciere.Avis));

    /// <summary>Section « Votre situation » : S1 à S7b, facultative et toujours proposée.</summary>
    public SectionParcours SectionSituation => Section(nameof(IdSectionTaxeFonciere.Situation));

    /// <summary>Questions de la section « Votre situation » qui précèdent le bouton de reprise : S1 à S5a.</summary>
    public IReadOnlyList<Question> QuestionsSituation => SectionSituation.Questions.Where(q => !EstFoyerFiscal(q)).ToList();

    /// <summary>Questions de la section « Votre situation » qui suivent le bouton de reprise : le revenu fiscal de référence et le nombre de parts (S7a, S7b).</summary>
    public IReadOnlyList<Question> QuestionsFoyerFiscal => SectionSituation.Questions.Where(EstFoyerFiscal).ToList();

    /// <summary>Introduction de la section « Votre situation » : deux phrases.</summary>
    public IReadOnlyList<string> IntroductionSituation => DefinitionsParcoursTaxeFonciere.IntroductionSituation;

    /// <summary>Aide de l'introduction de la section « Votre situation ».</summary>
    public string AideIntroductionSituation => DefinitionsParcoursTaxeFonciere.AideIntroductionSituation;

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

    /// <summary>Nom accessible du bouton « ? » de l'introduction : « Aide : » suivi de la première phrase de l'introduction.</summary>
    public string NomAccessibleAideIntroduction => "Aide : " + IntroductionSituation[0];

    /// <summary>Déplie ou replie l'aide de l'introduction.</summary>
    public void BasculerAideIntroduction() => AideIntroductionDepliee = !_aideIntroductionDepliee;

    /// <summary>Texte d'accompagnement du bouton « Reprendre de l'impôt sur le revenu » du module, avec l'année des revenus du millésime.</summary>
    public string TexteReprise => DefinitionsParcoursTaxeFonciere.TexteReprise.Replace(DefinitionsParcoursTaxeFonciere.MarqueurAnnee, _annee, StringComparison.Ordinal);

    /// <summary>Renvoi de fin de parcours : ce que le parcours ne demande pas, à saisir dans la vue experte.</summary>
    public string Renvoi => DefinitionsParcoursTaxeFonciere.Renvoi;

    /// <summary>Renvoi en trois segments (J50) : texte, lien « la vue experte », texte ; remis bout à bout ils redonnent <see cref="Renvoi"/>.</summary>
    public TexteAvecLiens SegmentsRenvoi { get; } = TexteAvecLiens.Decouper(DefinitionsParcoursTaxeFonciere.Renvoi, "la vue experte");

    /// <summary>Destination du lien : la vue experte de la taxe foncière (sans onglets ; les zones repliées ou dépliées ne sont pas modifiées).</summary>
    public DestinationRenvoi DestinationVueExperte { get; } = new(ModuleTaxeFonciere.IdentifiantTaxeFonciere, VueRenvoi.Experte);

    /// <summary>Message affiché quand la réponse à T1 est « non » ; vide sinon.</summary>
    public string MessageSansAvis => this[nameof(IdQuestionTaxeFonciere.T1)].Reponse == "non" ? DefinitionsParcoursTaxeFonciere.MessageSansAvis : string.Empty;

    /// <summary>Codes des cases du module que le parcours ne demande pas (lecture seule tant qu'elles sont remplies).</summary>
    public IReadOnlyList<string> CodesNonDemandes => DefinitionsParcoursTaxeFonciere.CodesNonDemandes;

    protected override void ApresActualisation()
    {
        var message = MessageSansAvis;
        if (!string.Equals(message, _dernierMessageSansAvis, StringComparison.Ordinal))
        {
            _dernierMessageSansAvis = message;
            Notifier(nameof(MessageSansAvis));
        }
    }

    /// <summary>Lecture seule : un élément par case non demandée, sauf le maintien (origine et dernière année) regroupé en un seul élément et dit avec la phrase du rapport.</summary>
    protected override IReadOnlyList<ElementLectureSeule> ConstruireLectureSeule(IReadOnlyList<IChampParcours> remplis)
    {
        var elements = new List<ElementLectureSeule>();
        var maintien = remplis.Where(c => CodesMaintien.Contains(c.Code)).ToList();
        foreach (var c in remplis)
        {
            if (CodesMaintien.Contains(c.Code))
            {
                if (ReferenceEquals(c, maintien[0]))
                {
                    elements.Add(new ElementLectureSeule("situation.maintien", "Maintien d'une exonération", string.Join(" ; ", maintien.Select(Valeur)), DefinitionsParcoursTaxeFonciere.TexteMaintien));
                }

                continue;
            }

            var valeur = Valeur(c);
            elements.Add(new ElementLectureSeule(c.Code, c.Libelle, valeur, DefinitionsParcoursTaxeFonciere.LibelleLectureSeule(c.Code, c.Libelle) + " : " + valeur));
        }

        return elements;
    }

    private static bool EstFoyerFiscal(Question q) => q.Id is nameof(IdQuestionTaxeFonciere.S7a) or nameof(IdQuestionTaxeFonciere.S7b);

    /// <summary>Désignation d'une case dans la confirmation : nom simple de la ligne et nature de la case, sans sigle ni code ; le libellé du module sinon.</summary>
    protected override string Designation(IChampParcours champ) => DefinitionsParcoursTaxeFonciere.Designation(champ.Code) ?? champ.Libelle;

    private static string Valeur(IChampParcours c) => c.Coche ? Cochee : ValidationSaisie.Normaliser(c.Texte);

    private static string Annee(int annee) => annee.ToString(CultureInfo.InvariantCulture);

    /// <summary>Date en toutes lettres, comme les aides du module (« 1er janvier 2026 ») : construite depuis la date d'appréciation du millésime.</summary>
    private static string DateLongue(DateOnly d) =>
        (d.Day == 1 ? "1er" : d.Day.ToString(CultureInfo.InvariantCulture)) + " " + Mois[d.Month - 1] + " " + d.Year.ToString(CultureInfo.InvariantCulture);
}

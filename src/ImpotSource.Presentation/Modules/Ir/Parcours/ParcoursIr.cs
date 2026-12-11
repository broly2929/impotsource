using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Ir.Parcours;

/// <summary>
/// Parcours par questions de l'impôt sur le revenu (D50, J29 et J30) : famille, salaires, pensions et retraites, placements, location d'un logement vide, location d'un logement meublé (renvoi), épargne retraite, dons et dépenses, prélèvement à la source (retenue et acomptes). Il lit et écrit le texte
/// des champs du formulaire existant, rien d'autre ; il ne calcule rien (le <see cref="MainViewModel"/> recalcule déjà à chaque modification).
/// </summary>
public sealed class ParcoursIr : ParcoursBase
{
    /// <summary>Titre de la section de fin listant les cases que le parcours ne demande pas encore.</summary>
    public const string TitreRenvois = "Ce que ce parcours ne demande pas encore";

    /// <summary>Titre de la section de fin des saisies faites dans la vue experte, affichées en lecture seule.</summary>
    public const string TitreLectureSeule = "Saisies faites dans la vue experte";

    /// <summary>Titre de la section repliable du glossaire.</summary>
    public const string TitreGlossaire = "Glossaire";

    /// <summary>Titre de la zone repliée des acomptes (dépliée d'elle-même si une de ses cases est remplie).</summary>
    public const string TitreZoneAcomptes = "Acomptes";

    private bool _acomptesDeplies;
    private string _dernierRenvoi = string.Empty;

    /// <param name="formulaire">Saisie de l'IR (champs lus et écrits).</param>
    /// <param name="anneeRevenus">Année des revenus du millésime, injectée dans les textes.</param>
    /// <param name="tauxDeductionForfaitaire">Taux de la déduction forfaitaire du millésime, en pourcentage (fourni par le module depuis les paramètres), injecté dans les textes.</param>
    public ParcoursIr(FormulaireSaisie formulaire, int anneeRevenus, decimal tauxDeductionForfaitaire)
        : base(formulaire, DefinitionsParcoursIr.Injecter(DefinitionsParcoursIr.Sections(), Annee(anneeRevenus), Formats.Pourcentage(tauxDeductionForfaitaire)),
            RenvoisParcoursIr.Liste, GlossaireIr.Construire(Formats.Pourcentage(tauxDeductionForfaitaire)))
    {
        Formulaire = formulaire;
    }

    /// <summary>Saisie de l'IR (champs lus et écrits par le parcours).</summary>
    public FormulaireSaisie Formulaire { get; }

    /// <summary>Section « Votre famille ».</summary>
    public SectionParcours SectionFamille => Section(nameof(IdSectionIr.Famille));

    /// <summary>Section « Vos revenus : salaires, pensions et retraites ».</summary>
    public SectionParcours SectionRevenus => Section(nameof(IdSectionIr.Revenus));

    /// <summary>Section « Vos placements : intérêts et dividendes ».</summary>
    public SectionParcours SectionPlacements => Section(nameof(IdSectionIr.Placements));

    /// <summary>Section « Location d'un logement vide ».</summary>
    public SectionParcours SectionLocationVide => Section(nameof(IdSectionIr.LocationVide));

    /// <summary>Section « Location d'un logement meublé » : une seule question, sans case.</summary>
    public SectionParcours SectionLocationMeublee => Section(nameof(IdSectionIr.LocationMeublee));

    /// <summary>Section « Épargne retraite ».</summary>
    public SectionParcours SectionEpargneRetraite => Section(nameof(IdSectionIr.EpargneRetraite));

    /// <summary>Section « Vos dons et dépenses » : dons, emploi à domicile, garde d'enfants, enfants scolarisés.</summary>
    public SectionParcours SectionDonsDepenses => Section(nameof(IdSectionIr.DonsDepenses));

    /// <summary>Renvoi affiché quand la réponse à la question sur la location meublée est « oui » ; vide sinon.</summary>
    public string RenvoiLocationMeublee => this[nameof(IdQuestionIr.M1)].Reponse == "oui" ? DefinitionsParcoursIr.RenvoiLocationMeublee : string.Empty;

    /// <summary>Renvoi de la location meublée en cinq segments (J50) : texte, lien vers le module, texte, lien vers l'onglet de la vue experte, point ; remis bout à bout ils redonnent le renvoi.</summary>
    public TexteAvecLiens SegmentsRenvoiLocationMeublee { get; } = TexteAvecLiens.Decouper(DefinitionsParcoursIr.RenvoiLocationMeublee, DefinitionsParcoursIr.LienModuleLocationMeublee, DefinitionsParcoursIr.LienOngletLocationMeublee);

    /// <summary>Premier lien du renvoi : le parcours du module Location meublée.</summary>
    public DestinationRenvoi DestinationModuleLocationMeublee { get; } = new(Modules.Lmnp.ModuleLmnp.IdentifiantLmnp, VueRenvoi.Parcours);

    /// <summary>Second lien du renvoi : la vue experte de l'IR, onglet « Location meublée ».</summary>
    public DestinationRenvoi DestinationOngletLocationMeublee { get; } = new(Modules.Ir.ModuleIr.IdentifiantIr, VueRenvoi.Experte, MainViewModel.OngletLocationMeublee);

    /// <summary>Section « Prélèvement à la source » : retenue, puis acomptes.</summary>
    public SectionParcours SectionPas => Section(nameof(IdSectionIr.Pas));

    /// <summary>Questions de la retenue à la source (hors zone des acomptes).</summary>
    public IReadOnlyList<Question> QuestionsRetenue => SectionPas.Questions.Where(q => !EstAcompte(q)).ToList();

    /// <summary>Questions de la zone repliable des acomptes : la porte et ses montants.</summary>
    public IReadOnlyList<Question> QuestionsAcomptes => SectionPas.Questions.Where(EstAcompte).ToList();

    private static bool EstAcompte(Question q) => q.Id.StartsWith(nameof(IdQuestionIr.P2), StringComparison.Ordinal);

    /// <summary>Vrai si la zone des acomptes est dépliée : demandée par l'utilisateur, ou une de ses cases est remplie.</summary>
    public bool ZoneAcomptesDepliee
    {
        get => _acomptesDeplies || this[nameof(IdQuestionIr.P2)].Codes.Any(c => !Formulaire[c].EstVide);
        set
        {
            if (_acomptesDeplies != value)
            {
                _acomptesDeplies = value;
                Notifier(nameof(ZoneAcomptesDepliee));
            }
        }
    }

    protected override void ApresActualisation()
    {
        Notifier(nameof(ZoneAcomptesDepliee));
        var renvoi = RenvoiLocationMeublee;
        if (!string.Equals(renvoi, _dernierRenvoi, StringComparison.Ordinal))
        {
            _dernierRenvoi = renvoi;
            Notifier(nameof(RenvoiLocationMeublee));
        }
    }

    private static string Annee(int annee) => annee.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

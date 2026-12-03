using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp.Parcours;

/// <summary>Condition : un logement est affiché par le sélecteur (le parcours ne pose les questions d'un logement que pour un logement).</summary>
internal sealed class ConditionLogement : ConditionParcours
{
    public override bool Evaluer(IReponsesParcours reponses) => reponses is ParcoursLmnp p && p.LogementAffiche is not null;

    public override IReadOnlyList<string> QuestionsReferencees => [];
}

/// <summary>Condition : le foyer est un couple, lu dans la saisie de l'impôt par l'interface neutre fournie par la coquille (le moteur ignore la colonne du conjoint hors couple).</summary>
internal sealed class ConditionCouple : ConditionParcours
{
    public override bool Evaluer(IReponsesParcours reponses) => reponses is ParcoursBase p && p.Saisie.EstCouple;

    public override IReadOnlyList<string> QuestionsReferencees => [];
}

/// <summary>Identifiants des questions d'une colonne.</summary>
internal sealed record IdsColonne(
    ColonneLmnp Colonne, IdQuestionLmnp A1, IdQuestionLmnp A2, IdQuestionLmnp A2c, IdQuestionLmnp A3, IdQuestionLmnp[] Micro, IdQuestionLmnp[] Calcule, IdQuestionLmnp A5, IdQuestionLmnp A5a, IdQuestionGroupeLmnp[] Frais)
{
    internal static IReadOnlyList<IdsColonne> Toutes { get; } =
    [
        new(ColonneLmnp.N, IdQuestionLmnp.A1N, IdQuestionLmnp.A2N, IdQuestionLmnp.A2Nc, IdQuestionLmnp.A3N,
            [IdQuestionLmnp.M1N, IdQuestionLmnp.M2N, IdQuestionLmnp.M3N, IdQuestionLmnp.M4N, IdQuestionLmnp.M5N, IdQuestionLmnp.M6N],
            [IdQuestionLmnp.R1N, IdQuestionLmnp.R2N, IdQuestionLmnp.R3N, IdQuestionLmnp.R4N], IdQuestionLmnp.A5N, IdQuestionLmnp.A5Na,
            [IdQuestionGroupeLmnp.A5Nb, IdQuestionGroupeLmnp.A5Nc, IdQuestionGroupeLmnp.A5Nd]),
        new(ColonneLmnp.O, IdQuestionLmnp.A1O, IdQuestionLmnp.A2O, IdQuestionLmnp.A2Oc, IdQuestionLmnp.A3O,
            [IdQuestionLmnp.M1O, IdQuestionLmnp.M2O, IdQuestionLmnp.M3O, IdQuestionLmnp.M4O, IdQuestionLmnp.M5O, IdQuestionLmnp.M6O],
            [IdQuestionLmnp.R1O, IdQuestionLmnp.R2O, IdQuestionLmnp.R3O, IdQuestionLmnp.R4O], IdQuestionLmnp.A5O, IdQuestionLmnp.A5Oa,
            [IdQuestionGroupeLmnp.A5Ob, IdQuestionGroupeLmnp.A5Oc, IdQuestionGroupeLmnp.A5Od]),
        new(ColonneLmnp.P, IdQuestionLmnp.A1P, IdQuestionLmnp.A2P, IdQuestionLmnp.A2Pc, IdQuestionLmnp.A3P,
            [IdQuestionLmnp.M1P, IdQuestionLmnp.M2P, IdQuestionLmnp.M3P, IdQuestionLmnp.M4P, IdQuestionLmnp.M5P, IdQuestionLmnp.M6P],
            [IdQuestionLmnp.R1P, IdQuestionLmnp.R2P, IdQuestionLmnp.R3P, IdQuestionLmnp.R4P], IdQuestionLmnp.A5P, IdQuestionLmnp.A5Pa,
            [IdQuestionGroupeLmnp.A5Pb, IdQuestionGroupeLmnp.A5Pc, IdQuestionGroupeLmnp.A5Pd]),
    ];
}

/// <summary>
/// Table déclarative du parcours « Location meublée » (D50, J32) : questions, textes définitifs du rapport du verificateur-fiscal du 2026-12-03 (§ A) et de son erratum, mot pour mot (<see cref="TextesParcoursLmnp"/>), conditions d'affichage,
/// cases écrites et transformations admises. Aucune règle fiscale : une réponse est recopiée dans un champ du module ou de l'impôt, qui reste seul juge de sa validité. Aucune condition ne porte sur un âge, un seuil ou un montant : seulement
/// sur la réponse d'une question précédente, le couple (lu dans la saisie de l'impôt) ou la présence d'un logement affiché. Les années sont injectées, jamais écrites en dur.
/// </summary>
internal static class DefinitionsParcoursLmnp
{
    private static readonly Dictionary<string, TexteQuestionLmnp> TextesParId = TextesParcoursLmnp.Groupes.Concat(TextesParcoursLmnp.Questions).ToDictionary(t => t.Id, StringComparer.Ordinal);

    private static readonly IdQuestionLmnp[] Deficits =
    [
        IdQuestionLmnp.P3a, IdQuestionLmnp.P3b, IdQuestionLmnp.P3c, IdQuestionLmnp.P3d, IdQuestionLmnp.P3e, IdQuestionLmnp.P3f, IdQuestionLmnp.P3g, IdQuestionLmnp.P3h, IdQuestionLmnp.P3i, IdQuestionLmnp.P3j,
    ];

    private const string Oui = "oui";

    private static string Injecter(string texte, string annee, string avant, string apres) =>
        texte.Replace(TextesParcoursLmnp.MarqueurAnnee, annee, StringComparison.Ordinal).Replace(TextesParcoursLmnp.MarqueurAvant, avant, StringComparison.Ordinal).Replace(TextesParcoursLmnp.MarqueurApres, apres, StringComparison.Ordinal);

    private static (string Annee, string Avant, string Apres) Annees(ModuleLmnp module) =>
        (module.Exercice.ToString(CultureInfo.InvariantCulture), (module.Exercice - 1).ToString(CultureInfo.InvariantCulture), (module.Exercice + 1).ToString(CultureInfo.InvariantCulture));

    private static IReadOnlyList<OptionChoix>? Options(string id)
    {
        var choix = TextesParcoursLmnp.Choix.Where(c => c.Question == id).Select(c => new OptionChoix(c.Valeur, c.Libelle)).ToList();
        return choix.Count == 0 ? null : choix;
    }

    private static ConditionParcours Reponse(IdQuestionLmnp id, params string[] valeurs) => ConditionParcours.ReponseDans(id.ToString(), valeurs);

    /// <summary>Définitions des questions d'un groupe répétable (une ligne).</summary>
    private static IReadOnlyList<DefinitionQuestion> Ligne(ModuleLmnp module, params (string Id, TypeQuestion Type, TransformationReponse Transformation)[] questions)
    {
        var (annee, avant, apres) = Annees(module);
        return [.. questions.Select(q =>
        {
            var t = TextesParId[q.Id];
            return new DefinitionQuestion(q.Id, q.Type, Injecter(t.Texte, annee, avant, apres), Injecter(t.Aide, annee, avant, apres), ConditionParcours.Toujours, [], q.Transformation, null, Options(q.Id), null, null, null, t.Source);
        })];
    }

    /// <summary>Titre de la partie d'une personne.</summary>
    internal static string TitrePartie(ColonneLmnp colonne) => ReferenceEquals(colonne, ColonneLmnp.N) ? TextesParcoursLmnp.TitrePartieN : ReferenceEquals(colonne, ColonneLmnp.O) ? TextesParcoursLmnp.TitrePartieO : TextesParcoursLmnp.TitrePartieP;

    internal static DefinitionGroupe AutresCharges(ModuleLmnp module) => new(
        nameof(IdQuestionLmnp.C6),
        Ligne(module, (nameof(IdQuestionGroupeLmnp.C6a), TypeQuestion.Texte, TransformationReponse.Recopie), (nameof(IdQuestionGroupeLmnp.C6b), TypeQuestion.Choix, TransformationReponse.ChoixParmiCodes),
            (nameof(IdQuestionGroupeLmnp.C6c), TypeQuestion.Montant, TransformationReponse.Recopie)),
        TextesParcoursLmnp.AjouterAutreCharge, TextesParcoursLmnp.RetirerAutreCharge);

    internal static DefinitionGroupe Differes(ModuleLmnp module) => new(
        nameof(IdQuestionLmnp.P2),
        Ligne(module, (nameof(IdQuestionGroupeLmnp.P2a), TypeQuestion.Annee, TransformationReponse.Recopie), (nameof(IdQuestionGroupeLmnp.P2b), TypeQuestion.Montant, TransformationReponse.Recopie)),
        TextesParcoursLmnp.AjouterAnnee, TextesParcoursLmnp.RetirerAnnee);

    internal static DefinitionGroupe FraisActivite(ModuleLmnp module, IdsColonne colonne) => new(
        colonne.A5.ToString(),
        Ligne(module, (colonne.Frais.First().ToString(), TypeQuestion.Texte, TransformationReponse.Recopie), (colonne.Frais.Skip(1).First().ToString(), TypeQuestion.Choix, TransformationReponse.ChoixParmiCodes),
            (colonne.Frais.Last().ToString(), TypeQuestion.Montant, TransformationReponse.Recopie)),
        TextesParcoursLmnp.AjouterAutreCharge, TextesParcoursLmnp.RetirerAutreCharge);

    internal static IReadOnlyList<DefinitionSection> Sections(ModuleLmnp module)
    {
        var (annee, avant, apres) = Annees(module);

        DefinitionQuestion Q(IdQuestionLmnp id, TypeQuestion type, ConditionParcours condition, string[] codes, TransformationReponse transformation, string[]? associes = null, string? partie = null, string? vide = null)
        {
            var t = TextesParId[id.ToString()];
            return new DefinitionQuestion(id.ToString(), type, Injecter(t.Texte, annee, avant, apres), Injecter(t.Aide, annee, avant, apres), condition, codes, transformation, null, Options(id.ToString()), null, associes, vide, t.Source, partie);
        }

        var reel = ConditionParcours.Ou([.. IdsColonne.Toutes.Select(c => Reponse(c.A1, RegimeLmnp.Reel))]);
        var logement = ConditionParcours.Et(reel, new ConditionLogement());
        var bilanNon = ConditionParcours.Et(logement, Reponse(IdQuestionLmnp.I1, "non"));
        var bilanOui = ConditionParcours.Et(logement, Reponse(IdQuestionLmnp.I1, Oui));
        var achatsOuBilan = ConditionParcours.Et(logement, ConditionParcours.Ou(Reponse(IdQuestionLmnp.I1, "non"), Reponse(IdQuestionLmnp.I25, Oui)));
        var casParticuliers = ConditionParcours.Ou([.. IdsColonne.Toutes.Select(c => Reponse(c.A1, RegimeLmnp.Micro, RegimeLmnp.Reel, RegimeLmnp.ReelCalcule))]);
        var cas = Reponse(IdQuestionLmnp.P0, Oui);

        var regimes = new List<DefinitionQuestion>();
        var micro = new List<DefinitionQuestion>();
        var calcule = new List<DefinitionQuestion>();
        var frais = new List<DefinitionQuestion>();
        foreach (var c in IdsColonne.Toutes)
        {
            var col = c.Colonne;
            var partie = TitrePartie(col);
            var estMicro = Reponse(c.A1, RegimeLmnp.Micro);
            var estCalcule = Reponse(c.A1, RegimeLmnp.ReelCalcule);
            regimes.Add(Q(c.A1, TypeQuestion.Choix, ReferenceEquals(col, ColonneLmnp.O) ? new ConditionCouple() : ConditionParcours.Toujours, ["regime." + col.Nom], TransformationReponse.ChoixParmiCodes, null, partie, ParcoursLmnp.LibelleSansReponse));
            regimes.Add(Q(c.A2, TypeQuestion.OuiNon, estMicro, [col.J, col.K, col.L], TransformationReponse.Porte, null, partie));
            regimes.Add(Q(c.A2c, TypeQuestion.OuiNon, estCalcule, [col.M, col.We], TransformationReponse.Porte, null, partie));
            regimes.Add(Q(c.A3, TypeQuestion.OuiNon, Reponse(c.A1, RegimeLmnp.Reel), ["titulaire." + col.Nom + ".cotisations"], TransformationReponse.CaseCochee, null, partie));
            var cotisations = Reponse(c.A2, Oui);
            var codesMicro = new[] { col.I, col.G, col.H, col.L, col.J, col.K };
            var conditionsMicro = new[] { estMicro, estMicro, estMicro, cotisations, cotisations, cotisations };
            micro.AddRange(c.Micro.Select((id, i) => Q(id, TypeQuestion.Montant, conditionsMicro[i], [codesMicro[i]], TransformationReponse.Recopie, null, partie)));
            var codesCalcule = new[] { col.A, col.Y, col.M, col.We };
            var conditionsCalcule = new[] { estCalcule, estCalcule, Reponse(c.A2c, Oui), Reponse(c.A2c, Oui) };
            calcule.AddRange(c.Calcule.Select((id, i) => Q(id, TypeQuestion.Montant, conditionsCalcule[i], [codesCalcule[i]], TransformationReponse.Recopie, null, partie)));
            frais.Add(Q(c.A5, TypeQuestion.OuiNon, Reponse(c.A1, RegimeLmnp.Reel), [], TransformationReponse.Porte, ["titulaire." + col.Nom + ".frais"], partie));
            frais.Add(Q(c.A5a, TypeQuestion.Montant, Reponse(c.A5, Oui), ["titulaire." + col.Nom + ".comptabilite"], TransformationReponse.Recopie, null, partie));
        }

        var location = new[]
        {
            Q(IdQuestionLmnp.B1, TypeQuestion.Texte, logement, ["logement.libelle"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.B2, TypeQuestion.Montant, logement, ["logement.loyers"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.B3, TypeQuestion.Choix, logement, ["logement.titulaire"], TransformationReponse.ChoixParmiCodes),
            Q(IdQuestionLmnp.B4, TypeQuestion.Date, logement, ["logement.debut"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.B5, TypeQuestion.Date, logement, ["logement.fin"], TransformationReponse.Recopie),
        };
        var charges = new[]
        {
            Q(IdQuestionLmnp.C1, TypeQuestion.Montant, logement, ["logement.charge.interets"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.C2, TypeQuestion.Montant, logement, ["logement.charge.taxe-fonciere"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.C3, TypeQuestion.Montant, logement, ["logement.charge.copropriete"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.C4, TypeQuestion.Montant, logement, ["logement.charge.assurance"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.C5, TypeQuestion.Montant, logement, ["logement.charge.entretien"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.C6, TypeQuestion.OuiNon, logement, ["logement.autres-charges"], TransformationReponse.ChoixParmiCodes),
        };
        var bien = new[]
        {
            Q(IdQuestionLmnp.A4, TypeQuestion.Choix, logement, ["option-frais"], TransformationReponse.ChoixParmiCodes),
            Q(IdQuestionLmnp.I1, TypeQuestion.OuiNon, logement, ["logement.bilan"], TransformationReponse.ChoixParmiCodes),
            Q(IdQuestionLmnp.I2, TypeQuestion.Date, bilanNon, ["logement.acquisition"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I3, TypeQuestion.Montant, bilanNon, ["logement.frais"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I4, TypeQuestion.Montant, bilanNon, ["logement.terrain.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I5, TypeQuestion.Montant, bilanNon, ["logement.construction.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I6, TypeQuestion.Entier, bilanNon, ["logement.construction.duree"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I20, TypeQuestion.Montant, bilanOui, ["logement.terrain.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I21, TypeQuestion.Montant, bilanOui, ["logement.construction.valeur.bilan"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I22, TypeQuestion.Montant, bilanOui, ["logement.cumul"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I23, TypeQuestion.Date, bilanOui, ["logement.mise-en-service"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I24, TypeQuestion.Entier, bilanOui, ["logement.construction.duree"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I25, TypeQuestion.OuiNon, bilanOui, [], TransformationReponse.Porte, ["logement.agencements.valeur", "logement.agencements.duree", "logement.agencements.mise-en-service", "logement.mobilier.valeur", "logement.mobilier.duree", "logement.mobilier.mise-en-service"]),
            Q(IdQuestionLmnp.I7, TypeQuestion.Montant, achatsOuBilan, ["logement.agencements.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I8, TypeQuestion.Entier, achatsOuBilan, ["logement.agencements.duree"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I9, TypeQuestion.Date, bilanNon, ["logement.mise-en-service"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I10, TypeQuestion.Montant, achatsOuBilan, ["logement.mobilier.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I11, TypeQuestion.Entier, achatsOuBilan, ["logement.mobilier.duree"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I12, TypeQuestion.Date, achatsOuBilan, ["logement.mobilier.mise-en-service"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I13, TypeQuestion.OuiNon, bilanNon, [], TransformationReponse.Porte, ["logement.travaux.valeur", "logement.travaux.duree", "logement.travaux.mise-en-service"]),
            Q(IdQuestionLmnp.I13a, TypeQuestion.Montant, Reponse(IdQuestionLmnp.I13, Oui), ["logement.travaux.valeur"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I13b, TypeQuestion.Entier, Reponse(IdQuestionLmnp.I13, Oui), ["logement.travaux.duree"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.I13c, TypeQuestion.Date, Reponse(IdQuestionLmnp.I13, Oui), ["logement.travaux.mise-en-service"], TransformationReponse.Recopie),
        };
        var particuliers = new List<DefinitionQuestion>
        {
            Q(IdQuestionLmnp.P0, TypeQuestion.OuiNon, casParticuliers, ["etat.cas-particuliers"], TransformationReponse.ChoixParmiCodes),
            Q(IdQuestionLmnp.P1, TypeQuestion.OuiNon, ConditionParcours.Et(cas, new ConditionLogement()), [], TransformationReponse.Porte, ["logement.cession"]),
            Q(IdQuestionLmnp.P1a, TypeQuestion.Date, Reponse(IdQuestionLmnp.P1, Oui), ["logement.cession"], TransformationReponse.Recopie),
            Q(IdQuestionLmnp.P2, TypeQuestion.OuiNon, ConditionParcours.Et(cas, new ConditionLogement()), ["logement.differes"], TransformationReponse.ChoixParmiCodes),
            Q(IdQuestionLmnp.P3, TypeQuestion.OuiNon, cas, [], TransformationReponse.Porte, [.. module.Deficits.Select(d => d.Code)]),
        };
        particuliers.AddRange(Deficits.Zip(module.Deficits).Select(z =>
        {
            var texte = TextesParcoursLmnp.TexteDeficit.Replace(TextesParcoursLmnp.MarqueurAnneeDeficit, z.Second.AnneeOrigine.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace(TextesParcoursLmnp.MarqueurCode, z.Second.Code, StringComparison.Ordinal);
            return new DefinitionQuestion(z.First.ToString(), TypeQuestion.Montant, texte, TextesParcoursLmnp.Deficit.Aide.Replace(TextesParcoursLmnp.MarqueurAnneeDeficit, z.Second.AnneeOrigine.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal), Reponse(IdQuestionLmnp.P3, Oui), [z.Second.Code], TransformationReponse.Recopie, Source: TextesParcoursLmnp.Deficit.Source);
        }));

        var titres = Enum.GetValues<IdSectionLmnp>().Zip(TextesParcoursLmnp.TitresSections).ToDictionary(z => z.First, z => z.Second);
        return
        [
            new(nameof(IdSectionLmnp.Regimes), titres[IdSectionLmnp.Regimes], regimes),
            new(nameof(IdSectionLmnp.Micro), titres[IdSectionLmnp.Micro], micro),
            new(nameof(IdSectionLmnp.ReelCalcule), titres[IdSectionLmnp.ReelCalcule], calcule),
            new(nameof(IdSectionLmnp.Location), titres[IdSectionLmnp.Location], location),
            new(nameof(IdSectionLmnp.Charges), titres[IdSectionLmnp.Charges], charges),
            new(nameof(IdSectionLmnp.Bien), titres[IdSectionLmnp.Bien], bien),
            new(nameof(IdSectionLmnp.Frais), titres[IdSectionLmnp.Frais], frais),
            new(nameof(IdSectionLmnp.CasParticuliers), titres[IdSectionLmnp.CasParticuliers], particuliers),
        ];
    }
}

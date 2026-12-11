using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Ir.Parcours;

/// <summary>
/// Table déclarative du parcours IR (D50, J29 et J30) : questions, textes définitifs relus par le verificateur-fiscal, conditions d'affichage, cases et transformations admises. Les textes portent
/// deux marqueurs remplacés à la construction : l'année des revenus et le taux de la déduction forfaitaire (jamais écrits en dur). Aucune règle fiscale : une réponse est recopiée dans une case.
/// </summary>
internal static class DefinitionsParcoursIr
{
    private const string TitreFamille = "Votre famille";
    private const string TitreRevenus = "Vos revenus : salaires, pensions et retraites";
    private const string TitrePlacements = "Vos placements : intérêts et dividendes";
    private const string TitreLocationVide = "Location d'un logement vide";
    private const string TitreLocationMeublee = "Location d'un logement meublé";
    private const string TitreEpargneRetraite = "Épargne retraite";
    private const string TitreDonsDepenses = "Vos dons et dépenses";
    private const string TitrePas = "Prélèvement à la source";

    internal const string MarqueurAnnee = "{N}";
    internal const string MarqueurTaux = "{taux}";

    private const string Oui = "oui";
    private const string Prerempli = "Il figure sur votre déclaration préremplie.";
    private const string AideMontantNetImposable = "Montant net imposable de l'année, après déduction des cotisations sociales. " + Prerempli;
    private const string AideFraisReelsOption = "Sinon, une déduction forfaitaire de {taux} est appliquée d'office, dans certaines limites. Les frais réels doivent pouvoir être justifiés.";
    private const string AideFraisReelsMontant = "Dépenses liées à votre emploi, non couvertes par des allocations de votre employeur, dont vous pouvez justifier le montant (trajets, repas…).";
    private const string AideRetenue = "Impôt prélevé par votre employeur ou votre caisse de retraite à chaque paiement. Ce montant figure sur votre déclaration préremplie.";
    private const string AideMontantAnnee = "Montant de l'année. " + Prerempli;
    private const string AideMontantImposable = "Montant imposable de l'année. " + Prerempli;
    private const string AideReleveBanque = "Ce montant figure sur votre déclaration préremplie et sur le relevé fiscal annuel de votre banque.";
    private const string AideDeclarationAnnexe = "Reprenez les montants que la dernière page de votre déclaration annexe indique « à reporter » dans ces cases de la déclaration de revenus. Laissez vide une case sans montant.";
    private const string AideVersementPer = "Montant indiqué sur le relevé fiscal annuel que vous a adressé l'organisme qui gère votre plan.";
    private const string AidePlafondPer = "Montant total du plafond auquel vous avez droit, imprimé sur votre déclaration préremplie dans la rubrique épargne retraite. Sans ce montant, le calcul n'est pas fait si vous avez saisi des versements, ou si la mise en commun des plafonds du couple est demandée (vue experte).";
    private const string AidePlafondPerConjoint = "Montant total du plafond auquel votre conjoint ou partenaire a droit, imprimé sur votre déclaration préremplie dans la rubrique épargne retraite. Sans ce montant, le calcul n'est pas fait si vous avez saisi des versements de votre conjoint ou partenaire, ou si la mise en commun des plafonds du couple est demandée (vue experte).";
    private const string AideDonsDifficulte = "Organismes qui fournissent gratuitement des repas, des soins ou une aide au logement à des personnes en difficulté, ou qui accompagnent les victimes de violences domestiques. La date à retenir est celle du versement.";
    private const string AideGarde = "Sommes versées à l'assistante maternelle (salaire net et cotisations payées) ou à l'établissement, après déduction des aides reçues (complément de libre choix du mode de garde, aide de l'employeur), sans les frais de nourriture.";
    private const string AideScolarite = "Études à plein temps menant à un diplôme, dans un établissement public ou privé ; l'élève ne doit pas être rémunéré pour sa formation, sauf stage obligatoire.";

    /// <summary>Renvoi affiché quand la réponse sur la location meublée est « oui » : ces loyers ne se saisissent pas dans le parcours.</summary>
    internal const string RenvoiLocationMeublee = "Ces loyers ne se saisissent pas dans ce parcours : ouvrez " + LienModuleLocationMeublee + ", ou " + LienOngletLocationMeublee + ".";

    /// <summary>Segment du renvoi qui mène au module Location meublée (J50).</summary>
    internal const string LienModuleLocationMeublee = "le module Location meublée";

    /// <summary>Segment du renvoi qui mène à l'onglet « Location meublée » de la vue experte (J50).</summary>
    internal const string LienOngletLocationMeublee = "la vue experte, onglet « Location meublée »";

    private static string Id(IdQuestionIr id) => id.ToString();

    private static ConditionParcours EstOui(IdQuestionIr id) => ConditionParcours.ReponseDans(Id(id), Oui);

    private static ConditionParcours NonNul(IdQuestionIr id) => ConditionParcours.NonNul(Id(id));

    private static ConditionParcours EnCouple { get; } = ConditionParcours.ReponseDans(Id(IdQuestionIr.F1), "M", "O");

    private static ConditionParcours GardeExclusive { get; } = ConditionParcours.Et(EstOui(IdQuestionIr.D3), NonNul(IdQuestionIr.F4a));

    private static ConditionParcours GardeAlternee { get; } = ConditionParcours.Et(EstOui(IdQuestionIr.D3), NonNul(IdQuestionIr.F4b));

    private static ConditionParcours ScolariteExclusive { get; } = ConditionParcours.Et(EstOui(IdQuestionIr.D4), NonNul(IdQuestionIr.F4a));

    private static ConditionParcours ScolariteAlternee { get; } = ConditionParcours.Et(EstOui(IdQuestionIr.D4), NonNul(IdQuestionIr.F4b));

    private static DefinitionQuestion Montant(IdQuestionIr id, string texte, string aide, ConditionParcours condition, string code) =>
        new(Id(id), TypeQuestion.Montant, texte, aide, condition, [code], TransformationReponse.Recopie);

    private static DefinitionQuestion Entier(IdQuestionIr id, string texte, string aide, ConditionParcours condition, string code) =>
        new(Id(id), TypeQuestion.Entier, texte, aide, condition, [code], TransformationReponse.Recopie);

    /// <summary>Libellé d'une case du catalogue de la vue experte, première lettre en minuscule : le parcours n'écrit pas lui-même les dates des dons (une seule source).</summary>
    private static string LibelleCatalogue(string code)
    {
        var libelle = Catalogue.Champs.Single(c => c.Code == code).Libelle;
        return char.ToLowerInvariant(libelle[0]) + libelle[1..];
    }

    private static DefinitionQuestion Porte(IdQuestionIr id, string texte, string aide, ConditionParcours condition, string[] codes, string? texteCouple = null) =>
        new(Id(id), TypeQuestion.OuiNon, texte, aide, condition, codes, TransformationReponse.Porte, texteCouple);

    /// <summary>Sections et questions, dans l'ordre d'affichage, avec les marqueurs non remplacés.</summary>
    internal static IReadOnlyList<DefinitionSection> Sections() =>
    [
        new(nameof(IdSectionIr.Famille), TitreFamille,
        [
            new(Id(IdQuestionIr.F1), TypeQuestion.Choix, "Quelle est votre situation de famille ?",
                "Indiquez votre situation au 1er janvier {N}. Si vous vous êtes marié(e), pacsé(e), séparé(e) ou avez divorcé en {N}, indiquez celle du 31 décembre {N}. Le décès du conjoint ou partenaire en {N}, et l'option pour deux impositions séparées l'année du mariage ou du Pacs, ne sont pas pris en charge par ImpotSource.",
                ConditionParcours.Toujours, [Catalogue.CodeSituation], TransformationReponse.ChoixParmiCodes,
                Choix: [new("C", "Célibataire (y compris en union libre)"), new("M", "Marié(e)"), new("O", "Pacsé(e) (pacte civil de solidarité)"), new("D", "Divorcé(e) ou séparé(e)"), new("V", "Veuf ou veuve")]),
            new(Id(IdQuestionIr.F2), TypeQuestion.Annee, "En quelle année êtes-vous né(e) ?",
                "Obligatoire. Elle sert à connaître votre âge à la fin de {N}, dont dépend un abattement accordé à certaines personnes âgées.",
                ConditionParcours.Toujours, ["0DA"], TransformationReponse.Recopie),
            new(Id(IdQuestionIr.F3), TypeQuestion.Annee, "En quelle année votre conjoint ou partenaire de Pacs est-il né ?",
                "Obligatoire pour un couple marié ou pacsé.", EnCouple, ["0DB"], TransformationReponse.Recopie),
            Porte(IdQuestionIr.F4, "Avez-vous des enfants à charge ?",
                "Enfants non mariés, mineurs au 1er janvier {N} ou nés en {N}, ou handicapés quel que soit leur âge, y compris ceux que vous avez recueillis chez vous. Un enfant majeur qui demande à être rattaché à votre foyer n'est pas pris en charge par ImpotSource.",
                ConditionParcours.Toujours, ["0CF", "0CH"]),
            new(Id(IdQuestionIr.F4a), TypeQuestion.Entier, "Combien de ces enfants sont à votre charge seulement ou principalement (charge exclusive ou principale) ?",
                "Comptez les enfants qui ne sont pas en résidence alternée, et ceux en résidence alternée dont vous assumez la charge principale. Enfant titulaire d'une carte d'invalidité : précisez-le dans la vue experte (case 0CG).",
                EstOui(IdQuestionIr.F4), ["0CF"], TransformationReponse.Recopie),
            new(Id(IdQuestionIr.F4b), TypeQuestion.Entier, "Combien de ces enfants vivent alternativement chez vous et chez leur autre parent (résidence alternée) ?",
                "Sauf accord, convention ou décision du juge contraire, leur charge est réputée partagée à égalité entre les deux parents. Si un parent assume la charge principale, il compte l'enfant à la question précédente. Carte d'invalidité : vue experte (case 0CI).",
                EstOui(IdQuestionIr.F4), ["0CH"], TransformationReponse.Recopie),
            new(Id(IdQuestionIr.F5), TypeQuestion.OuiNon, "Viviez-vous seul(e) avec vos enfants (parent isolé, case T) ?",
                "Répondez pour le 1er janvier {N}. Vivre en couple, même sans être marié(e) ni pacsé(e), ce n'est pas vivre seul(e) ; vivre avec un parent, un grand-parent, un enfant, un frère, une sœur ou un autre parent par le sang (ascendant, descendant, collatéral) ne l'empêche pas. Si vous avez divorcé ou vous êtes séparé(e) en {N}, répondez pour le 31 décembre {N}. La question vaut aussi pour des enfants en résidence alternée.",
                ConditionParcours.Et(ConditionParcours.ReponseDans(Id(IdQuestionIr.F1), "C", "D"), ConditionParcours.Ou(NonNul(IdQuestionIr.F4a), NonNul(IdQuestionIr.F4b))),
                ["0BT"], TransformationReponse.CaseCochee),
        ]),
        new(nameof(IdSectionIr.Revenus), TitreRevenus,
        [
            Porte(IdQuestionIr.R1, "Avez-vous reçu des salaires en {N} ?",
                "Salaires, primes, avantages en nature, indemnités journalières. Les allocations de chômage, les préretraites et les salaires versés par un particulier employeur se déclarent ailleurs et ne sont pas pris en charge par ImpotSource.",
                ConditionParcours.Toujours, ["1AJ", "1BJ", "1AK", "1BK"], "Vous ou votre conjoint ou partenaire avez-vous reçu des salaires en {N} ?"),
            Montant(IdQuestionIr.R1a, "Montant imposable de vos salaires en {N} (salaire net imposable)", AideMontantNetImposable, EstOui(IdQuestionIr.R1), "1AJ"),
            Montant(IdQuestionIr.R1b, "Montant imposable des salaires de votre conjoint ou partenaire en {N} (salaire net imposable)", AideMontantNetImposable,
                ConditionParcours.Et(EstOui(IdQuestionIr.R1), EnCouple), "1BJ"),
            Porte(IdQuestionIr.R2v, "Avez-vous choisi de déduire vos dépenses professionnelles réelles (frais réels) ?", AideFraisReelsOption, NonNul(IdQuestionIr.R1a), ["1AK"]),
            Porte(IdQuestionIr.R2c, "Votre conjoint ou partenaire a-t-il choisi de déduire ses dépenses professionnelles réelles (frais réels) ?", AideFraisReelsOption,
                ConditionParcours.Et(NonNul(IdQuestionIr.R1b), EnCouple), ["1BK"]),
            Montant(IdQuestionIr.R2a, "Montant de vos frais réels en {N}", AideFraisReelsMontant, EstOui(IdQuestionIr.R2v), "1AK"),
            Montant(IdQuestionIr.R2b, "Montant des frais réels de votre conjoint ou partenaire en {N}", AideFraisReelsMontant, EstOui(IdQuestionIr.R2c), "1BK"),
            Porte(IdQuestionIr.R3, "Avez-vous reçu des retraites ou des pensions en {N} ?",
                "Retraites, pensions et rentes. Ne sont pas pris en charge par ImpotSource : pensions d'invalidité, pensions alimentaires reçues, préretraites, retraites versées en capital.",
                ConditionParcours.Toujours, ["1AS", "1BS"], "Vous ou votre conjoint ou partenaire avez-vous reçu des retraites ou des pensions en {N} ?"),
            Montant(IdQuestionIr.R3a, "Montant de vos retraites, pensions et rentes en {N}", AideMontantImposable, EstOui(IdQuestionIr.R3), "1AS"),
            Montant(IdQuestionIr.R3b, "Montant des retraites, pensions et rentes de votre conjoint ou partenaire en {N}", AideMontantImposable,
                ConditionParcours.Et(EstOui(IdQuestionIr.R3), EnCouple), "1BS"),
        ]),
        new(nameof(IdSectionIr.Placements), TitrePlacements,
        [
            Porte(IdQuestionIr.R4, "Avez-vous reçu des intérêts ou des dividendes en {N} ?",
                "Intérêts de livrets imposables, de comptes à terme ou d'obligations ; dividendes d'actions. Les intérêts du livret A, du livret d'épargne populaire, du livret de développement durable et solidaire et du livret jeune ne se déclarent pas.",
                ConditionParcours.Toujours, ["2DC", "2TR", "2OP", "2BH", "2CK"]),
            Montant(IdQuestionIr.R4a, "Montant des dividendes reçus par votre foyer en {N} (revenus des actions et parts)",
                "Montant brut, avant les prélèvements faits par votre banque. Ne comptez pas les dividendes reçus dans un plan d'épargne en actions. " + AideReleveBanque, EstOui(IdQuestionIr.R4), "2DC"),
            Montant(IdQuestionIr.R4b, "Montant des intérêts reçus par votre foyer en {N} (intérêts et produits de placement à revenu fixe)",
                "Intérêts des livrets bancaires imposables, des comptes à terme, des obligations, des prêts entre particuliers et de certains plans d'épargne-logement. " + AideReleveBanque, EstOui(IdQuestionIr.R4), "2TR"),
            new(Id(IdQuestionIr.R4c), TypeQuestion.OuiNon, "Avez-vous choisi d'imposer ces revenus au barème progressif (option pour le barème) ?",
                "Sans cette option, ces revenus sont imposés à un taux fixe (prélèvement forfaitaire unique). L'option vaut pour l'ensemble de vos revenus de placement et de vos plus-values de valeurs mobilières de l'année. Si elle était exercée l'année précédente, la case est déjà cochée sur votre déclaration préremplie.",
                EstOui(IdQuestionIr.R4), ["2OP"], TransformationReponse.CaseCochee),
            Montant(IdQuestionIr.R4d, "Montant de ces revenus déjà soumis aux contributions sociales lors de leur versement (revenus déjà soumis aux prélèvements sociaux)",
                "La plupart des intérêts et dividendes imposables ont déjà supporté ces contributions, prélevées par votre banque ou l'organisme qui vous les a versés. Ce montant n'est pas soumis une seconde fois aux prélèvements sociaux. " + Prerempli
                + " Si vous avez retenu l'option pour le barème, une partie de la contribution sociale généralisée (CSG déductible) payée sur ces revenus est en outre déduite automatiquement de votre revenu soumis au barème ; sans cette option, rien n'est déduit.",
                EstOui(IdQuestionIr.R4), "2BH"),
            Montant(IdQuestionIr.R4e, "Montant de l'impôt prélevé en {N} par votre banque sur ces revenus (prélèvement forfaitaire non libératoire déjà versé)",
                "Impôt retenu à un taux fixe au versement des intérêts et des dividendes, sauf si vous avez demandé à en être dispensé. C'est une avance : il est retiré de votre impôt, et ce qui dépasse l'impôt est remboursé (crédit d'impôt). Ce montant figure en principe sur votre déclaration préremplie et sur le relevé fiscal annuel de votre banque.",
                EstOui(IdQuestionIr.R4), "2CK"),
        ]),
        new(nameof(IdSectionIr.LocationVide), TitreLocationVide,
        [
            Porte(IdQuestionIr.L1, "Avez-vous perçu en {N} des loyers d'un logement vide, non meublé (revenus fonciers) ?",
                "Loyers de logements, de locaux ou de terrains loués vides. Un logement que vous occupez ou que vous prêtez gratuitement ne donne pas de loyers à déclarer. Les locations meublées font l'objet de la question suivante.",
                ConditionParcours.Toujours, ["4BE", "4BA", "4BB", "4BC", "4BD"]),
            Porte(IdQuestionIr.L1a, "Avez-vous rempli la déclaration annexe des revenus fonciers (régime réel) ?",
                "Elle est obligatoire si les loyers de votre foyer dépassent le plafond du régime simplifié (micro-foncier) ou pour certains logements ; elle peut aussi résulter d'une option. Sinon, seuls les loyers encaissés sont demandés.",
                EstOui(IdQuestionIr.L1), ["4BA", "4BB", "4BC"]),
            Montant(IdQuestionIr.L1b, "Montant des loyers encaissés en {N}, charges non comprises (recettes brutes)",
                "Total des loyers bruts de votre foyer, sans déduire de frais : un abattement forfaitaire est appliqué automatiquement (micro-foncier).", ConditionParcours.ReponseDans(Id(IdQuestionIr.L1a), "non"), "4BE"),
            Montant(IdQuestionIr.L1c, "Montant des revenus fonciers imposables indiqué par votre déclaration annexe", AideDeclarationAnnexe, EstOui(IdQuestionIr.L1a), "4BA"),
            Montant(IdQuestionIr.L1d, "Montant du déficit à déduire des seuls revenus fonciers (déficit imputable sur les revenus fonciers)", AideDeclarationAnnexe, EstOui(IdQuestionIr.L1a), "4BB"),
            Montant(IdQuestionIr.L1e, "Montant du déficit à déduire de l'ensemble de vos revenus (déficit imputable sur le revenu global)", AideDeclarationAnnexe, EstOui(IdQuestionIr.L1a), "4BC"),
            Montant(IdQuestionIr.L1f, "Déficits fonciers des années précédentes non encore déduits (déficits antérieurs non encore imputés)",
                "Avec une déclaration annexe, reprenez le montant qu'elle indique « à reporter » pour cette case. Au régime simplifié (micro-foncier), seuls comptent les déficits restant au 1er janvier de la première année de ce régime.",
                EstOui(IdQuestionIr.L1), "4BD"),
        ]),
        new(nameof(IdSectionIr.LocationMeublee), TitreLocationMeublee,
        [
            new(Id(IdQuestionIr.M1), TypeQuestion.OuiNon, "Avez-vous perçu en {N} des loyers d'un logement meublé (location meublée) ?",
                "Logement loué garni de meubles, y compris un meublé de tourisme ou une chambre d'hôtes, même de façon occasionnelle. Ces loyers ne sont pas des revenus fonciers. Ils se saisissent dans le module Location meublée ou dans la vue experte, onglet « Location meublée ».",
                ConditionParcours.Toujours, [], TransformationReponse.EtatDeduit,
                CodesEtat: Catalogue.Champs.Where(c => c.Section == SectionSaisie.LocationMeublee).Select(c => c.Code).ToList()),
        ]),
        new(nameof(IdSectionIr.EpargneRetraite), TitreEpargneRetraite,
        [
            Porte(IdQuestionIr.C1, "Avez-vous versé en {N} des sommes sur un plan d'épargne retraite (PER) ?",
                "Versements volontaires sur un plan d'épargne retraite individuel, d'entreprise collectif ou obligatoire. Ne comptez pas les versements pour lesquels l'option pour ne pas les déduire a été exercée. Les anciens contrats d'épargne retraite (épargne retraite populaire, Préfon…) ne sont pas pris en charge par ImpotSource.",
                ConditionParcours.Toujours, ["6NS", "6NT", "6PS", "6PT"], "Vous ou votre conjoint ou partenaire avez-vous versé en {N} des sommes sur un plan d'épargne retraite (PER) ?"),
            Montant(IdQuestionIr.C1a, "Montant de vos versements en {N} sur un plan d'épargne retraite (cotisations déductibles)", AideVersementPer, EstOui(IdQuestionIr.C1), "6NS"),
            Montant(IdQuestionIr.C1b, "Montant des versements de votre conjoint ou partenaire en {N} sur un plan d'épargne retraite (cotisations déductibles)", AideVersementPer,
                ConditionParcours.Et(EstOui(IdQuestionIr.C1), EnCouple), "6NT"),
            Montant(IdQuestionIr.C1c, "Limite de déduction de vos versements d'épargne retraite (plafond de déduction)", AidePlafondPer, EstOui(IdQuestionIr.C1), "6PS"),
            Montant(IdQuestionIr.C1d, "Limite de déduction des versements d'épargne retraite de votre conjoint ou partenaire (plafond de déduction)", AidePlafondPerConjoint,
                ConditionParcours.Et(EstOui(IdQuestionIr.C1), EnCouple), "6PT"),
        ]),
        new(nameof(IdSectionIr.DonsDepenses), TitreDonsDepenses,
        [
            Porte(IdQuestionIr.D1, "Avez-vous donné de l'argent en {N} à des associations ou organismes d'intérêt général (dons) ?",
                "Dons sans contrepartie, pour lesquels l'organisme vous a remis un reçu. Les dons aux partis politiques et aux organismes établis hors de France ne sont pas pris en charge par ImpotSource ; les dons des années précédentes reportés se saisissent dans la vue experte.",
                ConditionParcours.Toujours, ["7UD", "7UQ", "7UF"]),
            Montant(IdQuestionIr.D1a, "Montant de vos " + LibelleCatalogue("7UD"), AideDonsDifficulte, EstOui(IdQuestionIr.D1), "7UD"),
            Montant(IdQuestionIr.D1b, "Montant de vos " + LibelleCatalogue("7UQ"), AideDonsDifficulte, EstOui(IdQuestionIr.D1), "7UQ"),
            Montant(IdQuestionIr.D1c, "Montant de vos dons aux autres associations et organismes d'intérêt général (dons aux œuvres)",
                "Associations et fondations d'intérêt général ou reconnues d'utilité publique. La part des dons aux organismes d'aide aux personnes en difficulté qui dépasse leur limite propre est ajoutée automatiquement à ces dons.",
                EstOui(IdQuestionIr.D1), "7UF"),
            Porte(IdQuestionIr.D2, "Avez-vous payé en {N} des services rendus à votre domicile (services à la personne) ?",
                "Ménage, jardinage, petit bricolage, garde d'enfant à domicile, aide à une personne âgée ou handicapée…, par un salarié que vous employez, une association ou une entreprise. L'avance immédiate du crédit d'impôt n'est pas prise en charge par ImpotSource. Première embauche directe, invalidité ou aide à un ascendant : vue experte.",
                ConditionParcours.Toujours, ["7DB", "7DR"]),
            Montant(IdQuestionIr.D2a, "Montant total payé en {N} pour ces services (dépenses de services à la personne)",
                "Montant total des dépenses, avant déduction des aides reçues, qui sont demandées à la question suivante. Les sommes payées par chèque emploi service universel (CESU) ou par le service (PAJEmploi) figurent sur votre déclaration préremplie.",
                EstOui(IdQuestionIr.D2), "7DB"),
            Montant(IdQuestionIr.D2b, "Montant des aides reçues en {N} pour ces services (aides perçues pour l'emploi à domicile)",
                "Par exemple l'allocation personnalisée d'autonomie (APA), la prestation de compensation du handicap (PCH) ou les chèques emploi service préfinancés (CESU). Elles sont déduites des dépenses. Le montant connu de l'administration figure sur votre déclaration préremplie ; sans tiers payant, l'aide n'y figure pas.",
                EstOui(IdQuestionIr.D2), "7DR"),
            Porte(IdQuestionIr.D3, "Avez-vous payé en {N} la garde d'un jeune enfant hors de chez vous (frais de garde) ?",
                "Assistante maternelle agréée, crèche, halte-garderie, garderie scolaire, centre de loisirs sans hébergement. Seuls comptent les enfants à votre charge qui n'avaient pas atteint, au 1er janvier {N}, l'âge fixé par la loi. La garde à votre domicile relève des services à la personne.",
                EstOui(IdQuestionIr.F4), ["7GA", "7GB", "7GC", "7GE", "7GF", "7GG"]),
            Montant(IdQuestionIr.D3a, "Frais de garde payés en {N} pour le premier enfant à votre charge exclusive ou principale", AideGarde, GardeExclusive, "7GA"),
            Montant(IdQuestionIr.D3b, "Frais de garde payés en {N} pour le deuxième enfant à votre charge exclusive ou principale", AideGarde, GardeExclusive, "7GB"),
            Montant(IdQuestionIr.D3c, "Frais de garde payés en {N} pour le troisième enfant à votre charge exclusive ou principale", AideGarde, GardeExclusive, "7GC"),
            Montant(IdQuestionIr.D3d, "Frais de garde payés en {N} pour le premier enfant en résidence alternée", AideGarde, GardeAlternee, "7GE"),
            Montant(IdQuestionIr.D3e, "Frais de garde payés en {N} pour le deuxième enfant en résidence alternée", AideGarde, GardeAlternee, "7GF"),
            Montant(IdQuestionIr.D3f, "Frais de garde payés en {N} pour le troisième enfant en résidence alternée", AideGarde, GardeAlternee, "7GG"),
            Porte(IdQuestionIr.D4, "À la fin de {N}, des enfants à votre charge étaient-ils au collège, au lycée ou étudiants (enfants scolarisés) ?",
                AideScolarite + " Les enfants majeurs rattachés ne sont pas pris en charge par ImpotSource.",
                EstOui(IdQuestionIr.F4), ["7EA", "7EC", "7EF", "7EB", "7ED", "7EG"]),
            Entier(IdQuestionIr.D4a, "Combien de ces enfants, à votre charge exclusive ou principale, étaient au collège ?", AideScolarite, ScolariteExclusive, "7EA"),
            Entier(IdQuestionIr.D4b, "Combien de ces enfants, à votre charge exclusive ou principale, étaient au lycée ?", AideScolarite, ScolariteExclusive, "7EC"),
            Entier(IdQuestionIr.D4c, "Combien de ces enfants, à votre charge exclusive ou principale, étaient dans l'enseignement supérieur ?", AideScolarite, ScolariteExclusive, "7EF"),
            Entier(IdQuestionIr.D4d, "Combien de ces enfants en résidence alternée étaient au collège ?", AideScolarite, ScolariteAlternee, "7EB"),
            Entier(IdQuestionIr.D4e, "Combien de ces enfants en résidence alternée étaient au lycée ?", AideScolarite, ScolariteAlternee, "7ED"),
            Entier(IdQuestionIr.D4f, "Combien de ces enfants en résidence alternée étaient dans l'enseignement supérieur ?", AideScolarite, ScolariteAlternee, "7EG"),
        ]),
        new(nameof(IdSectionIr.Pas), TitrePas,
        [
            Montant(IdQuestionIr.P1a, "Quel impôt a été retenu sur vos salaires et pensions en {N} (retenue à la source) ?", AideRetenue,
                ConditionParcours.Ou(NonNul(IdQuestionIr.R1a), NonNul(IdQuestionIr.R3a)), "8HV"),
            Montant(IdQuestionIr.P1b, "Quel impôt a été retenu sur les salaires et pensions de votre conjoint ou partenaire en {N} ?", AideRetenue,
                ConditionParcours.Et(ConditionParcours.Ou(NonNul(IdQuestionIr.R1b), NonNul(IdQuestionIr.R3b)), EnCouple), "8IV"),
            Porte(IdQuestionIr.P2, "Des acomptes d'impôt ou de prélèvements sociaux ont-ils été prélevés sur votre compte en {N} ?",
                "L'administration prélève ces acomptes sur votre compte bancaire, pour des revenus que ne retient ni un employeur ni une caisse de retraite, par exemple des loyers.",
                ConditionParcours.Toujours, ["8HW", "8IW", "8HX", "8IX"]),
            Montant(IdQuestionIr.P2a, "Montant des acomptes d'impôt sur le revenu prélevés en {N}", AideMontantAnnee, EstOui(IdQuestionIr.P2), "8HW"),
            Montant(IdQuestionIr.P2b, "Montant des acomptes d'impôt sur le revenu de votre conjoint ou partenaire prélevés en {N}", AideMontantAnnee,
                ConditionParcours.Et(EstOui(IdQuestionIr.P2), EnCouple), "8IW"),
            Montant(IdQuestionIr.P2c, "Montant des acomptes de prélèvements sociaux prélevés en {N}", AideMontantAnnee, EstOui(IdQuestionIr.P2), "8HX"),
            Montant(IdQuestionIr.P2d, "Montant des acomptes de prélèvements sociaux de votre conjoint ou partenaire prélevés en {N}", AideMontantAnnee,
                ConditionParcours.Et(EstOui(IdQuestionIr.P2), EnCouple), "8IX"),
        ]),
    ];

    /// <summary>Remplace les marqueurs d'année et de taux dans toutes les définitions.</summary>
    internal static IReadOnlyList<DefinitionSection> Injecter(IReadOnlyList<DefinitionSection> sections, string annee, string taux)
    {
        string Remplacer(string t) => t.Replace(MarqueurAnnee, annee, System.StringComparison.Ordinal).Replace(MarqueurTaux, taux, System.StringComparison.Ordinal);
        return sections.Select(s => new DefinitionSection(s.Id, s.Titre, s.Questions.Select(q => q with { Texte = Remplacer(q.Texte), Aide = Remplacer(q.Aide), TexteCouple = q.TexteCouple is null ? null : Remplacer(q.TexteCouple) }).ToList())).ToList();
    }
}

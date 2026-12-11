using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

/// <summary>
/// Table déclarative du parcours « Taxe foncière » (D50, J31) : questions, textes définitifs du rapport du verificateur-fiscal du 2026-12-03 (§ A et § B), mot pour mot, conditions d'affichage, cases et transformations
/// admises. Les textes portent trois marqueurs remplacés à la construction : l'année des revenus, l'année de la taxe et la date d'appréciation en toutes lettres (jamais écrites en dur). Aucune règle fiscale : une réponse
/// est recopiée dans un champ du module, qui reste seul juge de sa validité. Aucune condition ne porte sur un âge, un seuil ou un montant : seulement sur la réponse « oui » d'une question précédente.
/// </summary>
internal static class DefinitionsParcoursTaxeFonciere
{
    /// <summary>Indication de la question T2, visible sous la question et non reprise dans son aide (J54, étapes 3 et 4) : où lire le chiffre sur l'avis et qu'on peut l'importer.</summary>
    internal const string IndicationRevenuNet =
        "Sur l'avis de taxe foncière, à la deuxième page, ligne des bases : si toutes les bases sont égales, c'est en principe le revenu net cadastral. Vous pouvez aussi importer l'avis par « " + TextesImportTaxeFonciere.LibelleImporterAvis + " », en haut.";

    /// <summary>Texte de la question T2 (base du bien) : cité par les textes de l'import (J54, étape 3) pour dire où saisir le revenu net cadastral.</summary>
    internal const string TexteQuestionRevenuNet = "Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ?";

    private const string TitreAvis = "Lire votre avis de taxe foncière";
    private const string TitreSituation = "Votre situation";

    internal const string MarqueurAnnee = "{N}";
    internal const string MarqueurTaxe = "{TAXE}";
    internal const string MarqueurDate = "{J}";

    private const string Oui = "oui";

    private const string AideBase = "Montant en euros entiers, indiqué sur votre avis pour cette ligne. Elle peut différer de la base de la taxe foncière de ce bien, sans jamais la dépasser. Obligatoire si votre avis comporte ce montant.";
    private const string AideTaux = "Pourcentage tel qu'il figure sur votre avis, avec sa virgule et toutes ses décimales, sans l'arrondir. ";
    private const string AideCotisation = "Facultatif. Montant en euros entiers. Il sert seulement à comparer votre avis au recalcul ; vide, ce montant n'est pas comparé.";
    private const string AideFrais = "Frais de gestion de la fiscalité directe locale, perçus par l'État sur ces taxes, en euros entiers. Recopiez-les seulement si votre avis les présente regroupés ainsi ; sinon, laissez vide. Facultatif.";

    /// <summary>Introduction de la section « Votre situation » (deux phrases).</summary>
    internal static readonly string[] IntroductionSituation =
    [
        "Ces questions servent aux allègements liés à votre situation (exonérations et dégrèvements) ; vous pouvez les passer.",
        "Répondez pour la personne au nom de laquelle le bien est imposé (propriétaire ou usufruitier).",
    ];

    internal const string AideIntroductionSituation =
        "Pour un bien commun d'un couple marié ou pacsé, décrivez la situation de l'un ou de l'autre ; pour un bien propre, celle de son propriétaire. ImpotSource indique ensuite, pour chaque allègement, s'il est appliqué ou non, et pourquoi.";

    /// <summary>Texte d'accompagnement du bouton « Reprendre de l'impôt sur le revenu » du module (infobulles inchangées).</summary>
    internal const string TexteReprise =
        "Si vous avez rempli le module Impôt sur le revenu, ce bouton recopie le revenu fiscal de référence et le nombre de parts qu'il a calculés pour les revenus de {N}. La copie est faite une seule fois, au clic ; vous pouvez ensuite modifier ces montants.";

    /// <summary>Renvoi de fin de parcours : ce que le parcours ne demande pas.</summary>
    internal const string Renvoi =
        "Ce parcours ne demande pas : la base de la taxe d'enlèvement des ordures ménagères lue sur l'avis, sa part liée à la quantité de déchets (part incitative), les premières années de mise en œuvre de cette part, la valeur locative cadastrale, ni le maintien d'une exonération perdue. Ils se saisissent dans la vue experte.";

    /// <summary>Message affiché quand T1 est « non ».</summary>
    internal const string MessageSansAvis = "Sans votre avis, ImpotSource ne peut rien recalculer : le calcul part des bases et des taux que vous y lisez.";

    /// <summary>Phrase de la lecture seule du maintien (S6) : un seul élément pour l'origine et la dernière année.</summary>
    internal const string TexteMaintien = "Renseigné dans la vue experte : maintien d'une exonération (dispositif d'origine, dernière année).";

    /// <summary>Cases du module que le parcours ne demande pas (vue experte) : base de la taxe des ordures lue, part incitative, cinq premières années, maintien (origine et dernière année).</summary>
    internal static readonly string[] CodesNonDemandes = ["teom.base", "teom.part-incitative", "teom.cinq-annees", "situation.maintien-origine", "situation.maintien-annee"];

    /// <summary>Choix vide de la question S4 (l'occupation) : il vide la liste du module.</summary>
    internal const string LibelleSansReponse = "Sans réponse";

    private static readonly Dictionary<string, string> NomsDesLignes = new(StringComparer.Ordinal)
    {
        ["commune"] = "Commune",
        ["epci"] = "Intercommunalité",
        ["syndicat"] = "Syndicat de communes",
        ["tse"] = "Taxe spéciale d'équipement",
        ["gemapi"] = "Taxe pour les milieux aquatiques et les inondations",
        ["taxe-idf"] = "Taxe de la région Île-de-France",
        ["teom"] = "Taxe des ordures ménagères",
    };

    private static readonly Dictionary<string, string> DesignationsParCode = new(StringComparer.Ordinal)
    {
        ["teom.base"] = "Taxe des ordures ménagères : base lue sur l'avis",
        ["teom.part-incitative"] = "Taxe des ordures ménagères : part liée à la quantité de déchets (part incitative)",
        ["teom.cinq-annees"] = "Taxe des ordures ménagères : premières années de mise en œuvre de la part incitative",
        ["frais.tfpb-gemapi"] = "Frais de gestion : commune, intercommunalité et taxe pour les milieux aquatiques",
        ["frais.syndicats-taxe-idf"] = "Frais de gestion : syndicats et taxe de la région Île-de-France",
        ["frais.tse"] = "Frais de gestion : taxe spéciale d'équipement",
        ["frais.teom"] = "Frais de gestion : taxe des ordures ménagères",
    };

    private static readonly Dictionary<string, string> SuffixesDesLignes = new(StringComparer.Ordinal)
    {
        ["base"] = "base nette",
        ["taux"] = "taux",
        ["cotisation"] = "cotisation",
    };

    /// <summary>
    /// Désignation d'une case dans la confirmation d'effacement : le nom simple de la ligne puis la nature de la case (aucun sigle, aucun code) ; null pour une case dont le libellé du module convient. Aucun code de case
    /// de la déclaration n'existe pour la taxe foncière : les codes (« epci.base ») sont des clés internes, jamais affichées.
    /// </summary>
    internal static string? Designation(string code)
    {
        if (DesignationsParCode.TryGetValue(code, out var propre))
        {
            return propre;
        }

        var point = code.IndexOf('.', StringComparison.Ordinal);
        return point > 0 && NomsDesLignes.TryGetValue(code[..point], out var nom) && SuffixesDesLignes.TryGetValue(code[(point + 1)..], out var suffixe) ? nom + " : " + suffixe : null;
    }

    private static readonly string[] CodesAvis =
    [
        "revenu-net", "commune.base", "commune.taux", "commune.cotisation", "epci.base", "epci.taux", "epci.cotisation", "syndicat.base", "syndicat.taux", "syndicat.cotisation", "tse.base", "tse.taux", "tse.cotisation",
        "gemapi.base", "gemapi.taux", "gemapi.cotisation", "taxe-idf.base", "taxe-idf.taux", "taxe-idf.cotisation", "teom.taux", "teom.base", "teom.part-incitative", "teom.cinq-annees", "teom.cotisation",
        "frais.tfpb-gemapi", "frais.syndicats-taxe-idf", "frais.tse", "frais.teom", "total", "a-payer",
    ];

    /// <summary>Début de la phrase de la lecture seule d'une case non demandée (rapport du verificateur-fiscal du 2026-12-03, § 6), sans la valeur, ajoutée après « : » ; sans phrase propre, le libellé du module.</summary>
    internal static string LibelleLectureSeule(string code, string libelle) => code switch
    {
        "teom.base" => "Renseigné dans la vue experte : base de la taxe des ordures ménagères lue sur l'avis",
        "teom.part-incitative" => "Renseigné dans la vue experte : part liée à la quantité de déchets (part incitative)",
        "teom.cinq-annees" => "Renseigné dans la vue experte : premières années de mise en œuvre de la part incitative",
        _ => "Renseigné dans la vue experte : " + libelle,
    };

    private static string Id(IdQuestionTaxeFonciere id) => id.ToString();

    private static ConditionParcours EstOui(IdQuestionTaxeFonciere id) => ConditionParcours.ReponseDans(Id(id), Oui);

    private static ConditionParcours AvisSousLesYeux { get; } = EstOui(IdQuestionTaxeFonciere.T1);

    private static DefinitionQuestion Montant(IdQuestionTaxeFonciere id, string texte, string aide, ConditionParcours condition, string code) =>
        new(Id(id), TypeQuestion.Montant, texte, aide, condition, [code], TransformationReponse.Recopie);

    private static DefinitionQuestion Taux(IdQuestionTaxeFonciere id, string texte, string aide, ConditionParcours condition, string code) =>
        new(Id(id), TypeQuestion.Taux, texte, aide, condition, [code], TransformationReponse.Recopie);

    private static DefinitionQuestion Porte(IdQuestionTaxeFonciere id, string texte, string aide, ConditionParcours condition, string[] codes, string[]? associes = null) =>
        new(Id(id), TypeQuestion.OuiNon, texte, aide, condition, codes, TransformationReponse.Porte, CodesAssocies: associes);

    /// <summary>Une ligne de l'avis : sa porte, puis sa base, son taux et sa cotisation (aides de T3a à T3c, « Obligatoire » devenant « Obligatoire si votre avis comporte ce montant »).</summary>
    private static IEnumerable<DefinitionQuestion> Ligne(
        (IdQuestionTaxeFonciere Porte, IdQuestionTaxeFonciere Base, IdQuestionTaxeFonciere Taux, IdQuestionTaxeFonciere Cotisation) ids, string textePorte, string aidePorte, ConditionParcours condition, string nom, string prefixe)
    {
        var codeBase = prefixe + ".base";
        var codeTaux = prefixe + ".taux";
        var codeCotisation = prefixe + ".cotisation";
        yield return Porte(ids.Porte, textePorte, aidePorte, condition, [codeBase, codeTaux, codeCotisation]);
        yield return Montant(ids.Base, "Quelle base votre avis indique-t-il pour " + nom + " (base nette d'imposition) ?", AideBase, EstOui(ids.Porte), codeBase);
        yield return Taux(ids.Taux, "Quel taux votre avis indique-t-il pour " + nom + " (taux d'imposition, en %) ?", AideTaux + "Obligatoire si votre avis comporte ce montant.", EstOui(ids.Porte), codeTaux);
        yield return Montant(ids.Cotisation, "Quel montant votre avis indique-t-il pour " + nom + " (cotisation) ?", AideCotisation, EstOui(ids.Porte), codeCotisation);
    }

    /// <summary>Sections et questions, dans l'ordre d'affichage, avec les marqueurs non remplacés.</summary>
    internal static IReadOnlyList<DefinitionSection> Sections()
    {
        var avis = new List<DefinitionQuestion>
        {
            new(Id(IdQuestionTaxeFonciere.T1), TypeQuestion.OuiNon, "Avez-vous sous les yeux votre avis de taxe foncière {TAXE} ?",
                "Le recalcul porte sur un seul avis à la fois, pour la taxe foncière sur les propriétés bâties. Les terrains (propriétés non bâties) et la taxe d'habitation sur les résidences secondaires ne sont pas pris en compte.",
                ConditionParcours.Toujours, [], TransformationReponse.EtatDeduit, CodesEtat: CodesAvis),
            Montant(IdQuestionTaxeFonciere.T2, TexteQuestionRevenuNet,
                "Montant en euros entiers. C'est la valeur locative cadastrale du bien, diminuée d'une déduction fixée par la loi pour frais de gestion, d'assurance, d'amortissement, d'entretien et de réparation. Si vous ne connaissez que la valeur locative cadastrale, la vue experte propose une base (zone « J'ai la valeur locative cadastrale »). Obligatoire.",
                AvisSousLesYeux, "revenu-net") with { Indication = IndicationRevenuNet },
            Montant(IdQuestionTaxeFonciere.T3a, "Quelle base votre avis indique-t-il pour la commune (base nette d'imposition) ?",
                "Montant en euros entiers, indiqué sur votre avis pour la commune. Elle peut différer de la base de la question précédente, sans jamais la dépasser. Obligatoire.", AvisSousLesYeux, "commune.base"),
            Taux(IdQuestionTaxeFonciere.T3b, "Quel taux votre avis indique-t-il pour la commune (taux d'imposition, en %) ?", AideTaux + "Obligatoire.", AvisSousLesYeux, "commune.taux"),
            Montant(IdQuestionTaxeFonciere.T3c, "Quel montant votre avis indique-t-il pour la commune (cotisation) ?", AideCotisation, AvisSousLesYeux, "commune.cotisation"),
        };
        avis.AddRange(Ligne(
            (IdQuestionTaxeFonciere.T4, IdQuestionTaxeFonciere.T4a, IdQuestionTaxeFonciere.T4b, IdQuestionTaxeFonciere.T4c),
            "Votre avis comporte-t-il un montant pour une intercommunalité (établissement public de coopération intercommunale) ?",
            "Regroupement de communes qui vote chaque année son propre taux de taxe foncière (intercommunalité à fiscalité propre). Répondez « non » si votre avis n'en comporte pas.",
            AvisSousLesYeux, "l'intercommunalité", "epci"));
        avis.AddRange(
        [
            Porte(IdQuestionTaxeFonciere.T5, "Votre avis comporte-t-il une taxe pour l'enlèvement des ordures ménagères ?",
                "Taxe qui finance la collecte et le traitement des déchets des ménages ; elle est calculée sur la base de la taxe foncière (revenu net cadastral). Si votre avis indique une part liée à la quantité de déchets (part incitative), saisissez-la dans la vue experte, zone de la taxe d'enlèvement des ordures ménagères (TEOM).",
                AvisSousLesYeux, ["teom.taux", "teom.cotisation"], ["teom.base", "teom.part-incitative", "teom.cinq-annees"]),
            Taux(IdQuestionTaxeFonciere.T5a, "Quel taux votre avis indique-t-il pour cette taxe (taux, en %) ?", AideTaux + "Obligatoire si votre avis comporte cette taxe.", EstOui(IdQuestionTaxeFonciere.T5), "teom.taux"),
            Montant(IdQuestionTaxeFonciere.T5b, "Quel montant votre avis indique-t-il pour cette taxe (cotisation) ?", AideCotisation, EstOui(IdQuestionTaxeFonciere.T5), "teom.cotisation"),
            Porte(IdQuestionTaxeFonciere.T6, "Votre avis comporte-t-il d'autres lignes ?",
                "Par exemple un syndicat de communes, une taxe spéciale d'équipement, une taxe pour les milieux aquatiques et les inondations, ou une taxe de la région Île-de-France. Les frais de gestion et les totaux se saisissent plus bas.",
                AvisSousLesYeux,
                [
                    "syndicat.base", "syndicat.taux", "syndicat.cotisation", "tse.base", "tse.taux", "tse.cotisation", "gemapi.base", "gemapi.taux", "gemapi.cotisation", "taxe-idf.base", "taxe-idf.taux", "taxe-idf.cotisation",
                ]),
        ]);
        var autres = EstOui(IdQuestionTaxeFonciere.T6);
        avis.AddRange(Ligne(
            (IdQuestionTaxeFonciere.T7, IdQuestionTaxeFonciere.T7a, IdQuestionTaxeFonciere.T7b, IdQuestionTaxeFonciere.T7c), "Votre avis comporte-t-il un montant pour un syndicat de communes ?",
            "Groupement de communes sans fiscalité propre au profit duquel une imposition s'ajoute à la taxe foncière.", autres, "le syndicat de communes", "syndicat"));
        avis.AddRange(Ligne(
            (IdQuestionTaxeFonciere.T8, IdQuestionTaxeFonciere.T8a, IdQuestionTaxeFonciere.T8b, IdQuestionTaxeFonciere.T8c), "Votre avis comporte-t-il un montant pour une taxe spéciale d'équipement ?",
            "Taxe perçue, en plus de la taxe foncière, au profit de certains établissements publics, notamment fonciers.", autres, "la taxe spéciale d'équipement", "tse"));
        avis.AddRange(Ligne(
            (IdQuestionTaxeFonciere.T9, IdQuestionTaxeFonciere.T9a, IdQuestionTaxeFonciere.T9b, IdQuestionTaxeFonciere.T9c), "Votre avis comporte-t-il une taxe pour les milieux aquatiques et les inondations (taxe GEMAPI) ?",
            "Taxe que peuvent instituer les communes compétentes pour financer la gestion des milieux aquatiques et la prévention des inondations.", autres, "la taxe pour les milieux aquatiques et les inondations", "gemapi"));
        avis.AddRange(Ligne(
            (IdQuestionTaxeFonciere.T10, IdQuestionTaxeFonciere.T10a, IdQuestionTaxeFonciere.T10b, IdQuestionTaxeFonciere.T10c),
            "Votre avis comporte-t-il une taxe de la région Île-de-France (taxe additionnelle spéciale annuelle d'Île-de-France) ?",
            "Taxe perçue au profit de la région d'Île-de-France pour financer des investissements en faveur des transports en commun.", autres, "la taxe de la région Île-de-France", "taxe-idf"));

        var comparer = EstOui(IdQuestionTaxeFonciere.T11);
        avis.AddRange(
        [
            Porte(IdQuestionTaxeFonciere.T11, "Voulez-vous comparer les montants totaux de votre avis au recalcul ?",
                "Facultatif. Recopiez seulement les montants que votre avis indique ; vide, un montant n'est pas comparé. La comparaison n'a aucun effet sur le calcul.", AvisSousLesYeux,
                ["frais.tfpb-gemapi", "frais.syndicats-taxe-idf", "frais.tse", "frais.teom", "total", "a-payer"]),
            Montant(IdQuestionTaxeFonciere.T11a, "Quels frais de gestion votre avis indique-t-il pour la commune, l'intercommunalité et la taxe pour les milieux aquatiques ?", AideFrais, comparer, "frais.tfpb-gemapi"),
            Montant(IdQuestionTaxeFonciere.T11b, "Quels frais de gestion votre avis indique-t-il pour les syndicats et la taxe de la région Île-de-France ?", AideFrais,
                ConditionParcours.Et(comparer, ConditionParcours.Ou(EstOui(IdQuestionTaxeFonciere.T7), EstOui(IdQuestionTaxeFonciere.T10))), "frais.syndicats-taxe-idf"),
            Montant(IdQuestionTaxeFonciere.T11c, "Quels frais de gestion votre avis indique-t-il pour la taxe spéciale d'équipement ?", AideFrais, ConditionParcours.Et(comparer, EstOui(IdQuestionTaxeFonciere.T8)), "frais.tse"),
            Montant(IdQuestionTaxeFonciere.T11d, "Quels frais de gestion votre avis indique-t-il pour la taxe des ordures ménagères ?", AideFrais, ConditionParcours.Et(comparer, EstOui(IdQuestionTaxeFonciere.T5)), "frais.teom"),
            Montant(IdQuestionTaxeFonciere.T11e, "Quel total votre avis indique-t-il, frais compris ?", AideCotisation, comparer, "total"),
            Montant(IdQuestionTaxeFonciere.T11f, "Quel montant à payer votre avis indique-t-il ?", "Facultatif. Il peut être nul si le total est trop faible pour être mis en recouvrement.", comparer, "a-payer"),
        ]);

        List<DefinitionQuestion> situation =
        [
            new(Id(IdQuestionTaxeFonciere.S1), TypeQuestion.Date, "Quelle est votre date de naissance ?",
                "Au format jj/mm/aaaa. Facultatif. ImpotSource en déduit seul les allègements liés à l'âge ; il ne vous demande pas votre âge.", ConditionParcours.Toujours, ["situation.date-naissance"], TransformationReponse.Recopie),
            new(Id(IdQuestionTaxeFonciere.S2), TypeQuestion.OuiNon, "Recevez-vous le minimum vieillesse (allocation de solidarité aux personnes âgées) ou l'allocation supplémentaire d'invalidité ?",
                "Répondez pour le {J}. Facultatif. Ces allocations ouvrent droit, pour l'habitation principale, à une exonération sans condition de revenu ni d'âge.", ConditionParcours.Toujours, ["situation.aspa-asi"], TransformationReponse.CaseCochee),
            new(Id(IdQuestionTaxeFonciere.S3), TypeQuestion.OuiNon, "Recevez-vous l'allocation aux adultes handicapés ?",
                "Répondez pour le {J}. Facultatif. L'exonération de l'habitation principale des titulaires de cette allocation, soumise à une condition de revenu, est prévue par la doctrine administrative (BOFiP) ; aucune base légale n'a été trouvée sur Légifrance.",
                ConditionParcours.Toujours, ["situation.aah"], TransformationReponse.CaseCochee),
            new(Id(IdQuestionTaxeFonciere.S4), TypeQuestion.Choix, "Habitez-vous ce logement ?",
                "Répondez pour le {J}. L'habitation principale est le logement où vous vivez de façon habituelle la plus grande partie de l'année (votre domicile fiscal), avec ses dépendances. Facultatif ; sans réponse, les allègements qui dépendent de l'occupation ne sont pas appliqués.",
                ConditionParcours.Toujours, ["situation.occupation"], TransformationReponse.ChoixParmiCodes,
                LibelleChoixVide: LibelleSansReponse,
                Choix:
                [
                    new("habitationPrincipale", "Oui, j'y vis la plus grande partie de l'année (habitation principale)"),
                    new("autreLogementHabite", "Oui, mais ce n'est pas mon habitation principale (par exemple une résidence secondaire)"),
                    new("nonHabite", "Non (par exemple logement loué, ou mis à la disposition exclusive d'une autre personne)"),
                ]),
            Porte(IdQuestionTaxeFonciere.S5, "Possédez-vous ce logement avec d'autres personnes (indivision) ?",
                "Un bien commun d'époux mariés sous un régime de communauté n'est pas une indivision. En indivision, une exonération liée à votre situation n'est accordée que dans la limite de la part de taxe qui vous revient, si vous disposez vous-même d'un logement dans l'immeuble. ImpotSource ne traite pas le cas particulier de l'indivision successorale entre le conjoint ou partenaire lié par un pacte civil de solidarité survivant et les autres héritiers. Facultatif.",
                ConditionParcours.Toujours, ["situation.quote-part"]),
            new(Id(IdQuestionTaxeFonciere.S5a), TypeQuestion.Pourcentage, "Quelle est votre part dans ce logement (quote-part, en %) ?",
                "Pourcentage, avec sa virgule si besoin, plus grand que 0 et au plus égal à 100. ImpotSource la retient comme part de la taxe qui vous revient. Vide, la part est de 100 %. Elle ne réduit pas le dégrèvement des personnes âgées de condition modeste, accordé une seule fois par logement.",
                EstOui(IdQuestionTaxeFonciere.S5), ["situation.quote-part"], TransformationReponse.Recopie),
            Montant(IdQuestionTaxeFonciere.S7a, "Quel est le revenu fiscal de référence de votre foyer pour les revenus de {N} ?",
                "Montant en euros entiers. Facultatif ; sans lui, les allègements soumis à une condition de revenu ne sont pas appliqués.", ConditionParcours.Toujours, "situation.rfr"),
            new(Id(IdQuestionTaxeFonciere.S7b), TypeQuestion.Parts, "Combien de parts compte votre foyer pour l'impôt sur les revenus de {N} (nombre de parts) ?",
                "Avec sa virgule si besoin (par exemple 2,5). Facultatif.", ConditionParcours.Toujours, ["situation.parts"], TransformationReponse.Recopie),
        ];

        return
        [
            new(nameof(IdSectionTaxeFonciere.Avis), TitreAvis, avis),
            new(nameof(IdSectionTaxeFonciere.Situation), TitreSituation, situation),
        ];
    }

    /// <summary>Remplace les marqueurs de l'année des revenus, de l'année de la taxe et de la date d'appréciation dans les textes et les aides.</summary>
    internal static IReadOnlyList<DefinitionSection> Injecter(IReadOnlyList<DefinitionSection> sections, string annee, string taxe, string date) =>
        sections.Select(s => new DefinitionSection(s.Id, s.Titre, s.Questions.Select(q => q with { Texte = Remplacer(q.Texte, annee, taxe, date), Aide = Remplacer(q.Aide, annee, taxe, date) }).ToList())).ToList();

    /// <summary>Remplace les trois marqueurs dans un texte.</summary>
    internal static string Remplacer(string texte, string annee, string taxe, string date) =>
        texte.Replace(MarqueurAnnee, annee, StringComparison.Ordinal).Replace(MarqueurTaxe, taxe, StringComparison.Ordinal).Replace(MarqueurDate, date, StringComparison.Ordinal);
}

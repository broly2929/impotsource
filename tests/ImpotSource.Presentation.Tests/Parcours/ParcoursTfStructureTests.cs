using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Structure du parcours « Taxe foncière » (D50, J31) : sections, ordre (T6 à T10 avant T11), textes mot pour mot du rapport du verificateur-fiscal du 2026-12-03 (§ A et § B), types, cases, transformations,
/// conditions déclaratives (jamais un âge, un seuil ou un montant), couverture des champs du module. « {N} » = année des revenus, « {TAXE} » = année de la taxe (revenus + 1), « {J} » = date d'appréciation en toutes lettres.
/// </summary>
public class ParcoursTfStructureTests
{
    private const string BaseAvis = "Montant en euros entiers, indiqué sur votre avis pour cette ligne. Elle peut différer de la base de la taxe foncière de ce bien, sans jamais la dépasser. Obligatoire si votre avis comporte ce montant.";
    private const string TauxAvis = "Pourcentage tel qu'il figure sur votre avis, avec sa virgule et toutes ses décimales, sans l'arrondir. Obligatoire";
    private const string CotisationAvis = "Facultatif. Montant en euros entiers. Il sert seulement à comparer votre avis au recalcul ; vide, ce montant n'est pas comparé.";
    private const string AideFrais = "Frais de gestion de la fiscalité directe locale, perçus par l'État sur ces taxes, en euros entiers. Recopiez-les seulement si votre avis les présente regroupés ainsi ; sinon, laissez vide. Facultatif.";

    private static readonly string[] IdsDansLOrdre =
    [
        "T1", "T2", "T3a", "T3b", "T3c", "T4", "T4a", "T4b", "T4c", "T5", "T5a", "T5b",
        "T6", "T7", "T7a", "T7b", "T7c", "T8", "T8a", "T8b", "T8c", "T9", "T9a", "T9b", "T9c", "T10", "T10a", "T10b", "T10c",
        "T11", "T11a", "T11b", "T11c", "T11d", "T11e", "T11f",
        "S1", "S2", "S3", "S4", "S5", "S5a", "S7a", "S7b",
    ];

    // Identifiant, texte, aide (rapport § A et § B, mot pour mot ; marqueurs de l'année et de la date).
    public static TheoryData<string, string, string> Textes => new()
    {
        { "T1", "Avez-vous sous les yeux votre avis de taxe foncière {TAXE} ?", "Le recalcul porte sur un seul avis à la fois, pour la taxe foncière sur les propriétés bâties. Les terrains (propriétés non bâties) et la taxe d'habitation sur les résidences secondaires ne sont pas pris en compte." },
        { "T2", "Quelle est la base de la taxe foncière de ce bien (revenu net cadastral) ?", "Montant en euros entiers, indiqué sur votre avis ; ImpotSource n'en reproduit pas l'intitulé. C'est la valeur locative cadastrale du bien, diminuée d'une déduction fixée par la loi pour frais de gestion, d'assurance, d'amortissement, d'entretien et de réparation. Si vous ne connaissez que la valeur locative cadastrale, la vue experte propose une base (zone « J'ai la valeur locative cadastrale »). Obligatoire." },
        { "T3a", "Quelle base votre avis indique-t-il pour la commune (base nette d'imposition) ?", "Montant en euros entiers, indiqué sur votre avis pour la commune. Elle peut différer de la base de la question précédente, sans jamais la dépasser. Obligatoire." },
        { "T3b", "Quel taux votre avis indique-t-il pour la commune (taux d'imposition, en %) ?", TauxAvis + "." },
        { "T3c", "Quel montant votre avis indique-t-il pour la commune (cotisation) ?", CotisationAvis },
        { "T4", "Votre avis comporte-t-il un montant pour une intercommunalité (établissement public de coopération intercommunale) ?", "Regroupement de communes qui vote chaque année son propre taux de taxe foncière (intercommunalité à fiscalité propre). Répondez « non » si votre avis n'en comporte pas." },
        { "T4a", "Quelle base votre avis indique-t-il pour l'intercommunalité (base nette d'imposition) ?", BaseAvis },
        { "T4b", "Quel taux votre avis indique-t-il pour l'intercommunalité (taux d'imposition, en %) ?", TauxAvis + " si votre avis comporte ce montant." },
        { "T4c", "Quel montant votre avis indique-t-il pour l'intercommunalité (cotisation) ?", CotisationAvis },
        { "T5", "Votre avis comporte-t-il une taxe pour l'enlèvement des ordures ménagères ?", "Taxe qui finance la collecte et le traitement des déchets des ménages ; elle est calculée sur la base de la taxe foncière (revenu net cadastral). Si votre avis indique une part liée à la quantité de déchets (part incitative), saisissez-la dans la vue experte, zone de la taxe d'enlèvement des ordures ménagères (TEOM)." },
        { "T5a", "Quel taux votre avis indique-t-il pour cette taxe (taux, en %) ?", TauxAvis + " si votre avis comporte cette taxe." },
        { "T5b", "Quel montant votre avis indique-t-il pour cette taxe (cotisation) ?", CotisationAvis },
        { "T6", "Votre avis comporte-t-il d'autres lignes ?", "Par exemple un syndicat de communes, une taxe spéciale d'équipement, une taxe pour les milieux aquatiques et les inondations, ou une taxe de la région Île-de-France. Les frais de gestion et les totaux se saisissent plus bas." },
        { "T7", "Votre avis comporte-t-il un montant pour un syndicat de communes ?", "Groupement de communes sans fiscalité propre au profit duquel une imposition s'ajoute à la taxe foncière." },
        { "T7a", "Quelle base votre avis indique-t-il pour le syndicat de communes (base nette d'imposition) ?", BaseAvis },
        { "T7b", "Quel taux votre avis indique-t-il pour le syndicat de communes (taux d'imposition, en %) ?", TauxAvis + " si votre avis comporte ce montant." },
        { "T7c", "Quel montant votre avis indique-t-il pour le syndicat de communes (cotisation) ?", CotisationAvis },
        { "T8", "Votre avis comporte-t-il un montant pour une taxe spéciale d'équipement ?", "Taxe perçue, en plus de la taxe foncière, au profit de certains établissements publics, notamment fonciers." },
        { "T8a", "Quelle base votre avis indique-t-il pour la taxe spéciale d'équipement (base nette d'imposition) ?", BaseAvis },
        { "T8b", "Quel taux votre avis indique-t-il pour la taxe spéciale d'équipement (taux d'imposition, en %) ?", TauxAvis + " si votre avis comporte ce montant." },
        { "T8c", "Quel montant votre avis indique-t-il pour la taxe spéciale d'équipement (cotisation) ?", CotisationAvis },
        { "T9", "Votre avis comporte-t-il une taxe pour les milieux aquatiques et les inondations (taxe GEMAPI) ?", "Taxe que peuvent instituer les communes compétentes pour financer la gestion des milieux aquatiques et la prévention des inondations." },
        { "T9a", "Quelle base votre avis indique-t-il pour la taxe pour les milieux aquatiques et les inondations (base nette d'imposition) ?", BaseAvis },
        { "T9b", "Quel taux votre avis indique-t-il pour la taxe pour les milieux aquatiques et les inondations (taux d'imposition, en %) ?", TauxAvis + " si votre avis comporte ce montant." },
        { "T9c", "Quel montant votre avis indique-t-il pour la taxe pour les milieux aquatiques et les inondations (cotisation) ?", CotisationAvis },
        { "T10", "Votre avis comporte-t-il une taxe de la région Île-de-France (taxe additionnelle spéciale annuelle d'Île-de-France) ?", "Taxe perçue au profit de la région d'Île-de-France pour financer des investissements en faveur des transports en commun." },
        { "T10a", "Quelle base votre avis indique-t-il pour la taxe de la région Île-de-France (base nette d'imposition) ?", BaseAvis },
        { "T10b", "Quel taux votre avis indique-t-il pour la taxe de la région Île-de-France (taux d'imposition, en %) ?", TauxAvis + " si votre avis comporte ce montant." },
        { "T10c", "Quel montant votre avis indique-t-il pour la taxe de la région Île-de-France (cotisation) ?", CotisationAvis },
        { "T11", "Voulez-vous comparer les montants totaux de votre avis au recalcul ?", "Facultatif. Recopiez seulement les montants que votre avis indique ; vide, un montant n'est pas comparé. La comparaison n'a aucun effet sur le calcul." },
        { "T11a", "Quels frais de gestion votre avis indique-t-il pour la commune, l'intercommunalité et la taxe pour les milieux aquatiques ?", AideFrais },
        { "T11b", "Quels frais de gestion votre avis indique-t-il pour les syndicats et la taxe de la région Île-de-France ?", AideFrais },
        { "T11c", "Quels frais de gestion votre avis indique-t-il pour la taxe spéciale d'équipement ?", AideFrais },
        { "T11d", "Quels frais de gestion votre avis indique-t-il pour la taxe des ordures ménagères ?", AideFrais },
        { "T11e", "Quel total votre avis indique-t-il, frais compris ?", CotisationAvis },
        { "T11f", "Quel montant à payer votre avis indique-t-il ?", "Facultatif. Il peut être nul si le total est trop faible pour être mis en recouvrement." },
        { "S1", "Quelle est votre date de naissance ?", "Au format jj/mm/aaaa. Facultatif. ImpotSource en déduit seul les allègements liés à l'âge ; il ne vous demande pas votre âge." },
        { "S2", "Recevez-vous le minimum vieillesse (allocation de solidarité aux personnes âgées) ou l'allocation supplémentaire d'invalidité ?", "Répondez pour le {J}. Facultatif. Ces allocations ouvrent droit, pour l'habitation principale, à une exonération sans condition de revenu ni d'âge." },
        { "S3", "Recevez-vous l'allocation aux adultes handicapés ?", "Répondez pour le {J}. Facultatif. L'exonération de l'habitation principale des titulaires de cette allocation, soumise à une condition de revenu, est prévue par la doctrine administrative (BOFiP) ; aucune base légale n'a été trouvée sur Légifrance." },
        { "S4", "Habitez-vous ce logement ?", "Répondez pour le {J}. L'habitation principale est le logement où vous vivez de façon habituelle la plus grande partie de l'année (votre domicile fiscal), avec ses dépendances. Facultatif ; sans réponse, les allègements qui dépendent de l'occupation ne sont pas appliqués." },
        { "S5", "Possédez-vous ce logement avec d'autres personnes (indivision) ?", "Un bien commun d'époux mariés sous un régime de communauté n'est pas une indivision. En indivision, une exonération liée à votre situation n'est accordée que dans la limite de la part de taxe qui vous revient, si vous disposez vous-même d'un logement dans l'immeuble. ImpotSource ne traite pas le cas particulier de l'indivision successorale entre le conjoint ou partenaire lié par un pacte civil de solidarité survivant et les autres héritiers. Facultatif." },
        { "S5a", "Quelle est votre part dans ce logement (quote-part, en %) ?", "Pourcentage, avec sa virgule si besoin, plus grand que 0 et au plus égal à 100. ImpotSource la retient comme part de la taxe qui vous revient. Vide, la part est de 100 %. Elle ne réduit pas le dégrèvement des personnes âgées de condition modeste, accordé une seule fois par logement." },
        { "S7a", "Quel est le revenu fiscal de référence de votre foyer pour les revenus de {N} ?", "Montant en euros entiers. Facultatif ; sans lui, les allègements soumis à une condition de revenu ne sont pas appliqués." },
        { "S7b", "Combien de parts compte votre foyer pour l'impôt sur les revenus de {N} (nombre de parts) ?", "Avec sa virgule si besoin (par exemple 2,5). Facultatif." },
    };

    private static string Injecter(string t) => t.Replace("{N}", "2025", StringComparison.Ordinal).Replace("{TAXE}", "2026", StringComparison.Ordinal).Replace("{J}", "1er janvier 2026", StringComparison.Ordinal);

    [Fact]
    public void Les_deux_sections_sont_titrees_et_ordonnees()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(["Lire votre avis de taxe foncière", "Votre situation"], p.Sections.Select(s => s.Titre).ToArray());
        Assert.Equal(["Avis", "Situation"], p.Sections.Select(s => s.Id).ToArray());
        Assert.Same(p.Sections[0], p.SectionAvis);
        Assert.Same(p.Sections[1], p.SectionSituation);
        Assert.Equal(IdsDansLOrdre.Take(36).ToArray(), p.SectionAvis.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(IdsDansLOrdre.Skip(36).ToArray(), p.SectionSituation.Questions.Select(q => q.Id).ToArray());
    }

    [Fact]
    public void Les_questions_sont_dans_l_ordre_du_rapport_avec_les_autres_lignes_T6_a_T10_avant_les_frais_et_totaux_T11()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(IdsDansLOrdre, p.Questions.Select(q => q.Id).ToArray());
        Assert.Equal(IdsDansLOrdre.Length, p.Questions.Select(q => q.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [MemberData(nameof(Textes))]
    public void Le_texte_et_l_aide_de_chaque_question_sont_ceux_du_rapport_mot_pour_mot(string id, string texte, string aide)
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(Injecter(texte), p[id].Texte);
        Assert.Equal(Injecter(aide), p[id].Aide);
        Assert.Equal(p[id].Aide, p[id].Infobulle);
        Assert.Equal("Aide : " + p[id].Texte, p[id].NomAccessibleAide);
    }

    [Fact]
    public void Toutes_les_questions_du_rapport_sont_couvertes_par_les_textes_attendus()
    {
        Assert.Equal(IdsDansLOrdre, Textes.Select(t => (string)t[0]).ToArray());
    }

    [Fact]
    public void L_annee_de_la_taxe_l_annee_des_revenus_et_la_date_d_appreciation_viennent_du_millesime_jamais_du_texte()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(2025, m.AnneeRevenus);
        Assert.Equal(2026, m.AnneeImposition);
        Assert.Equal(new DateOnly(2026, 1, 1), m.DateAppreciation);
        Assert.Contains("taxe foncière 2026", p["T1"].Texte, StringComparison.Ordinal);
        Assert.Contains("revenus de 2025", p["S7a"].Texte, StringComparison.Ordinal);
        Assert.Contains("pour le 1er janvier 2026.", p["S2"].Aide, StringComparison.Ordinal);
        Assert.DoesNotContain("{", string.Concat(p.Questions.Select(q => q.Texte + q.Aide)), StringComparison.Ordinal);
        Assert.DoesNotContain("{", p.TexteReprise + p.Renvoi, StringComparison.Ordinal);
    }

    [Fact]
    public void L_introduction_de_la_situation_la_reprise_le_renvoi_et_le_message_sans_avis_sont_ceux_du_rapport()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(
            ["Ces questions servent aux allègements liés à votre situation (exonérations et dégrèvements) ; vous pouvez les passer.", "Répondez pour la personne au nom de laquelle le bien est imposé (propriétaire ou usufruitier)."],
            p.IntroductionSituation.ToArray());
        Assert.Equal(
            "Pour un bien commun d'un couple marié ou pacsé, décrivez la situation de l'un ou de l'autre ; pour un bien propre, celle de son propriétaire. ImpotSource indique ensuite, pour chaque allègement, s'il est appliqué ou non, et pourquoi.",
            p.AideIntroductionSituation);
        Assert.Equal(
            "Si vous avez rempli le module Impôt sur le revenu, ce bouton recopie le revenu fiscal de référence et le nombre de parts qu'il a calculés pour les revenus de 2025. La copie est faite une seule fois, au clic ; vous pouvez ensuite modifier ces montants.",
            p.TexteReprise);
        Assert.Equal(
            "Ce parcours ne demande pas : la base de la taxe d'enlèvement des ordures ménagères lue sur l'avis, sa part liée à la quantité de déchets (part incitative), les premières années de mise en œuvre de cette part, la valeur locative cadastrale, ni le maintien d'une exonération perdue. Ils se saisissent dans la vue experte.",
            p.Renvoi);
        Assert.Equal(string.Empty, p.MessageSansAvis);
        p["T1"].Reponse = "non";
        Assert.Equal("Sans votre avis, ImpotSource ne peut rien recalculer : le calcul part des bases et des taux que vous y lisez.", p.MessageSansAvis);
        p["T1"].Reponse = "oui";
        Assert.Equal(string.Empty, p.MessageSansAvis);
    }

    [Fact]
    public void Les_types_les_cases_et_les_transformations_sont_ceux_du_rapport()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        void Verifier(string id, TypeQuestion type, string[] codes, bool porte)
        {
            Assert.Equal(type, p[id].Type);
            Assert.Equal(codes, p[id].Codes.ToArray());
            Assert.Equal(porte, p[id].EstPorte);
        }

        Verifier("T1", TypeQuestion.OuiNon, [], false);
        Verifier("T2", TypeQuestion.Montant, ["revenu-net"], false);
        Verifier("T3a", TypeQuestion.Montant, ["commune.base"], false);
        Verifier("T3b", TypeQuestion.Taux, ["commune.taux"], false);
        Verifier("T3c", TypeQuestion.Montant, ["commune.cotisation"], false);
        Verifier("T4", TypeQuestion.OuiNon, ["epci.base", "epci.taux", "epci.cotisation"], true);
        Verifier("T5", TypeQuestion.OuiNon, ["teom.taux", "teom.cotisation"], true);
        Verifier("T5a", TypeQuestion.Taux, ["teom.taux"], false);
        Verifier("T5b", TypeQuestion.Montant, ["teom.cotisation"], false);
        Verifier("T6", TypeQuestion.OuiNon, ["syndicat.base", "syndicat.taux", "syndicat.cotisation", "tse.base", "tse.taux", "tse.cotisation", "gemapi.base", "gemapi.taux", "gemapi.cotisation", "taxe-idf.base", "taxe-idf.taux", "taxe-idf.cotisation"], true);
        Verifier("T7", TypeQuestion.OuiNon, ["syndicat.base", "syndicat.taux", "syndicat.cotisation"], true);
        Verifier("T8", TypeQuestion.OuiNon, ["tse.base", "tse.taux", "tse.cotisation"], true);
        Verifier("T9", TypeQuestion.OuiNon, ["gemapi.base", "gemapi.taux", "gemapi.cotisation"], true);
        Verifier("T10", TypeQuestion.OuiNon, ["taxe-idf.base", "taxe-idf.taux", "taxe-idf.cotisation"], true);
        Verifier("T11", TypeQuestion.OuiNon, ["frais.tfpb-gemapi", "frais.syndicats-taxe-idf", "frais.tse", "frais.teom", "total", "a-payer"], true);
        Verifier("T11a", TypeQuestion.Montant, ["frais.tfpb-gemapi"], false);
        Verifier("T11b", TypeQuestion.Montant, ["frais.syndicats-taxe-idf"], false);
        Verifier("T11c", TypeQuestion.Montant, ["frais.tse"], false);
        Verifier("T11d", TypeQuestion.Montant, ["frais.teom"], false);
        Verifier("T11e", TypeQuestion.Montant, ["total"], false);
        Verifier("T11f", TypeQuestion.Montant, ["a-payer"], false);
        Verifier("S1", TypeQuestion.Date, ["situation.date-naissance"], false);
        Verifier("S2", TypeQuestion.OuiNon, ["situation.aspa-asi"], false);
        Verifier("S3", TypeQuestion.OuiNon, ["situation.aah"], false);
        Verifier("S4", TypeQuestion.Choix, ["situation.occupation"], false);
        Verifier("S5", TypeQuestion.OuiNon, ["situation.quote-part"], true);
        Verifier("S5a", TypeQuestion.Pourcentage, ["situation.quote-part"], false);
        Verifier("S7a", TypeQuestion.Montant, ["situation.rfr"], false);
        Verifier("S7b", TypeQuestion.Parts, ["situation.parts"], false);
        foreach (var id in new[] { "T4a", "T7a", "T8a", "T9a", "T10a" })
        {
            Assert.Equal(TypeQuestion.Montant, p[id].Type);
        }

        foreach (var id in new[] { "T4b", "T7b", "T8b", "T9b", "T10b" })
        {
            Assert.Equal(TypeQuestion.Taux, p[id].Type);
        }

        Assert.True(p["S1"].EstTexte);
        Assert.True(p["S5a"].EstTexte);
        Assert.True(p["S7b"].EstTexte);
        Assert.True(p["S4"].EstChoix);
        Assert.False(p["T3b"].EstOuiNon);
        Assert.All(p.Questions, q => Assert.Equal(string.Empty, q.CodesAffiches));
    }

    [Fact]
    public void Le_choix_de_l_occupation_porte_les_trois_libelles_du_rapport()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(
            [
                ("habitationPrincipale", "Oui, j'y vis la plus grande partie de l'année (habitation principale)"),
                ("autreLogementHabite", "Oui, mais ce n'est pas mon habitation principale (par exemple une résidence secondaire)"),
                ("nonHabite", "Non (par exemple logement loué, ou mis à la disposition exclusive d'une autre personne)"),
            ],
            p["S4"].Choix.Select(c => (c.Valeur, c.Libelle)).ToArray());
    }

    [Fact]
    public void T1_est_un_etat_deduit_sans_case_et_les_autres_portes_sont_des_portes()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Empty(p["T1"].Codes);
        Assert.False(p["T1"].EstPorte);
        Assert.All(new[] { "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "S5" }, id => Assert.True(p[id].EstPorte, id));
    }

    [Fact]
    public void Les_conditions_d_affichage_sont_celles_du_rapport()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        void Conditions(string id, params string[] references) => Assert.Equal(references, p[id].Condition.QuestionsReferencees.ToArray());

        Assert.Empty(p["T1"].Condition.QuestionsReferencees);
        foreach (var id in new[] { "T2", "T3a", "T3b", "T3c", "T4", "T5", "T6", "T11" })
        {
            Conditions(id, "T1");
        }

        foreach (var id in new[] { "T4a", "T4b", "T4c" })
        {
            Conditions(id, "T4");
        }

        foreach (var id in new[] { "T5a", "T5b" })
        {
            Conditions(id, "T5");
        }

        foreach (var id in new[] { "T7", "T8", "T9", "T10" })
        {
            Conditions(id, "T6");
        }

        Conditions("T7a", "T7");
        Conditions("T8c", "T8");
        Conditions("T9b", "T9");
        Conditions("T10a", "T10");
        Conditions("T11a", "T11");
        Conditions("T11b", "T11", "T7", "T10");
        Conditions("T11c", "T11", "T8");
        Conditions("T11d", "T11", "T5");
        Conditions("T11e", "T11");
        Conditions("T11f", "T11");
        foreach (var id in new[] { "S1", "S2", "S3", "S4", "S5", "S7a", "S7b" })
        {
            Assert.Empty(p[id].Condition.QuestionsReferencees);
        }

        Conditions("S5a", "S5");
    }

    [Fact]
    public void Aucune_condition_ne_depend_d_un_age_d_un_seuil_d_un_montant_ou_d_une_date_et_ne_reference_que_des_questions_precedentes_de_type_oui_ou_non()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var positions = p.Questions.Select((q, i) => (q.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);
        foreach (var q in p.Questions)
        {
            foreach (var reference in q.Condition.QuestionsReferencees)
            {
                Assert.True(positions[reference] < positions[q.Id], $"{q.Id} référence {reference}, qui ne précède pas");
                Assert.Equal(TypeQuestion.OuiNon, p[reference].Type);
            }
        }

        var source = SourceDefinitions();
        Assert.DoesNotContain("NonNul(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Annee", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Seuil", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Age", source, StringComparison.Ordinal);
    }

    private static string SourceDefinitions()
    {
        var dossier = AppContext.BaseDirectory;
        while (dossier is not null && !Directory.Exists(Path.Combine(dossier, "src", "ImpotSource.Presentation")))
        {
            dossier = Path.GetDirectoryName(dossier);
        }

        Assert.NotNull(dossier);
        var chemin = Path.Combine(dossier!, "src", "ImpotSource.Presentation", "Modules", "TaxeFonciere", "Parcours", "DefinitionsParcoursTaxeFonciere.cs");
        // Les conditions sont dans la table ; le code des conditions (hors textes) ne cite ni année, ni seuil, ni âge.
        return string.Join('\n', File.ReadAllLines(chemin).Where(l => l.Contains("ConditionParcours", StringComparison.Ordinal) || l.Contains("EstOui", StringComparison.Ordinal)));
    }

    [Fact]
    public void Chaque_champ_du_module_est_soit_couvert_par_une_question_soit_non_demande_jamais_les_deux_jamais_aucun()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        var tous = OutilsParcoursTf.Textes(m).Keys.ToList();
        Assert.Equal(39, tous.Count);
        var couverts = p.Questions.SelectMany(q => q.Codes).Distinct(StringComparer.Ordinal).ToList();
        Assert.Equal(34, couverts.Count);
        Assert.Equal(tous.Count, couverts.Count + OutilsParcoursTf.CodesNonDemandes.Length);
        Assert.Empty(couverts.Intersect(OutilsParcoursTf.CodesNonDemandes, StringComparer.Ordinal));
        Assert.Equal(tous.OrderBy(c => c, StringComparer.Ordinal), couverts.Concat(OutilsParcoursTf.CodesNonDemandes).OrderBy(c => c, StringComparer.Ordinal));
        Assert.Equal(OutilsParcoursTf.CodesNonDemandes.OrderBy(c => c, StringComparer.Ordinal), p.CodesNonDemandes.OrderBy(c => c, StringComparer.Ordinal));
        Assert.Empty(p.Renvois);
    }
}

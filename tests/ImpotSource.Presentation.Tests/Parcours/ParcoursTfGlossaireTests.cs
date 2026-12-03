using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Glossaire du parcours « Taxe foncière » (D50, J31) : les entrées 1 à 24 du rapport du verificateur-fiscal du 2026-12-03 (§ D), mot pour mot, chacune avec sa source ; les entrées « Revenu fiscal de référence » (16),
/// « Nombre de parts » (17) et « Seuil de mise en recouvrement » (24, amendée) sont communes aux deux parcours : une seule définition par terme, la même dans le glossaire de l'IR.
/// </summary>
public class ParcoursTfGlossaireTests
{
    // Terme, mot simple, explication, source.
    private static TheoryData<string, string, string, string> EntreesJ31 => new()
    {
        { "Base nette d'imposition", "Montant sur lequel s'applique le taux", "Montant auquel le taux d'une collectivité est appliqué pour calculer sa part de taxe foncière, arrondi à l'euro le plus proche. C'est en principe le revenu net cadastral du bien ; il peut être plus faible pour une collectivité qui applique une réduction spéciale de base.", "BOI-IF-TFB-30-20121210 § 1 ; CGI art. 1657, 1 ; BOI-IF-TFB-20-20121210 § 20" },
        { "Revenu net cadastral (revenu cadastral)", "Base de la taxe foncière du bien", "Valeur locative cadastrale du bien, diminuée d'une déduction fixée par la loi pour tenir compte des frais de gestion, d'assurance, d'amortissement, d'entretien et de réparation. Il sert de base à la taxe foncière et à la taxe d'enlèvement des ordures ménagères.", "CGI art. 1388 ; BOI-IF-TFB-30-20121210 § 10 ; CGI art. 1522, I ; BOI-IF-TFB-10-55-30-20230627 § 20" },
        { "Valeur locative cadastrale", "Valeur de référence du bien pour les impôts locaux", "Valeur du bien déterminée selon les règles d'évaluation du code général des impôts et mise à jour périodiquement. Elle sert de base commune aux impôts locaux dus pour ce bien, par le propriétaire (taxe foncière) ou par l'occupant.", "CGI art. 1388 ; BOI-IF-TFB-20-20121210 § 1 et 10" },
        { "Taux d'imposition", "Pourcentage appliqué à la base", "Pourcentage appliqué à la base nette pour obtenir la part de taxe d'une collectivité. La commune et l'intercommunalité votent leur taux chaque année ; d'autres organismes suivent des règles propres.", "BOI-IF-TFB-30-20121210 § 1 ; BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-AUT-70-20240619" },
        { "Commune", "Votre commune", "Collectivité qui vote chaque année le taux de sa taxe foncière sur les propriétés bâties ; la cotisation est perçue à son profit.", "BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Établissement public de coopération intercommunale à fiscalité propre", "Intercommunalité", "Regroupement de communes qui vote chaque année son propre taux de taxe foncière ; sa cotisation s'ajoute à celle de la commune.", "BOI-IF-COLOC-20-20220421 § 1 ; BOI-IF-COLOC-20210707 § 1 ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Syndicat de communes", "Groupement de communes sans fiscalité propre", "Établissement public de coopération intercommunale sans fiscalité propre ; une imposition peut être perçue à son profit, en plus de la taxe foncière.", "BOI-IF-AUT-40-20211220 § 20 ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Taxe d'enlèvement des ordures ménagères (TEOM)", "Taxe des ordures ménagères", "Taxe instituée par la commune ou le groupement qui assure la collecte des déchets des ménages, pour financer ce service. Elle est calculée sur le revenu net cadastral et peut comporter une part liée à la quantité de déchets (part incitative). Les exonérations liées à la situation de la personne ne la concernent pas.", "BOI-IF-AUT-90-10-20240703 § 1 et 20 ; CGI art. 1522, I ; BOI-IF-TFB-10-55-20230627 § 20" },
        { "Part incitative", "Part liée à la quantité de déchets", "Part variable de la taxe d'enlèvement des ordures ménagères, instituée par la collectivité pour tenir compte de la quantité de déchets produits ; elle fait partie de la taxe.", "BOI-IF-AUT-90-10-20240703 § 20" },
        { "Frais de gestion de la fiscalité directe locale", "Frais perçus par l'État", "Pourcentage du montant de certaines taxes, perçu par l'État en contrepartie des frais d'assiette et de recouvrement, et des dégrèvements et sommes non recouvrées (non-valeurs) qu'il prend en charge. Le pourcentage dépend de la taxe.", "CGI art. 1641 ; BOI-IF-AUT-40-20211220 § 1, 10 et 20" },
        { "Taxe spéciale d'équipement", "Taxe d'un établissement public foncier", "Taxe perçue en plus des taxes foncières au profit de certains établissements publics, notamment fonciers, pour financer leurs acquisitions et leurs interventions.", "BOI-IF-AUT-70-20240619 § 1 et 10 ; CGI art. 1607 bis ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Taxe pour la gestion des milieux aquatiques et la prévention des inondations (GEMAPI)", "Taxe pour les milieux aquatiques et les inondations", "Taxe que peuvent instituer les communes qui exercent cette compétence, pour la financer. Son produit est réparti entre les redevables des taxes foncières, de la taxe d'habitation sur les résidences secondaires et de la cotisation foncière des entreprises.", "CGI art. 1530 bis, I (1er al.) et III ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Taxe additionnelle spéciale annuelle d'Île-de-France", "Taxe de la région Île-de-France", "Taxe perçue au profit de la région d'Île-de-France pour financer des investissements en faveur des transports en commun ; elle s'ajoute notamment à la taxe foncière sur les propriétés bâties.", "CGI art. 1599 quater D ; BOI-IF-TFB-10-55-20230627 § 10" },
        { "Exonération", "Taxe non due", "Le fait de ne pas devoir une taxe, en tout ou en partie, parce que la loi le prévoit. Pour la taxe foncière, les exonérations liées à la situation de la personne portent sur les parts de la commune, de l'intercommunalité, des syndicats et des taxes qui s'y ajoutent, frais compris, jamais sur la taxe d'enlèvement des ordures ménagères.", "BOI-IF-TFB-10-55-20230627 § 1, 10 et 20" },
        { "Dégrèvement", "Réduction de la taxe", "Somme retirée d'une cotisation de taxe foncière par l'administration, d'office ou à la demande du contribuable. Un dégrèvement d'office d'un montant fixe équivaut à une exonération partielle, ou totale si la cotisation est plus faible que ce montant.", "BOI-IF-TFB-10-55-20230627 § 1 (remarque 2) ; BOI-IF-TFB-10-55-40-20230627 § 1 et 80 ; BOI-IF-TFB-50-40-20120912 § 1" },
        { "Revenu fiscal de référence", "Revenu du foyer retenu pour les conditions de revenu", "Montant net des revenus et plus-values retenus pour l'impôt sur le revenu, majoré de certains revenus exonérés ou soumis à un prélèvement libératoire, de certaines charges déduites et de certaines plus-values, énumérés par la loi. Pour la taxe foncière, c'est celui de l'année qui précède l'imposition ; il sert aux conditions de revenu des exonérations et dégrèvements.", "CGI art. 1417, IV, 1° (version en vigueur au 2026-12-03) ; BOI-IF-TFB-10-55-10-20230627 § 40 (remarque)" },
        { "Nombre de parts", "Parts du foyer", "Nombre fixé par la loi selon la situation de famille et les personnes à charge ; il sert à calculer le quotient familial. Ce n'est pas le nombre de personnes du foyer.", "CGI art. 194, I ; brochure pratique IR 2026, p. 369" },
        { "Habitation principale", "Logement où vous vivez", "Logement qui constitue le domicile fiscal de la personne, occupé de façon habituelle la plus grande partie de l'année, avec ses dépendances imposées avec lui ; une résidence secondaire n'en est pas une.", "BOI-IF-TFB-10-55-10-20230627 § 70 et 80" },
        { "Quote-part", "Votre part d'un bien possédé à plusieurs", "En indivision, part de la taxe qui revient à chacun des propriétaires. Une exonération liée à la situation d'un seul d'entre eux ne lui est accordée que dans la limite de sa quote-part, s'il dispose lui-même d'un logement dans l'immeuble.", "BOI-IF-TFB-10-55-10-20230627 § 130 ; BOI-IF-TFB-10-55-30-20230627 § 30" },
        { "Allocation de solidarité aux personnes âgées (ASPA)", "Minimum vieillesse", "Allocation prévue par le code de la sécurité sociale pour les personnes qui ont atteint un âge minimum et résident de façon stable et régulière en métropole ou dans certaines collectivités d'outre-mer, dans les conditions de ce code. Ses titulaires, comme ceux qui perçoivent encore l'ancienne allocation supplémentaire du minimum vieillesse, sont exonérés de taxe foncière pour leur habitation principale.", "Code de la sécurité sociale, art. L. 815-1, 1er al. ; CGI art. 1390, I ; BOI-IF-TFB-10-55-10-20230627 § 30" },
        { "Allocation supplémentaire d'invalidité (ASI)", "Complément d'une pension d'invalidité ou de vieillesse", "Allocation que peut recevoir, quel que soit son âge, une personne titulaire d'une pension ou d'une rente d'invalidité ou de vieillesse d'un régime de sécurité sociale, pour atteindre un niveau minimal de ressources fixé par décret. Ses titulaires sont exonérés de taxe foncière pour leur habitation principale.", "Code de la sécurité sociale, art. L. 815-24, 1er al. ; CGI art. 1390, I" },
        { "Allocation aux adultes handicapés (AAH)", "Allocation des adultes handicapés", "Allocation versée, dans les conditions du code de la sécurité sociale, à une personne dont l'incapacité permanente atteint au moins un taux fixé par décret et qui a dépassé l'âge prévu par ce code. D'après la doctrine administrative, ses titulaires sont exonérés de taxe foncière pour leur habitation principale si leur revenu fiscal de référence ne dépasse pas une limite fixée par la loi ; aucune base légale de cette extension n'a été trouvée sur Légifrance.", "Code de la sécurité sociale, art. L. 821-1, 1er al. ; BOI-IF-TFB-10-55-10-20230627 § 10 et 40 ; D49" },
        { "Plafonnement en fonction du revenu", "Limite de la taxe selon les revenus", "Dégrèvement de la part de la taxe foncière de l'habitation principale qui dépasse une fraction des revenus fixée par la loi, pour les foyers dont le revenu ne dépasse pas un plafond. Il n'est pas accordé d'office. ImpotSource ne le calcule pas.", "CGI art. 1391 B ter ; BOI-IF-TFB-50-40-20120912 § 1 ; BOI-IF-TFB-10-55-20230627 § 1 (remarque 1)" },
        { "Seuil de mise en recouvrement", "Montant trop faible pour être demandé", "Montant fixé par la loi en dessous duquel un impôt n'est pas mis en recouvrement : son paiement n'est pas demandé. Le seuil de l'impôt sur le revenu et celui des impôts directs locaux, comme la taxe foncière, sont différents.", "CGI art. 1657, 1 bis et 2 ; brochure pratique IR 2026, p. 372" },
    };

    /// <summary>Entrées de J31 (24, dont trois communes) puis entrées propres à J33 (étape 2) et « Bulletin officiel des finances publiques-Impôts (BOFiP) » (commune).</summary>
    public static TheoryData<string, string, string, string> Entrees
    {
        get
        {
            var d = EntreesJ31;
            foreach (var e in TextesGlossaireJ33.TfNouvelles.Append(TextesGlossaireJ33.Bofip))
            {
                d.Add(e.Terme, e.MotSimple, e.Explication, e.Source);
            }

            return d;
        }
    }

    // Ordre d'affichage attendu (33 entrées).
    private static readonly string[] OrdreAttendu =
    [
        "Propriétés bâties", "Base nette d'imposition", "Cotisation (taxe foncière)", "Revenu net cadastral (revenu cadastral)", "Valeur locative cadastrale", "Taux d'imposition", "Commune",
        "Établissement public de coopération intercommunale à fiscalité propre", "Syndicat de communes", "Taxe d'enlèvement des ordures ménagères (TEOM)", "Part incitative", "Frais de gestion de la fiscalité directe locale",
        "Taxe spéciale d'équipement", "Taxe pour la gestion des milieux aquatiques et la prévention des inondations (GEMAPI)", "Taxe additionnelle spéciale annuelle d'Île-de-France",
        "Taxe d'habitation sur les résidences secondaires", "Exonération", "Maintien d'une exonération", "Dégrèvement", "Revenu fiscal de référence", "Nombre de parts", "Habitation principale",
        "Pacte civil de solidarité (Pacs)", "Usufruitier", "Indivision", "Quote-part", "Bien commun (bien de communauté)", "Allocation de solidarité aux personnes âgées (ASPA)",
        "Allocation supplémentaire d'invalidité (ASI)", "Allocation aux adultes handicapés (AAH)", "Plafonnement en fonction du revenu", "Seuil de mise en recouvrement",
        "Bulletin officiel des finances publiques-Impôts (BOFiP)",
    ];

    [Fact]
    public void Le_glossaire_compte_trente_trois_entrees_dans_l_ordre_du_rapport()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(OrdreAttendu, p.Glossaire.Entrees.Select(e => e.Terme).ToArray());
        Assert.Equal(33, p.Glossaire.Entrees.Count);
        // 32 lignes de texte attendu : l'entrée « Pacte civil de solidarité (Pacs) » (commune) est comparée mot pour mot dans le test du glossaire de l'IR et partagée (même objet) ici.
        Assert.Equal(32, Entrees.Count());
    }

    [Theory]
    [MemberData(nameof(Entrees))]
    public void Chaque_entree_reprend_mot_pour_mot_le_rapport(string terme, string motSimple, string explication, string source)
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var entree = Assert.Single(p.Glossaire.Entrees, e => e.Terme == terme);
        Assert.Equal(motSimple, entree.MotSimple);
        Assert.Equal(explication, entree.Explication);
        Assert.Equal(source, entree.Source);
        Assert.Equal("Source : " + source, entree.SourceAffichee);
    }

    [Fact]
    public void Chaque_entree_a_terme_mot_simple_explication_et_source_non_vides_et_la_verification_est_datee()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.All(p.Glossaire.Entrees, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Terme));
            Assert.False(string.IsNullOrWhiteSpace(e.MotSimple));
            Assert.False(string.IsNullOrWhiteSpace(e.Explication));
            Assert.False(string.IsNullOrWhiteSpace(e.Source), e.Terme);
        });
        Assert.Equal("2026-12-03", p.Glossaire.DateVerification);
    }

    [Fact]
    public void Une_seule_definition_par_terme_sur_l_ensemble_des_parcours_les_entrees_communes_sont_identiques()
    {
        var (_, tf) = OutilsParcoursTf.Nouveau();
        var (_, ir) = OutilsParcours.Nouveau();
        foreach (var terme in new[] { "Revenu fiscal de référence", "Nombre de parts", "Seuil de mise en recouvrement" })
        {
            var a = Assert.Single(tf.Glossaire.Entrees, e => e.Terme == terme);
            var b = Assert.Single(ir.Glossaire.Entrees, e => e.Terme == terme);
            Assert.Equal(a, b);
        }

        // Aucun autre terme n'est défini deux fois d'une façon différente.
        var communs = tf.Glossaire.Entrees.Select(e => e.Terme).Intersect(ir.Glossaire.Entrees.Select(e => e.Terme), StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.Equal(["Habitation principale", "Nombre de parts", "Pacte civil de solidarité (Pacs)", "Revenu fiscal de référence", "Seuil de mise en recouvrement"], communs.OrderBy(t => t, StringComparer.Ordinal).ToArray());
        foreach (var terme in new[] { "Habitation principale", "Pacte civil de solidarité (Pacs)" })
        {
            Assert.Same(Assert.Single(tf.Glossaire.Entrees, e => e.Terme == terme), Assert.Single(ir.Glossaire.Entrees, e => e.Terme == terme));
        }

        var bofipLmnp = Assert.Single(OutilsParcoursLmnp.Nouveau().Parcours.Glossaire.Entrees, e => e.Terme == TextesGlossaireJ33.Bofip.Terme);
        Assert.Same(bofipLmnp, Assert.Single(tf.Glossaire.Entrees, e => e.Terme == TextesGlossaireJ33.Bofip.Terme));
    }

    [Fact]
    public void L_ancien_mot_simple_du_seuil_ne_contient_plus_le_mot_interdit_et_le_terme_abattement_n_est_pas_defini_pour_la_taxe_fonciere()
    {
        var (_, tf) = OutilsParcoursTf.Nouveau();
        var (_, ir) = OutilsParcours.Nouveau();
        Assert.DoesNotContain("réclam", string.Concat(tf.Glossaire.Entrees.Select(e => e.Terme + e.MotSimple + e.Explication)), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ir.Glossaire.Entrees, e => e.Terme == "Seuil de mise en recouvrement" && e.MotSimple.Contains("réclam", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("abattement", string.Concat(tf.Glossaire.Entrees.Select(e => e.Terme + e.MotSimple + e.Explication)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Trouver_cherche_dans_le_terme_et_le_mot_simple()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal("Taxe d'enlèvement des ordures ménagères (TEOM)", p.Glossaire.Trouver("TEOM")?.Terme);
        Assert.Equal("Quote-part", p.Glossaire.Trouver("quote-part")?.Terme);
        Assert.Equal("Revenu fiscal de référence", p.Glossaire.Trouver("revenu fiscal de référence")?.Terme);
        Assert.Equal("Exonération", p.Glossaire.Trouver("taxe non due")?.Terme);
    }
}

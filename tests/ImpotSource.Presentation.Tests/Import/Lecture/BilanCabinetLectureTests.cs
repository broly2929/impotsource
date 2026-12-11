using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.BilanCabinetFictif;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Lecture des pages de bilan et de compte de résultat d'un cabinet par le descripteur « bilan-cabinet-2026 » (J40, étape 1, D59) sur un PDF fictif généré en mémoire (<see cref="BilanCabinetFictif"/> : positions, titres,
/// intercalaires, sommaire, pages détaillées, glyphe Type3, montants dans une police sans ToUnicode à noms de glyphe). Reconnaissance des pages, millésime, postes lus « à vérifier » dans la bonne colonne, mot masqué, glyphes illisibles.
/// </summary>
public sealed class BilanCabinetLectureTests
{
    private static readonly (string Poste, string Valeur, string? Champ, int Page)[] Attendus =
    [
        ("terrains-brut", "18 000", "lmnp.cabinet.terrainBrut", 4),
        ("terrains-net", "18 000", null, 4),
        ("constructions-brut", "72 000", "lmnp.cabinet.constructionsBrut", 4),
        ("constructions-amortissements", "7 920", null, 4),
        ("constructions-net", "64 080", null, 4),
        ("production-vendue-services", "7 200", null, 7),
        ("total-produits-exploitation", "7 200", null, 7),
        ("impots-taxes", "700", null, 7),
        ("dotations-amortissements", "1 440", "lmnp.cabinet.dotationAmortissements", 7),
        ("autres-charges", "410", null, 7),
        ("total-charges-exploitation", "3 060", null, 7),
        ("total-charges-financieres", "125", null, 7),
        ("resultat-exercice", "3 240", null, 8),
    ];

    /// <summary>Valeurs de l'exercice précédent et des pages détaillées : aucune ne doit jamais être lue.</summary>
    private static readonly decimal[] Jamais = [17500m, 65520m, 6900m, 650m, 1380m, 390m, 2840m, 98m, 3000m, 999999m, 888888m];

    private static ResultatLecture LireDefaut() => Lire(new BilanCabinetFictif());

    // --- Reconnaissance des pages -----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_pages_synthetiques_sont_retenues_les_intercalaires_le_sommaire_et_les_versions_detaillees_ecartes()
    {
        var r = LireDefaut();

        Assert.True(r.EstReconnu, r.Message);
        var pages = r.Document!.PagesRetenues;
        Assert.Equal(4, pages["bilan-actif"]);
        Assert.Equal(7, pages["compte-resultat"]);
        Assert.Equal(8, pages["compte-resultat-suite"]);
        Assert.Equal(1, pages["garde"]);
        Assert.Equal(4, pages.Count);
    }

    [Fact]
    public void Chaque_poste_est_lu_a_verifier_dans_la_colonne_de_l_exercice_avec_son_champ_provisoire_et_sa_page()
    {
        var r = LireDefaut();

        Assert.Equal(Attendus.Select(a => a.Poste).ToArray(), r.Document!.Valeurs.Select(v => v.PosteId).ToArray());
        foreach (var (poste, valeur, champ, page) in Attendus)
        {
            var v = Valeur(r, poste);
            Assert.Equal(Nb(valeur), v.Valeur);
            Assert.Equal(champ, v.ChampCible);
            Assert.Equal(page, v.Page);
            Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
            Assert.Contains("mise en page d'un seul cabinet, non sourcée", v.Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void L_exercice_precedent_et_les_pages_detaillees_ne_sont_jamais_lus()
    {
        var r = LireDefaut();

        Assert.All(r.Document!.Valeurs, v => Assert.DoesNotContain(v.Valeur!.Value, Jamais));
        Assert.DoesNotContain(r.Document.Descripteur.Postes, p => p.Id.Contains("precedent", StringComparison.Ordinal) || p.Id.EndsWith("-n-1", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_sommaire_et_les_intercalaires_seuls_ne_font_pas_reconnaitre_le_document()
    {
        var bilan = new BilanCabinetFictif();
        var mots = Extraire(bilan.Pdf());
        // Seules les pages 1, 2, 3, 6, 9, 10 à 13 : sommaire, intercalaires, versions détaillées.
        var sans = new ExtractionMots(mots.Mots.Where(m => m.Page is 1 or 2 or 3 or 6 or 9 or (>= 10 and <= 13)).ToList(), []);

        var r = MoteurLecture.Lire(sans, [Descripteur()]);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.RepereIdentiteManquant, r.Motif);
    }

    // --- Millésime ---------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_millesime_2025_lu_sous_le_premier_Net_du_bilan_actif_est_accepte()
    {
        var r = LireDefaut();

        Assert.Equal(2025, r.Document!.Millesime);
    }

    [Fact]
    public void Un_bilan_clos_en_2024_est_refuse_sans_lecture_partielle()
    {
        var r = Lire(new BilanCabinetFictif { Cloture = "31/12/2024", ClotureNMoins1 = "31/12/2023", AnneeN = "2024", AnneeNMoins1 = "2023" });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Equal(2024, r.AnneeLue);
        Assert.Null(r.Document);
    }

    [Fact]
    public void Une_date_de_cloture_illisible_sous_le_Net_fait_refuser_le_millesime()
    {
        var r = Lire(new BilanCabinetFictif { Cloture = "Exercice", ClotureNMoins1 = "précédent" });

        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Null(r.AnneeLue);
    }

    // --- Colonnes par position ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_cellule_d_amortissement_vide_n_est_jamais_remplacee_par_le_nombre_suivant_de_la_ligne()
    {
        // Constructions sans amortissement : la ligne n'a que trois nombres (brut, net, net précédent). Lues par rang, la colonne des amortissements prendrait le net ; par position, elle est vide.
        var r = Lire(new BilanCabinetFictif { ConstructionsAmortissements = string.Empty, ConstructionsNet = "72 000" });

        var amortissements = Valeur(r, "constructions-amortissements");
        Assert.Null(amortissements.Valeur);
        Assert.True(amortissements.Vide);
        Assert.Equal(72000m, Valeur(r, "constructions-brut").Valeur);
        Assert.Equal(72000m, Valeur(r, "constructions-net").Valeur);
    }

    [Theory]
    [InlineData("172 000", 172000)]
    [InlineData("972 000", 972000)]
    [InlineData("123 456", 123456)]
    public void Un_montant_dont_le_premier_groupe_deborde_a_gauche_de_la_zone_des_valeurs_n_entre_pas_dans_le_libelle(string brut, int attendu)
    {
        // « Constructions » à 371 : le premier groupe d'un montant de six chiffres (« 172 »), centré avant la frontière de la colonne « Brut », ne doit pas devenir un mot du libellé de la ligne.
        var r = Lire(new BilanCabinetFictif { ConstructionsBrut = brut, ConstructionsAmortissements = "7 920", ConstructionsNet = "164 080" });

        Assert.Equal(attendu, Valeur(r, "constructions-brut").Valeur);
        Assert.Equal(7920m, Valeur(r, "constructions-amortissements").Valeur);
        Assert.Equal(164080m, Valeur(r, "constructions-net").Valeur);
    }

    [Fact]
    public void Le_controle_brut_moins_amortissements_egale_net_reussit_sur_les_valeurs_du_bilan()
    {
        var r = LireDefaut();

        var controle = Assert.Single(r.Document!.Controles);
        Assert.True(controle.Informatif);
        Assert.True(controle.Evaluable);
        Assert.True(controle.Reussi);
        Assert.Equal(0m, controle.Tolerance);
        Assert.Equal(64080m, controle.SommeTermes);
    }

    [Fact]
    public void Un_net_qui_n_est_pas_brut_moins_amortissements_met_les_trois_valeurs_a_verifier_avec_le_motif_du_controle()
    {
        var r = Lire(new BilanCabinetFictif { ConstructionsNet = "64 000" });

        var controle = Assert.Single(r.Document!.Controles);
        Assert.True(controle.Evaluable);
        Assert.False(controle.Reussi);
        foreach (var poste in new[] { "constructions-brut", "constructions-amortissements", "constructions-net" })
        {
            Assert.Contains("contrôle informatif en échec", Valeur(r, poste).Motif, StringComparison.Ordinal);
        }
    }

    // --- Libellés à mot masqué, variantes -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Un_libelle_dont_un_mot_est_remplace_est_repere_par_sa_partie_lisible()
    {
        var bilan = new BilanCabinetFictif();
        bilan.Libelles["totalProduits"] = "TOTAL DES PRODUITS XXXXXXXXXX (I)";
        bilan.Libelles["totalCharges"] = "TOTAL DES CHARGES XXXXXXXXXX (II)";
        bilan.Libelles["resultat"] = "RÉSULTAT DE XXXXXXXXXXX";

        var r = Lire(bilan);

        Assert.Equal(7200m, Valeur(r, "total-produits-exploitation").Valeur);
        Assert.Equal(3060m, Valeur(r, "total-charges-exploitation").Valeur);
        Assert.Equal(3240m, Valeur(r, "resultat-exercice").Valeur);
    }

    [Fact]
    public void Un_libelle_dont_la_partie_lisible_manque_n_est_pas_trouve_et_rien_n_est_devine()
    {
        var bilan = new BilanCabinetFictif();
        bilan.Libelles["totalProduits"] = "TOTAL DES XXXXXXXXXX (I)";
        bilan.Libelles["resultat"] = "RÉSULTAT XXXXXXXXXXX";

        var r = Lire(bilan);

        var total = Valeur(r, "total-produits-exploitation");
        Assert.Null(total.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, total.Confiance);
        Assert.Equal("libellé non trouvé dans le document", total.Motif);
        var resultat = Valeur(r, "resultat-exercice");
        Assert.Null(resultat.Valeur);
        Assert.Equal(7200m, Valeur(r, "production-vendue-services").Valeur);
    }

    [Fact]
    public void Le_libelle_sans_ses_mots_lisibles_n_est_pas_cherche_sur_une_autre_page()
    {
        // « Total des produits » existe aussi en page 8 (« TOTAL DES PRODUITS (I + III + V) ») : sans le libellé de la page 7 le poste reste « non trouvé », jamais lu en page 8.
        var bilan = new BilanCabinetFictif { TotalProduits = "7 200" };
        bilan.Libelles["totalProduits"] = "TOTAL DES XXXXXXXXXX (I)";

        var r = Lire(bilan);

        Assert.Null(Valeur(r, "total-produits-exploitation").Valeur);
    }

    [Theory]
    [InlineData("Impôts, taxes, et versements assimilés")]
    [InlineData("Impôts, taxes et versements assimilés")]
    public void Les_deux_formes_du_libelle_des_impots_et_taxes_sont_lues(string libelle)
    {
        var bilan = new BilanCabinetFictif();
        bilan.Libelles["impots"] = libelle;

        var r = Lire(bilan);

        Assert.Equal(700m, Valeur(r, "impots-taxes").Valeur);
    }

    [Theory]
    [InlineData("- Sur immobilisations : dotations aux amortissements")]
    [InlineData("- Sur immobilisations : dotations aux amortissements")]
    [InlineData("Sur immobilisations : dotations aux amortissements")]
    public void Le_libelle_des_dotations_est_lu_avec_ou_sans_espace_insecable_avant_les_deux_points(string libelle)
    {
        var bilan = new BilanCabinetFictif();
        bilan.Libelles["dotations"] = libelle;

        var r = Lire(bilan);

        Assert.Equal(1440m, Valeur(r, "dotations-amortissements").Valeur);
    }

    // --- Chiffres illisibles ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Des_chiffres_sans_nom_de_glyphe_sur_une_page_retenue_font_refuser_le_document_pour_glyphes_illisibles()
    {
        var r = Lire(new BilanCabinetFictif { Noms = NomsDeGlyphes.Absents });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
    }

    [Fact]
    public void Un_glyphe_Type3_des_pages_12_et_16_ne_fait_pas_refuser_le_document_dont_les_pages_retenues_sont_lisibles()
    {
        var extraction = Extraire(new BilanCabinetFictif().Pdf());

        Assert.Contains(12, extraction.PagesGlyphesNonResolus);
        Assert.Contains(16, extraction.PagesGlyphesNonResolus);
        Assert.DoesNotContain(4, extraction.PagesGlyphesNonResolus);
        Assert.DoesNotContain(7, extraction.PagesGlyphesNonResolus);
        Assert.DoesNotContain(8, extraction.PagesGlyphesNonResolus);
        Assert.True(MoteurLecture.Lire(extraction, [Descripteur()]).EstReconnu);
    }

    // --- Suite du compte de résultat, garde ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Sans_suite_apres_le_compte_de_resultat_seul_le_resultat_de_l_exercice_est_non_trouve_sans_refus()
    {
        var r = Lire(new BilanCabinetFictif { AvecSuite = false });

        Assert.True(r.EstReconnu);
        var v = Valeur(r, "resultat-exercice");
        Assert.Null(v.Valeur);
        Assert.Contains("page absente", v.Motif, StringComparison.Ordinal);
        Assert.Equal(7200m, Valeur(r, "production-vendue-services").Valeur);
    }

    [Fact]
    public void Une_suite_qui_ne_suit_pas_immediatement_le_compte_de_resultat_n_est_pas_lue()
    {
        var r = Lire(new BilanCabinetFictif { InterposerUnePage = true });

        Assert.True(r.EstReconnu);
        Assert.Null(Valeur(r, "resultat-exercice").Valeur);
        Assert.False(r.Document!.PagesRetenues.ContainsKey("compte-resultat-suite"));
    }

    [Fact]
    public void Sans_page_de_garde_le_document_est_lu_et_la_page_de_garde_n_est_pas_retenue()
    {
        var r = Lire(new BilanCabinetFictif { Garde = null });

        Assert.True(r.EstReconnu);
        Assert.False(r.Document!.PagesRetenues.ContainsKey("garde"));
        Assert.Equal(7200m, Valeur(r, "production-vendue-services").Valeur);
    }
}

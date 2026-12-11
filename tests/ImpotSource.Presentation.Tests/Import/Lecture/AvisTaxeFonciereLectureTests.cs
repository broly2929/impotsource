using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using static ImpotSource.Presentation.Tests.Import.Lecture.AvisTaxeFonciereFictif;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Moteur de lecture appliqué au descripteur de l'avis de taxe foncière 2026 (J38, étape 1, D57), sur des PDF fictifs générés en mémoire (<see cref="AvisTaxeFonciereFictif"/> : montants, noms et adresses inventés).
/// Preuves : attribution des nombres aux colonnes par la position horizontale, colonnes vides, bloc par bien, partie non bâtie et paragraphe aux taux ignorés, millésime, documents refusés, contrôle de la somme.
/// Chaque garde négative a son contrôle positif (l'avis simple est lu en entier).
/// </summary>
public class AvisTaxeFonciereLectureTests
{
    private static string[] Colonnes => ["commune", "syndicat", "intercommunalite", "tse", "teom", "gemapi"];

    private static AvisTaxeFonciereFictif AvecTeom()
    {
        var avis = new AvisTaxeFonciereFictif
        {
            Taux2025 = ["22,98", "", "10,95", "", "8,20", "0,75", ""],
            Taux2026 = ["23,45", "", "11,10", "", "8,50", "0,80", ""],
            Cotisation2025 = ["287", "", "137", "", "104", "9", "537"],
            Cotisation2026 = ["293", "", "139", "", "106", "10", "548"],
            MontantImpot = "584",
            Frais = "36",
            MontantAPayer = "584,00 €",
        };
        avis.Biens[0].Base = ["1 250", "", "1 250", "", "1 250", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "", "139", "", "106", "10", "548"];
        return avis;
    }

    /// <summary>Avis dont l'intercommunalité est vide au milieu : commune, ordures ménagères et GEMAPI seulement (trois nombres au lieu de six).</summary>
    private static AvisTaxeFonciereFictif Decale()
    {
        var avis = new AvisTaxeFonciereFictif
        {
            Taux2025 = ["22,98", "", "", "", "8,20", "0,75", ""],
            Taux2026 = ["23,45", "", "", "", "8,50", "0,80", ""],
            Cotisation2025 = ["287", "", "", "", "104", "9", "400"],
            Cotisation2026 = ["293", "", "", "", "106", "10", "409"],
            MontantImpot = "445",
        };
        avis.Biens[0].Base = ["1 250", "", "", "", "1 250", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "", "", "", "106", "10", "409"];
        return avis;
    }

    // --- Exactitude : valeurs lues = valeurs inventées ------------------------------------------------------------------------------------------

    [Fact]
    public void Un_avis_simple_est_reconnu_et_ses_valeurs_sont_celles_qui_ont_ete_inventees()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.True(r.EstReconnu, r.Message);
        Assert.Equal(IdDescripteur, r.Document!.Descripteur.Id);
        Assert.Equal(2025, r.Document.Millesime);
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "commune-base", 1250m);
        AssertLu(r, "commune-cotisation", 293m);
        AssertLu(r, "intercommunalite-taux", 11.10m);
        AssertLu(r, "intercommunalite-base", 1250m);
        AssertLu(r, "intercommunalite-cotisation", 139m);
        AssertLu(r, "gemapi-taux", 0.80m);
        AssertLu(r, "gemapi-base", 1250m);
        AssertLu(r, "gemapi-cotisation", 10m);
        AssertLu(r, "total-cotisations", 442m);
        AssertLu(r, "frais-de-gestion", 36m);
        AssertLu(r, "montant-impot", 478m);
        AssertLu(r, "montant-a-payer", 478.00m);
        Assert.Equal(25, r.Document.Valeurs.Count);
    }

    [Fact]
    public void Les_champs_cibles_et_les_pages_sont_ceux_du_descripteur()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        Assert.Equal(23.45m, Valeur(r, "commune-taux").Valeur);
        Assert.Equal("tf.commune.tauxPourcent", Valeur(r, "commune-taux").ChampCible);
        Assert.Equal("tf.epciFiscalitePropre.base", Valeur(r, "intercommunalite-base").ChampCible);
        Assert.Null(Valeur(r, "total-cotisations").ChampCible);
        Assert.Equal(2, Valeur(r, "commune-taux").Page);
        Assert.Equal(2, Valeur(r, "montant-impot").Page);
        Assert.Equal(1, Valeur(r, "montant-a-payer").Page);
        Assert.Equal("Taux 2026", Valeur(r, "commune-taux").LibelleSource);
    }

    [Fact]
    public void Les_colonnes_vides_sont_sans_valeur_et_sans_erreur()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        foreach (var poste in new[] { "syndicat", "tse", "teom" }.SelectMany(c => new[] { c + "-taux", c + "-base", c + "-cotisation" }))
        {
            var v = Valeur(r, poste);
            Assert.Null(v.Valeur);
            Assert.True(v.Vide, poste);
            Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
            Assert.Empty(v.Candidats);
            Assert.NotNull(v.Motif);
        }

        // Contrôle positif : une colonne servie n'est jamais « vide ».
        Assert.False(Valeur(r, "commune-taux").Vide);
    }

    [Fact]
    public void Un_avis_avec_ordures_menageres_donne_les_quatre_collectivites()
    {
        var r = Lire(AvecTeom());

        AssertLu(r, "teom-taux", 8.50m);
        AssertLu(r, "teom-base", 1250m);
        AssertLu(r, "teom-cotisation", 106m);
        AssertLu(r, "total-cotisations", 548m);
        Assert.True(Valeur(r, "syndicat-base").Vide);
        Assert.True(Valeur(r, "tse-base").Vide);
    }

    // --- Attribution par la position horizontale ------------------------------------------------------------------------------------------------

    [Fact]
    public void Une_colonne_vide_au_milieu_n_est_pas_comblee_par_la_suivante_car_les_nombres_sont_attribues_par_leur_position()
    {
        var r = Lire(Decale());

        // Trois nombres sur la ligne, six colonnes : par le rang, 8,50 irait à l'intercommunalité.
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "teom-taux", 8.50m);
        AssertLu(r, "gemapi-taux", 0.80m);
        AssertLu(r, "teom-cotisation", 106m);
        Assert.True(Valeur(r, "intercommunalite-taux").Vide);
        Assert.Null(Valeur(r, "intercommunalite-taux").Valeur);
        Assert.True(Valeur(r, "syndicat-cotisation").Vide);
        AssertLu(r, "total-cotisations", 409m);
    }

    [Fact]
    public void Des_nombres_alignes_a_droite_sous_leur_en_tete_sont_attribues_a_la_meme_colonne()
    {
        var r = Lire(new AvisTaxeFonciereFictif { AlignementADroite = true });

        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "intercommunalite-cotisation", 139m);
        AssertLu(r, "gemapi-base", 1250m);
        AssertLu(r, "total-cotisations", 442m);
        Assert.True(Valeur(r, "tse-taux").Vide);
    }

    [Fact]
    public void L_ordre_des_mots_dans_la_liste_ne_change_pas_la_lecture()
    {
        var mots = ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisTaxeFonciereFictif().Pdf()).Mots.Reverse().ToList();

        var r = MoteurLecture.Lire(mots, [Descripteur()]);

        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "gemapi-cotisation", 10m);
    }

    [Fact]
    public void Un_nombre_entre_deux_colonnes_est_ambigu_pour_les_deux_et_aucun_n_est_retenu()
    {
        var avis = new AvisTaxeFonciereFictif { Taux2026 = ["", "", "11,10", "", "", "0,80", ""] };
        avis.Parasites.Add((196.25, 680, "9,99"));

        var r = Lire(avis);

        foreach (var poste in new[] { "commune-taux", "syndicat-taux" })
        {
            var v = Valeur(r, poste);
            Assert.Null(v.Valeur);
            Assert.False(v.Vide);
            Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
            Assert.Equal([9.99m], v.Candidats);
            Assert.Contains("entre deux colonnes", v.Motif, StringComparison.Ordinal);
        }

        // Contrôle positif : les autres colonnes de la même ligne sont lues.
        AssertLu(r, "intercommunalite-taux", 11.10m);
        AssertLu(r, "gemapi-taux", 0.80m);
    }

    [Fact]
    public void Deux_nombres_dans_une_meme_colonne_rendent_la_cellule_ambigue()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Parasites.Add((192.8, 680, "7,77"));

        var r = Lire(avis);

        var v = Valeur(r, "commune-taux");
        Assert.Null(v.Valeur);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, v.Confiance);
        Assert.Equal([7.77m, 23.45m], v.Candidats.Order().ToArray());
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
        AssertLu(r, "intercommunalite-taux", 11.10m);
    }

    // --- Lignes et parties du tableau -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_taux_de_l_annee_precedente_et_ceux_du_paragraphe_de_la_page_un_ne_sont_jamais_lus()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        // Contrôle positif : le taux 2026 est lu.
        AssertLu(r, "commune-taux", 23.45m);
        var lues = r.Document!.Valeurs.Where(v => v.Valeur is not null).Select(v => v.Valeur!.Value).ToList();
        Assert.DoesNotContain(22.98m, lues);
        Assert.DoesNotContain(10.95m, lues);
        Assert.DoesNotContain(12.34m, lues);
        Assert.DoesNotContain(45.67m, lues);
        Assert.DoesNotContain(287m, lues);
    }

    [Fact]
    public void La_partie_non_batie_est_ignoree_et_ses_valeurs_pieges_ne_sont_jamais_lues()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        var lues = r.Document!.Valeurs.Where(v => v.Valeur is not null).Select(v => v.Valeur!.Value).ToList();
        Assert.DoesNotContain(88.88m, lues);
        Assert.DoesNotContain(88.11m, lues);
        Assert.DoesNotContain(999m, lues);
        Assert.DoesNotContain(777m, lues);
        Assert.DoesNotContain(555m, lues);
        AssertLu(r, "commune-taux", 23.45m);
    }

    [Fact]
    public void Sans_le_titre_des_proprietes_non_baties_le_tableau_est_lu_jusqu_au_bas_de_la_page()
    {
        var r = Lire(new AvisTaxeFonciereFictif { AvecNonBati = false });

        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "total-cotisations", 442m);
    }

    [Fact]
    public void Le_titre_des_proprietes_baties_present_deux_fois_rend_le_tableau_illisible_sans_refuser_l_avis()
    {
        // Contrôle positif : avec un seul titre, le tableau est lu.
        AssertLu(Lire(new AvisTaxeFonciereFictif()), "commune-taux", 23.45m);
        var avis = new AvisTaxeFonciereFictif();
        avis.Parasites.Add((40, 500, "Propriétés bâties"));

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        var v = Valeur(r, "commune-taux");
        Assert.Null(v.Valeur);
        Assert.False(v.Vide);
        Assert.Contains("ambiguë", v.Motif, StringComparison.Ordinal);
        Assert.Contains("repère de début", v.Motif, StringComparison.Ordinal);
        // Les postes hors tableau sont lus.
        AssertLu(r, "montant-impot", 478m);
    }

    [Fact]
    public void Seule_la_ligne_dont_le_libelle_est_exactement_Cotisation_est_lue_jamais_Cotisation_2026()
    {
        var r = Lire(new AvisTaxeFonciereFictif { LibelleCotisation = "Cotisation totale" });

        // La ligne « Cotisation 2026 » existe et porte 293 : elle n'est pas prise pour la ligne du bien.
        foreach (var poste in new[] { "commune-cotisation", "gemapi-cotisation", "total-cotisations" })
        {
            var v = Valeur(r, poste);
            Assert.Null(v.Valeur);
            Assert.False(v.Vide, poste);
            Assert.Contains("introuvable", v.Motif, StringComparison.Ordinal);
        }

        AssertLu(r, "commune-base", 1250m);
    }

    [Theory]
    [InlineData("Taux 2026")]
    [InlineData("TAUX 2026")]
    [InlineData("taux  2026 :")]
    [InlineData("Taux\u00A02026")]
    public void Le_libelle_de_la_ligne_est_lu_sans_egard_a_la_casse_aux_espaces_speciales_et_a_la_ponctuation_finale(string libelle)
    {
        var r = Lire(new AvisTaxeFonciereFictif { LibelleTaux2026 = libelle });

        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "gemapi-taux", 0.80m);
    }

    [Fact]
    public void Un_autre_libelle_de_ligne_n_est_pas_lu()
    {
        var r = Lire(new AvisTaxeFonciereFictif { LibelleTaux2026 = "Taux 2027" });

        var v = Valeur(r, "commune-taux");
        Assert.Null(v.Valeur);
        Assert.False(v.Vide);
        Assert.Contains("introuvable", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_libelle_en_toutes_lettres_des_ordures_menageres_avec_l_apostrophe_typographique_situe_la_colonne()
    {
        // L'en-tête long (synonyme du descripteur) est sur sa propre ligne, au-dessus des en-têtes courts ; aucun autre mot de l'en-tête des ordures ménagères.
        var avis = AvecTeom();
        avis.EnTetes = [.. avis.EnTetes.Select((e, i) => i == 4 ? ("", "") : e)];
        const string Long = "Taxe d’enlèvement des ordures ménagères";
        avis.Parasites.Add((Centres[4] - (Largeur(Long) / 2), 722, Long));

        var r = Lire(avis);

        AssertLu(r, "teom-taux", 8.50m);
        AssertLu(r, "teom-cotisation", 106m);
        AssertLu(r, "gemapi-taux", 0.80m);
        AssertLu(r, "total-cotisations", 548m);
    }

    [Fact]
    public void Les_en_tetes_sont_lus_sans_egard_a_la_casse_ni_aux_accents()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.EnTetes = [("", "COMMUNE"), ("SYNDICAT DE", "COMMUNES"), ("", "INTERCOMMUNALITE"), ("TAXES", "SPECIALES"), ("Taxe ordures", "menageres"), ("Taxe", "gemapi"), ("Total des cotisations", "")];

        var r = Lire(avis);

        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "intercommunalite-taux", 11.10m);
        AssertLu(r, "gemapi-taux", 0.80m);
        AssertLu(r, "total-cotisations", 442m);
    }

    [Fact]
    public void Un_en_tete_introuvable_rend_tout_le_tableau_illisible_rien_n_est_devine()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.EnTetes = [.. avis.EnTetes.Select((e, i) => i == 5 ? ("", "") : e)];

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        foreach (var poste in new[] { "commune-taux", "intercommunalite-cotisation", "gemapi-base", "total-cotisations" })
        {
            var v = Valeur(r, poste);
            Assert.Null(v.Valeur);
            Assert.False(v.Vide);
            Assert.Contains("en-tête de colonne introuvable", v.Motif, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Un_en_tete_present_deux_fois_rend_le_tableau_illisible()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Parasites.Add((120, 716, "GEMAPI"));

        var r = Lire(avis);

        var v = Valeur(r, "commune-taux");
        Assert.Null(v.Valeur);
        Assert.Contains("en-tête de colonne ambigu", v.Motif, StringComparison.Ordinal);
    }

    // --- Un bien par import ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Deux_blocs_adresse_portant_des_valeurs_font_refuser_l_avis_sans_rien_lire()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien
        {
            Adresse = "14 " + RueInventee + " 00000 " + VilleInventee,
            Base = ["800", "", "800", "", "", "800", ""],
            Cotisation = ["188", "", "89", "", "", "6", "283"],
        });

        var r = Lire(avis);

        Assert.False(r.EstReconnu);
        Assert.Null(r.Document);
        Assert.Equal(MotifImport.PlusieursBiens, r.Motif);
        Assert.Contains("plusieurs biens", r.Message, StringComparison.Ordinal);
        Assert.Contains("à la main", r.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(VilleInventee, r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_second_bloc_adresse_sans_aucune_valeur_n_empeche_pas_la_lecture_du_premier()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien { Adresse = "14 " + RueInventee + " 00000 " + VilleInventee, Base = ["", "", "", "", "", "", ""], Cotisation = ["", "", "", "", "", "", ""] });

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        AssertLu(r, "commune-base", 1250m);
        AssertLu(r, "commune-cotisation", 293m);
        AssertLu(r, "total-cotisations", 442m);
    }

    [Fact]
    public void Deux_blocs_dont_seule_la_base_du_second_est_servie_sont_deux_biens()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens.Add(new AvisTaxeFonciereFictif.Bien { Base = ["800", "", "", "", "", "", ""], Cotisation = ["", "", "", "", "", "", ""] });

        var r = Lire(avis);

        Assert.Equal(MotifImport.PlusieursBiens, r.Motif);
    }

    [Fact]
    public void Deux_lignes_base_servies_dans_un_meme_bloc_sont_ambigues_sans_refus()
    {
        // Une seconde ligne « Base » servie, sans ligne « Adresse » entre les deux : un seul bien, la cellule est ambiguë.
        var avis = new AvisTaxeFonciereFictif();
        avis.Parasites.Add((40, 650, "Base"));
        avis.Parasites.Add((175 - (Largeur("999") / 2), 650, "999"));

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        var v = Valeur(r, "commune-base");
        Assert.Null(v.Valeur);
        Assert.Contains("ambigu", v.Motif, StringComparison.Ordinal);
    }

    // --- Pied de page et page un ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_montant_de_la_compensation_a_gauche_des_frais_n_est_jamais_lu()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        AssertLu(r, "commune-cotisation", 293m);
        Assert.Equal(36m, Valeur(r, "frais-de-gestion").Valeur);
        Assert.DoesNotContain(2345678m, r.Document!.Valeurs.Select(v => v.Valeur).Where(v => v is not null).Select(v => v!.Value));
        Assert.All(r.Document.Valeurs.SelectMany(v => v.Candidats), c => Assert.NotEqual(2345678m, c));
    }

    [Fact]
    public void Une_ligne_de_degrevement_sans_valeur_est_vide_une_ligne_servie_est_lue()
    {
        var r = Lire(new AvisTaxeFonciereFictif { DegrevementEcf = "120" });

        Assert.True(Valeur(r, "degrevement-ja-etat").Vide);
        Assert.True(Valeur(r, "degrevement-ja-collectivite").Vide);
        Assert.Null(Valeur(r, "degrevement-ja-etat").Valeur);
        Assert.False(Valeur(r, "degrevement-ecf").Vide);
        Assert.Equal(120m, Valeur(r, "degrevement-ecf").Valeur);
    }

    [Fact]
    public void Un_montant_a_payer_en_milliers_est_lu_sous_son_libelle()
    {
        var r = Lire(new AvisTaxeFonciereFictif { MontantAPayer = "1234,56 €" });

        AssertLu(r, "montant-a-payer", 1234.56m);
    }

    [Fact]
    public void Sans_montant_sous_le_libelle_le_montant_a_payer_est_non_trouve_et_la_date_plus_bas_n_est_pas_lue()
    {
        var r = Lire(new AvisTaxeFonciereFictif { MontantAPayer = string.Empty });

        var v = Valeur(r, "montant-a-payer");
        Assert.Null(v.Valeur);
        Assert.False(v.Vide);
        Assert.Empty(v.Candidats);
        Assert.Contains("aucun montant sous le libellé", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Deux_montants_sous_le_libelle_rendent_le_montant_a_payer_ambigu()
    {
        var r = Lire(new AvisTaxeFonciereFictif { MontantAPayer = "478,00 € 12,00 €" });

        var v = Valeur(r, "montant-a-payer");
        Assert.Null(v.Valeur);
        Assert.Equal([478.00m, 12.00m], v.Candidats.ToArray());
    }

    [Fact]
    public void Sans_la_page_un_l_avis_est_lu_et_le_montant_a_payer_est_non_trouve()
    {
        var r = Lire(new AvisTaxeFonciereFictif { AvecPageUn = false });

        Assert.True(r.EstReconnu, r.Message);
        AssertLu(r, "commune-taux", 23.45m);
        var v = Valeur(r, "montant-a-payer");
        Assert.Null(v.Valeur);
        Assert.False(v.Vide);
        Assert.Contains("page absente", v.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_seconde_page_montant_a_payer_rend_le_montant_ambigu_sans_refuser_l_avis()
    {
        var r = Lire(new AvisTaxeFonciereFictif { PageRecapitulatifEnDouble = true });

        Assert.True(r.EstReconnu, r.Message);
        var v = Valeur(r, "montant-a-payer");
        Assert.Null(v.Valeur);
        Assert.Contains("page ambiguë", v.Motif, StringComparison.Ordinal);
        AssertLu(r, "commune-taux", 23.45m);
    }

    // --- Contrôle de la somme des cotisations ---------------------------------------------------------------------------------------------------

    [Fact]
    public void La_somme_des_cotisations_est_egale_au_total_les_colonnes_vides_comptent_pour_zero()
    {
        var r = Lire(new AvisTaxeFonciereFictif());

        var c = Assert.Single(r.Document!.Controles);
        Assert.Equal("somme-des-cotisations", c.Id);
        Assert.True(c.Evaluable);
        Assert.True(c.Reussi);
        Assert.Equal(442m, c.SommeTermes);
        Assert.Equal(0m, c.Tolerance);
        Assert.Equal(6, c.Termes.Count);
        Assert.Equal(0m, c.Termes.Single(t => t.PosteId == "syndicat-cotisation").Valeur);
    }

    [Fact]
    public void Un_total_different_de_la_somme_met_les_cotisations_et_le_total_a_verifier_et_rien_d_autre()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens[0].Cotisation = ["293", "", "139", "", "", "10", "450"];

        var r = Lire(avis);

        var c = Assert.Single(r.Document!.Controles);
        Assert.True(c.Evaluable);
        Assert.False(c.Reussi);
        Assert.Equal(442m, c.SommeTermes);
        foreach (var poste in new[] { "commune-cotisation", "intercommunalite-cotisation", "gemapi-cotisation", "total-cotisations" })
        {
            var v = Valeur(r, poste);
            Assert.Equal(NiveauConfiance.AVerifier, v.Confiance);
            Assert.Contains("contrôle de cohérence en échec", v.Motif, StringComparison.Ordinal);
        }

        Assert.Equal(450m, Valeur(r, "total-cotisations").Valeur);
        AssertLu(r, "commune-taux", 23.45m);
        AssertLu(r, "commune-base", 1250m);
        AssertLu(r, "montant-impot", 478m);
        Assert.Equal(NiveauConfiance.NonTrouveOuAmbigu, Valeur(r, "syndicat-cotisation").Confiance);
    }

    [Fact]
    public void Un_total_non_lu_rend_le_controle_non_evaluable_et_met_les_cotisations_lues_a_verifier()
    {
        var avis = new AvisTaxeFonciereFictif();
        avis.Biens[0].Cotisation = ["293", "", "139", "", "", "10", ""];

        var r = Lire(avis);

        var c = Assert.Single(r.Document!.Controles);
        Assert.False(c.Evaluable);
        Assert.Equal(NiveauConfiance.AVerifier, Valeur(r, "commune-cotisation").Confiance);
        Assert.Contains("non évaluable", Valeur(r, "commune-cotisation").Motif, StringComparison.Ordinal);
    }

    // --- Millésime et documents refusés ---------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("2025", 2025)]
    [InlineData("2027", 2027)]
    public void Un_autre_millesime_est_refuse_avec_l_annee_lue_si_elle_est_lisible_et_sans_lecture_des_nombres(string annee, int? attendue)
    {
        var r = Lire(new AvisTaxeFonciereFictif { Annee = annee });

        Assert.False(r.EstReconnu);
        Assert.Null(r.Document);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Equal(attendue, r.AnneeLue);
    }

    [Fact]
    public void Une_declaration_n_est_pas_un_avis_de_taxe_fonciere_et_aucun_nombre_n_est_lu()
    {
        var r = Lire(PdfDeTest.Declaration(2025, "1AJ Salaires - Declarant 1 : 40000", "Montant a payer : 1234"));

        Assert.False(r.EstReconnu);
        Assert.Null(r.Document);
        Assert.Equal(MotifImport.DocumentNonReconnu, r.Motif);
        Assert.Null(r.AnneeLue);
    }

    [Fact]
    public void Un_avis_isole_n_est_pas_pris_pour_une_liasse_et_une_liasse_n_est_pas_prise_pour_un_avis()
    {
        var liasse = new LiasseFictive();
        var avis = new AvisTaxeFonciereFictif();
        var deux = new[] { LiasseFictive.Descripteur(), Descripteur() };

        var rAvis = MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf()), deux);
        var rLiasse = MoteurLecture.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(liasse.Pdf()), deux);
        var liasseSeuleAvecAvis = Lire(liasse.Pdf());

        Assert.True(rAvis.EstReconnu, rAvis.Message);
        Assert.Equal(IdDescripteur, rAvis.Document!.Descripteur.Id);
        AssertLu(rAvis, "commune-taux", 23.45m);
        Assert.True(rLiasse.EstReconnu, rLiasse.Message);
        Assert.Equal(LiasseFictive.IdDescripteur, rLiasse.Document!.Descripteur.Id);
        Assert.Equal(MotifImport.DocumentNonReconnu, liasseSeuleAvecAvis.Motif);
    }

    // --- Aucune donnée personnelle dans la sortie -----------------------------------------------------------------------------------------------

    [Fact]
    public void Aucun_nom_aucune_adresse_aucun_identifiant_du_pdf_n_apparait_dans_la_sortie()
    {
        var avis = new AvisTaxeFonciereFictif();

        // Contrôle positif : ces données sont bien dans le texte extrait du PDF (l'extraction efface les octets qu'on lui passe : un second PDF est généré pour la lecture).
        var texte = string.Join(' ', ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf()).Mots.Select(m => m.Texte));
        foreach (var donnee in new[] { NomInvente, VilleInventee, IdentifiantInvente, RueInventee.Split(' ')[1] })
        {
            Assert.Contains(donnee, texte, StringComparison.Ordinal);
        }

        var r = Lire(avis);

        Assert.True(r.EstReconnu, r.Message);
        AssertLu(r, "commune-taux", 23.45m);
        var sortie = string.Join('\n', r.Document!.Valeurs.SelectMany(v => new[] { v.PosteId, v.ChampCible, v.LibelleSource, v.Motif }.Concat(v.Candidats.Select(c => c.ToString(System.Globalization.CultureInfo.InvariantCulture)))).Where(t => t is not null))
            + "\n" + string.Join('\n', r.Document.Controles.Select(c => c.Id)) + "\n" + r.Message;
        foreach (var donnee in new[] { NomInvente, VilleInventee, IdentifiantInvente, "Test", "Madame", "Propriétaire", "Désignation" })
        {
            Assert.DoesNotContain(donnee, sortie, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static ResultatLecture Lire(byte[] pdf) => AvisTaxeFonciereFictif.Lire(pdf);

    private static ResultatLecture Lire(AvisTaxeFonciereFictif avis) => AvisTaxeFonciereFictif.Lire(avis);
}

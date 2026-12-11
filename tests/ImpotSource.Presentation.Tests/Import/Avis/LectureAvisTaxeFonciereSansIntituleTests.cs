using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Presentation.Tests.Import.Relecture;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Avis de taxe foncière <b>sans intitulé dans la couche texte</b> (J53, étape 1 ; D57, ajout du 2026-12-09) : le PDF officiel réel de l'avis ne porte, sur sa page 2, que la grille de nombres ; les intitulés de la version 1
/// du descripteur (« Taxes foncières », « Propriétés bâties », « Total des cotisations »…) n'y sont pas du texte. PDF fictif construit à l'image de l'empreinte anonymisée du 2026-12-09 (mise en page seulement, montants inventés).
/// </summary>
public class LectureAvisTaxeFonciereSansIntituleTests
{
    private const string MotifPosition = "lu par sa position, sans intitulé dans le PDF";

    private static ResultatAvisTaxeFonciere Lire(AvisTaxeFonciereSansIntituleFictif avis) => LectureAvisTaxeFonciere.Lire(avis.Extraction());

    private static ValeurAvis V(ResultatAvisTaxeFonciere r, string poste)
    {
        Assert.True(r.EstReconnu, "Refus : " + r.Motif + " — " + r.Message);
        return Assert.Single(r.Valeurs, v => v.PosteId == poste);
    }

    [Fact]
    public void Avis_sans_intitule_dans_la_couche_texte_est_reconnu()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif());

        Assert.True(r.EstReconnu, "Refus : " + r.Motif + " — " + r.Message);
        Assert.Equal(2025, r.Millesime);
    }

    [Fact]
    public void Chaque_nombre_est_lu_par_sa_position_et_porte_le_motif_de_sa_lecture()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif());

        var attendus = new Dictionary<string, decimal>
        {
            ["commune-taux"] = 23.45m, ["commune-base"] = 1250m, ["commune-cotisation"] = 293m,
            ["syndicat-taux"] = 0.64m, ["syndicat-base"] = 1250m, ["syndicat-cotisation"] = 8m,
            ["intercommunalite-taux"] = 11.10m, ["intercommunalite-base"] = 1250m, ["intercommunalite-cotisation"] = 139m,
            ["teom-taux"] = 5.30m, ["teom-base"] = 1250m, ["teom-cotisation"] = 66m,
            ["gemapi-taux"] = 0.80m, ["gemapi-base"] = 1250m, ["gemapi-cotisation"] = 10m,
            ["total-cotisations"] = 516m, ["frais-de-gestion"] = 36m, ["montant-impot"] = 552m, ["montant-a-payer"] = 552m,
        };
        foreach (var (poste, valeur) in attendus)
        {
            var v = V(r, poste);
            Assert.True(valeur == v.Valeur, poste + " : " + v.Valeur);
            Assert.Equal(NiveauValeurAvis.AVerifier, v.Niveau);
            // Le montant à payer (page 1) est lu sous son libellé, non par la position dans la grille.
            if (poste != "montant-a-payer")
            {
                Assert.Contains(MotifPosition, v.Motif ?? string.Empty, StringComparison.Ordinal);
            }
        }

        Assert.Equal("23,45", V(r, "commune-taux").TexteLu);
        Assert.Equal(2, new[] { "montant-impot", "montant-a-payer" }.Count(p => V(r, p).ControleSeul is false));
    }

    [Fact]
    public void La_colonne_vide_est_sans_valeur_et_sans_erreur()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif());

        foreach (var poste in new[] { "tse-taux", "tse-base", "tse-cotisation" })
        {
            var v = V(r, poste);
            Assert.Null(v.Valeur);
            Assert.True(v.Vide);
            Assert.Equal(NiveauValeurAvis.NonTrouve, v.Niveau);
        }
    }

    [Fact]
    public void Une_colonne_vide_ne_decale_jamais_les_suivantes()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["22,98", "", "10,95", "", "5,10", "0,75", ""],
            Taux2026 = ["23,45", "", "11,10", "", "5,30", "0,80", ""],
            Cotisation2025 = ["287", "", "137", "", "64", "9", ""],
            Cotisation2026 = ["293", "", "139", "", "66", "10", "508"],
            Variation = ["+2,1", "", "+1,5", "", "+3,1", "+11,1", ""],
        };
        avis.Biens[0].Base = ["1 250", "", "1 250", "", "1 250", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "", "139", "", "66", "10", "508"];
        avis.MontantImpot = "544";
        avis.MontantAPayer = "544,00 €";

        var r = Lire(avis);

        Assert.Equal(11.10m, V(r, "intercommunalite-taux").Valeur);
        Assert.Equal(139m, V(r, "intercommunalite-cotisation").Valeur);
        Assert.Equal(5.30m, V(r, "teom-taux").Valeur);
        Assert.Equal(0.80m, V(r, "gemapi-taux").Valeur);
        Assert.True(V(r, "syndicat-base").Vide);
        Assert.True(V(r, "tse-base").Vide);
        Assert.Equal(508m, V(r, "total-cotisations").Valeur);
    }

    [Fact]
    public void Le_quatrieme_emplacement_est_lu_s_il_est_servi()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif
        {
            Taux2025 = ["22,98", "0,60", "10,95", "0,20", "5,10", "0,75", ""],
            Taux2026 = ["23,45", "0,64", "11,10", "0,21", "5,30", "0,80", ""],
            Cotisation2025 = ["287", "7", "137", "2", "64", "9", ""],
            Cotisation2026 = ["293", "8", "139", "3", "66", "10", "519"],
        };
        avis.Biens[0].Base = ["1 250", "1 250", "1 250", "1 250", "1 250", "1 250", ""];
        avis.Biens[0].Cotisation = ["293", "8", "139", "3", "66", "10", "519"];
        avis.MontantImpot = "555";
        avis.MontantAPayer = "555,00 €";

        var r = Lire(avis);

        Assert.Equal(0.21m, V(r, "tse-taux").Valeur);
        Assert.Equal(3m, V(r, "tse-cotisation").Valeur);
        Assert.Equal(5.30m, V(r, "teom-taux").Valeur);
    }

    [Fact]
    public void Un_nombre_a_moins_de_trois_points_d_une_frontiere_est_ambigu_et_un_nombre_au_dela_est_attribue()
    {
        var proche = new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [118, 150.5, 249, 316, 382, 448, 520] };
        var loin = new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [118, 156, 249, 316, 382, 448, 520] };

        var rProche = Lire(proche);
        var rLoin = Lire(loin);

        // Un nombre ambigu l'est pour les deux colonnes voisines ; aucune n'est choisie.
        foreach (var poste in new[] { "syndicat-base", "commune-base" })
        {
            var ambigu = V(rProche, poste);
            Assert.Null(ambigu.Valeur);
            Assert.Equal(NiveauValeurAvis.Ambigu, ambigu.Niveau);
            Assert.Equal([1250m], ambigu.Candidats);
        }

        Assert.Equal(1250m, V(rProche, "intercommunalite-base").Valeur);
        Assert.Equal(1250m, V(rLoin, "syndicat-base").Valeur);
        Assert.Equal(1250m, V(rLoin, "commune-base").Valeur);
    }

    [Fact]
    public void Une_autre_annee_est_refusee_par_une_phrase_qui_cite_l_annee_lue()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { Annee = "2025" });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Contains("2025", r.Message, StringComparison.Ordinal);
        Assert.Contains("2026", r.Message, StringComparison.Ordinal);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Une_annee_illisible_est_refusee()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { AvecDate = false });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.MillesimeDifferent, r.Motif);
        Assert.Contains("illisible", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_pieges_de_la_page_1_et_de_la_phrase_de_la_page_2_ne_sont_jamais_lus()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif());

        var lues = r.Valeurs.Where(v => v.Valeur is not null).Select(v => v.Valeur!.Value).ToList();
        // Taux du paragraphe (0,45 et 1,60), montant communal de la phrase (2 345), nombre de la ligne « (C) : », numéro de l'adresse, code du bas de page.
        foreach (var piege in new[] { 0.45m, 1.60m, 2345m, 123456m, 12m, 123m })
        {
            Assert.DoesNotContain(piege, lues);
        }

        Assert.Equal(19, lues.Count);
    }

    [Fact]
    public void Les_glyphes_non_resolus_hors_des_lignes_lues_sont_comptes_et_signales_sans_refus()
    {
        var avec = Lire(new AvisTaxeFonciereSansIntituleFictif());
        var sans = Lire(new AvisTaxeFonciereSansIntituleFictif { AvecBlocGlyphes = false });

        Assert.True(avec.EstReconnu, "Refus : " + avec.Motif + " — " + avec.Message);
        Assert.Contains(avec.Rappels, x => x.Contains("caractères illisibles", StringComparison.Ordinal) && x.Contains("page 1", StringComparison.Ordinal) && x.Contains("ignorés", StringComparison.Ordinal));
        Assert.DoesNotContain(sans.Rappels, x => x.Contains("caractères illisibles", StringComparison.Ordinal));
        Assert.Equal(1250m, V(avec, "commune-base").Valeur);
    }

    [Fact]
    public void Un_glyphe_non_resolu_sur_la_ligne_de_la_date_fait_refuser_l_avis()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { GlypheSurLaLigneDeLaDate = true });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Contains("saisissez", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_montant_a_payer_aux_glyphes_non_resolus_fait_refuser_l_avis_et_n_est_jamais_une_valeur()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { MontantAPayerIllisible = true });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Adapter_un_document_deja_adapte_donne_les_memes_valeurs_motifs_et_propositions_en_lecture_par_positions()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif { MontantImpot = "560", MontantAPayer = "560,00 €" };
        var descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.TaxeFonciere).ToList();
        var premiere = LectureAvisTaxeFonciere.LireDocument(avis.Extraction(), descripteurs).Document!;

        var seconde = LectureAvisTaxeFonciere.Adapter(premiere);

        Assert.Equal(premiere.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Confiance, v.Motif, v.MotifNonProposee)), seconde.Document!.Valeurs.Select(v => (v.PosteId, v.Valeur, v.Confiance, v.Motif, v.MotifNonProposee)));
        Assert.NotNull(premiere.Valeurs.Single(v => v.PosteId == "montant-impot").MotifNonProposee);
        Assert.Equal(1, seconde.Valeurs.Single(v => v.PosteId == "montant-impot").Motif!.Split("Valeur non cochée").Length - 1);
    }

    [Fact]
    public void Un_glyphe_non_resolu_sur_la_grille_fait_refuser_l_avis()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { GlypheSurLaGrille = true });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
    }

    [Fact]
    public void Un_avis_a_plusieurs_biens_est_refuse_avec_le_motif_exact()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien { Adresse = "7 rue du Second", Base = ["800", "", "", "", "", "", ""], Cotisation = ["188", "", "", "", "", "", "188"] });

        var r = Lire(avis);

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.PlusieursBiens, r.Motif);
        Assert.Equal("Cet avis porte plusieurs biens : saisissez-les à la main dans le module Taxe foncière ; rien n'est réparti entre eux et aucun nombre n'a été importé.", r.Message);
        Assert.Empty(r.Valeurs);
    }

    [Fact]
    public void Un_second_bien_sans_valeur_est_ignore()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Biens.Add(new AvisTaxeFonciereSansIntituleFictif.Bien { Adresse = "7 rue du Second", Base = ["", "", "", "", "", "", ""], Cotisation = ["", "", "", "", "", "", ""] });

        var r = Lire(avis);

        Assert.Equal(1250m, V(r, "commune-base").Valeur);
        Assert.Equal(552m, V(r, "montant-impot").Valeur);
    }

    [Fact]
    public void Un_avis_coherent_est_entierement_propose()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif());

        Assert.Equal(19, r.Valeurs.Count(v => v.Valeur is not null));
        Assert.All(r.Valeurs.Where(v => v.Valeur is not null), v => Assert.Null(v.MotifNonProposee));
        Assert.Equal(5, r.Controles.Count(c => c.Id.StartsWith("base-taux-", StringComparison.Ordinal)));
        Assert.All(r.Controles.Where(c => c.Id.StartsWith("base-taux-", StringComparison.Ordinal)), c => Assert.True(c.Reussi));
    }

    [Fact]
    public void Une_colonne_dont_base_fois_taux_ne_retrouve_pas_la_cotisation_est_montree_sans_etre_proposee()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif { Cotisation2026 = ["300", "8", "139", "", "66", "10", "523"], MontantImpot = "559", MontantAPayer = "559,00 €" };
        avis.Biens[0].Cotisation = ["300", "8", "139", "", "66", "10", "523"];

        var r = Lire(avis);

        foreach (var poste in new[] { "commune-taux", "commune-base", "commune-cotisation" })
        {
            var v = V(r, poste);
            Assert.NotNull(v.Valeur);
            Assert.Contains("non cochée", v.MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
            Assert.Contains("Vérifiez", v.MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        }

        Assert.Null(V(r, "syndicat-cotisation").MotifNonProposee);
        Assert.Null(V(r, "montant-impot").MotifNonProposee);
    }

    [Fact]
    public void Un_montant_de_l_impot_different_des_cotisations_et_des_frais_est_montre_sans_etre_propose()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { MontantImpot = "560", MontantAPayer = "560,00 €" });

        var impot = V(r, "montant-impot");
        Assert.Equal(560m, impot.Valeur);
        Assert.Contains("non cochée", impot.MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("frais de gestion", impot.MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        var aPayer = V(r, "montant-a-payer");
        Assert.Equal(560m, aPayer.Valeur);
        Assert.Contains("non cochée", aPayer.MotifNonProposee ?? string.Empty, StringComparison.Ordinal);

        Assert.Null(V(r, "commune-cotisation").MotifNonProposee);
    }

    [Fact]
    public void Un_montant_a_payer_different_du_montant_de_l_impot_n_est_pas_propose()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { MontantAPayer = "500,00 €" });

        Assert.Equal(500m, V(r, "montant-a-payer").Valeur);
        Assert.Contains("non cochée", V(r, "montant-a-payer").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Null(V(r, "montant-impot").MotifNonProposee);
    }

    [Fact]
    public void Un_controle_non_evaluable_ne_propose_pas_les_valeurs_qu_il_concerne()
    {
        // Une cotisation est à moins de 3 points d'une frontière : ambiguë pour les deux colonnes voisines ; la somme des cotisations et le total recalculé ne peuvent pas être évalués.
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { XCotisationPerso = [118, 150.5, 254, 316, 384, 453, 520] });

        Assert.Equal(NiveauValeurAvis.Ambigu, V(r, "syndicat-cotisation").Niveau);
        Assert.Equal(NiveauValeurAvis.Ambigu, V(r, "commune-cotisation").Niveau);
        Assert.Contains("n'a pas pu être", V(r, "montant-impot").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("non cochée", V(r, "intercommunalite-cotisation").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        // Les colonnes dont la cotisation est lue gardent leur contrôle base × taux ; celles dont une cotisation est ambiguë ne sont pas proposées.
        Assert.Null(V(r, "intercommunalite-taux").MotifNonProposee);
        Assert.Contains("non cochée", V(r, "syndicat-taux").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("non cochée", V(r, "commune-taux").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_total_des_cotisations_different_de_la_somme_ne_propose_aucune_cotisation()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Biens[0].Cotisation = ["293", "8", "139", "", "66", "10", "520"];

        var r = Lire(avis);

        Assert.Contains("non cochée", V(r, "commune-cotisation").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("non cochée", V(r, "gemapi-cotisation").MotifNonProposee ?? string.Empty, StringComparison.Ordinal);
        Assert.Null(V(r, "commune-base").MotifNonProposee);
    }

    [Fact]
    public void Faute_de_deux_nombres_isoles_sous_la_grille_les_frais_et_le_montant_de_l_impot_ne_sont_pas_lus()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { Frais = string.Empty });

        foreach (var poste in new[] { "frais-de-gestion", "montant-impot" })
        {
            Assert.Null(V(r, poste).Valeur);
        }

        Assert.Equal(552m, V(r, "montant-a-payer").Valeur);
    }

    [Fact]
    public void Un_avis_d_impot_sur_le_revenu_fictif_n_est_pas_un_avis_de_taxe_fonciere()
    {
        var r = LectureAvisTaxeFonciere.Lire(new AvisImpotRevenuFictif().Extraction());

        Assert.False(r.EstReconnu);
        Assert.Contains("n'est pas un avis de taxe foncière", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_liasse_fictive_n_est_pas_un_avis_de_taxe_fonciere()
    {
        var r = LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new LiasseFictive().Pdf()));

        Assert.False(r.EstReconnu);
        Assert.Contains("n'est pas un avis de taxe foncière", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_pdf_quelconque_a_grille_de_nombres_n_est_pas_un_avis_de_taxe_fonciere()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { AvecPageUn = false });

        Assert.False(r.EstReconnu);
        Assert.Contains("n'est pas un avis de taxe foncière", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_page_1_d_avis_sans_grille_n_est_pas_un_avis_lisible()
    {
        // Rangées de taux sans décimales : ce n'est pas la grille de l'avis.
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { Taux2025 = ["22", "1", "10", "", "5", "1", ""], Taux2026 = ["23", "1", "11", "", "5", "1", ""] });

        Assert.False(r.EstReconnu);
        Assert.Contains("n'est pas un avis de taxe foncière", r.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void L_ancien_avis_a_intitules_en_texte_reste_lu_par_la_lecture_du_document_et_n_est_jamais_refuse_pour_plusieurs_formats()
    {
        var descripteurs = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.TaxeFonciere).ToList();

        var ancien = LectureAvisTaxeFonciere.LireDocument(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisTaxeFonciereFictif().Pdf()), descripteurs);
        var nouveau = LectureAvisTaxeFonciere.LireDocument(new AvisTaxeFonciereSansIntituleFictif().Extraction(), descripteurs);

        Assert.True(ancien.EstReconnu, "Refus : " + ancien.Motif + " — " + ancien.Message);
        Assert.Equal(1, ancien.Document!.Descripteur.Version);
        Assert.True(nouveau.EstReconnu, "Refus : " + nouveau.Motif + " — " + nouveau.Message);
        Assert.Equal(2, nouveau.Document!.Descripteur.Version);
    }

    [Fact]
    public async Task La_relecture_coche_ce_qui_est_propose_et_laisse_decoche_ce_qui_ne_l_est_pas()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif { MontantImpot = "560", MontantAPayer = "560,00 €" };
        var banc = new ImportAvisTaxeFonciereBanc();

        await banc.ImporterAsync(avis.Pdf());

        var lignes = Assert.Single(banc.Dialogues.RelecturesRecues).Lignes;
        Assert.True(lignes.Single(l => l.PosteId == "commune-base").Retenir);
        Assert.True(lignes.Single(l => l.PosteId == "commune-base").PeutRetenir);
        var impot = lignes.Single(l => l.PosteId == "montant-impot");
        Assert.True(impot.PeutRetenir);
        Assert.False(impot.Retenir);
        Assert.Contains("non cochée", impot.Motif, StringComparison.Ordinal);
        Assert.False(lignes.Single(l => l.PosteId == "montant-a-payer").Retenir);
    }

    // --- Retouche après revue (J53, étape 1, 2026-12-09) ---

    [Fact]
    public void Un_glyphe_non_resolu_sur_la_ligne_du_libelle_a_payer_fait_refuser_l_avis()
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { GlypheSurLeLibelle = true });

        Assert.False(r.EstReconnu);
        Assert.Equal(MotifImport.GlyphesIllisibles, r.Motif);
        Assert.Empty(r.Valeurs);
    }

    [Theory]
    [InlineData("Zorglub")]
    [InlineData("Montant dû")]
    [InlineData("X")]
    public void Le_mot_qui_precede_a_payer_est_quelconque_et_le_montant_est_lu(string mot)
    {
        var r = Lire(new AvisTaxeFonciereSansIntituleFictif { MotAvantAPayer = mot });

        Assert.Equal(552m, V(r, "montant-a-payer").Valeur);
    }

    [Fact]
    public void Une_ligne_date_leurre_d_une_autre_annee_placee_plus_haut_ne_fait_pas_refuser_l_avis()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Parasites.Add((235, 600, "Date de référence : 01/01/2025", 1));

        var r = Lire(avis);

        Assert.True(r.EstReconnu, "Refus : " + r.Motif + " — " + r.Message);
        Assert.Equal(2025, r.Millesime);
    }

    [Fact]
    public void Un_nombre_hors_des_colonnes_sur_une_rangee_dont_la_cellule_est_vide_porte_le_motif_nombre_hors_grille()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        // Rangée des bases (y = 626) : un nombre à gauche de la première colonne ; l'emplacement des taxes spéciales est vide.
        avis.Parasites.Add((30, 626, "999", 2));

        var r = Lire(avis);

        var vide = V(r, "tse-base");
        Assert.Null(vide.Valeur);
        Assert.True(vide.Vide);
        Assert.Contains("hors des colonnes", vide.Motif ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("n'y figure pas", vide.Motif ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("hors des colonnes", V(r, "commune-base").Motif ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_nombre_parasite_isole_dans_la_colonne_du_total_fait_que_les_frais_et_l_impot_ne_sont_pas_lus()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Parasites.Add((524, 220, "77", 2));

        var r = Lire(avis);

        foreach (var poste in new[] { "frais-de-gestion", "montant-impot" })
        {
            Assert.Null(V(r, poste).Valeur);
            Assert.Contains("plus de deux nombres isolés", V(r, poste).Motif ?? string.Empty, StringComparison.Ordinal);
        }

        Assert.Equal(552m, V(r, "montant-a-payer").Valeur);
        Assert.Equal(516m, V(r, "total-cotisations").Valeur);
    }

    [Fact]
    public void Un_nombre_colle_a_un_mot_a_gauche_dans_la_colonne_du_total_n_est_pas_isole()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Parasites.Add((500, 220, "Ref 77", 2));

        var r = Lire(avis);

        Assert.Equal(36m, V(r, "frais-de-gestion").Valeur);
        Assert.Equal(552m, V(r, "montant-impot").Valeur);
    }

    [Fact]
    public void Un_nombre_a_exactement_trois_points_d_une_frontiere_est_ambigu_et_a_3_01_points_il_est_attribue()
    {
        // Frontière commune/syndicat à 150 : ambiguïté sur [147 ; 153] (inclusive).
        var droite = Lire(new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [118, 153, 249, 316, 382, 448, 520] });
        var droiteLoin = Lire(new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [118, 153.01, 249, 316, 382, 448, 520] });
        var gauche = Lire(new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [147, 183, 249, 316, 382, 448, 520] });
        var gaucheLoin = Lire(new AvisTaxeFonciereSansIntituleFictif { XBasePerso = [146.99, 183, 249, 316, 382, 448, 520] });

        Assert.Equal(NiveauValeurAvis.Ambigu, V(droite, "syndicat-base").Niveau);
        Assert.Equal(NiveauValeurAvis.Ambigu, V(droite, "commune-base").Niveau);
        Assert.Equal(1250m, V(droiteLoin, "syndicat-base").Valeur);
        Assert.Equal(1250m, V(droiteLoin, "commune-base").Valeur);
        Assert.Equal(NiveauValeurAvis.Ambigu, V(gauche, "commune-base").Niveau);
        Assert.Equal(1250m, V(gaucheLoin, "commune-base").Valeur);
        Assert.Equal(1250m, V(gaucheLoin, "syndicat-base").Valeur);
    }

    [Fact]
    public void Un_nombre_de_six_chiffres_aligne_sur_son_debut_reste_dans_sa_colonne()
    {
        var avis = new AvisTaxeFonciereSansIntituleFictif();
        avis.Biens[0].Base = ["123 456", "123 456", "123 456", "", "123 456", "123 456", ""];

        var r = Lire(avis);

        foreach (var poste in new[] { "commune-base", "syndicat-base", "intercommunalite-base", "teom-base", "gemapi-base" })
        {
            Assert.Equal(123456m, V(r, poste).Valeur);
            Assert.DoesNotContain("hors des colonnes", V(r, poste).Motif ?? string.Empty, StringComparison.Ordinal);
        }
    }
}

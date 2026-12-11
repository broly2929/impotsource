using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Valeurs d'un bilan de cabinet appliquées au module Location meublée quand le PDF n'a pas de liasse (J40, étape 2, D59) : Terrains et Constructions (brut), dotation d'une année pleine sous conditions, cumul jamais tiré
/// du bilan. Toujours « à vérifier » avec la réserve du descripteur ; avec une liasse, les valeurs du cabinet restent de contrôle seul. PDF fictifs en mémoire (montants inventés du foyer fictif G4).
/// </summary>
public class ImportBilanCabinetLmnpTests
{
    private const string Marque = "importé, à vérifier";
    private const string Terrain = "terrains-brut";
    private const string Constructions = "constructions-brut";
    private const string Dotation = "dotations-amortissements";

    private const string MotifConstructionsRegroupees =
        "La ligne Constructions d'un bilan peut regrouper la construction et ses agencements : le bilan ne les sépare pas ; saisissez les valeurs d'après le tableau des immobilisations.";

    private static byte[] Cabinet(BilanCabinetFictif? bilan = null) => (bilan ?? new BilanCabinetFictif()).Pdf();

    // --- Valeurs applicables -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_bilan_seul_ecrit_terrain_construction_et_dotation_avec_la_marque_sans_toucher_au_cumul_ni_a_la_duree()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        b.Preparer(Cabinet(), Confirmer);

        Assert.True(await b.Importer());

        var construction = Immo(bien, NatureImmobilisation.Construction);
        Assert.Equal("18000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
        Assert.Equal("72000", construction.Valeur.Texte);
        Assert.Equal("1440", construction.DeductionDuree.Dotation.Texte);
        Assert.True(construction.DeductionDuree.Ouverte);
        Assert.True(bien.CumulComptable.EstVide);
        Assert.Equal(string.Empty, construction.DureeAnnees.Texte);
        Assert.Equal("01/04/2022", construction.MiseEnService.Texte);
        Assert.All(new[] { Immo(bien, NatureImmobilisation.Terrain).Valeur, construction.Valeur, construction.DeductionDuree.Dotation }, c => Assert.Equal(Marque, c.LibelleAVerifier));
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Les_trois_lignes_du_cabinet_sont_cochees_a_verifier_jamais_lues_avec_la_reserve_du_descripteur()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.All(new[] { Terrain, Constructions, Dotation }, poste =>
        {
            var ligne = Ligne(r, poste);
            Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
            Assert.True(ligne.Retenir, poste);
            Assert.Contains("mise en page d'un seul cabinet", ligne.Motif, StringComparison.Ordinal);
        });
        Assert.Equal(3, r.NombreRetenues);
        Assert.Equal(0, r.NombreLus);
    }

    [Fact]
    public async Task Les_postes_non_utiles_du_cabinet_restent_de_controle_seul_et_replies()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.Equal(3, r.LignesAffichees.Count);
        Assert.Equal(10, r.Lignes.Count(l => l.EstControleSeul));
        Assert.All(r.Lignes.Where(l => l.EstControleSeul), l => Assert.False(l.PeutRetenir));
    }

    [Fact]
    public async Task Le_choix_du_logement_parle_du_bilan()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), appliquer: false);

        await b.Importer();

        Assert.Equal("Logement concerné par le bilan", b.Relecture.Choix!.Titre);
        Assert.Equal("Ce bilan ne concerne que ce logement", b.Relecture.Choix.LibelleConfirmation);
        Assert.False(b.Relecture.Choix.Confirme);
        Assert.False(b.Relecture.PeutAppliquer);
    }

    // --- Constructions : agencements ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_agencement_la_ligne_Constructions_est_cochable_avec_un_motif_sur_le_regroupement_possible()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, Constructions);
        Assert.True(ligne.PeutRetenir);
        Assert.Contains("peut regrouper la construction et ses agencements", ligne.Motif, StringComparison.Ordinal);
        Assert.DoesNotContain("peut regrouper", Ligne(b.Relecture, Terrain).Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Avec_un_agencement_la_ligne_Constructions_n_est_pas_cochable_et_dit_pourquoi_sans_rien_ecrire()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, agencements: true);
        b.Preparer(Cabinet(), Confirmer);

        Assert.True(await b.Importer());

        var ligne = Ligne(b.Relecture, Constructions);
        Assert.False(ligne.PeutRetenir);
        Assert.Equal(MotifConstructionsRegroupees, ligne.Erreur);
        Assert.True(Immo(bien, NatureImmobilisation.Construction).Valeur.EstVide);
        Assert.True(Immo(bien, NatureImmobilisation.AgencementsTravaux).Valeur.EstVide);
        // Contrôle positif : le terrain, lui, est écrit.
        Assert.Equal("18000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
    }

    // --- Dotation d'une année pleine ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_dotation_du_cabinet_porte_le_motif_de_toutes_les_immobilisations_amorties()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var motif = Ligne(b.Relecture, Dotation).Motif;
        Assert.Contains("toutes les immobilisations amorties de l'entreprise (2052-SD, ligne GA)", motif, StringComparison.Ordinal);
        Assert.Contains("seule immobilisation amortie", motif, StringComparison.Ordinal);
        Assert.Contains("ni le dernier du plan ni marqué par une cession", motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_periode_non_lue_ou_autre_que_l_annee_civile_n_autorise_pas_la_dotation()
    {
        foreach (var garde in new (string Debut, string Fin)?[] { null, ("01/04/2025", "31/12/2025"), ("01/07/2024", "30/06/2025") })
        {
            var b = new BancImportBilanLmnp();
            var bien = Studio(b.Lmnp);
            b.Preparer(Cabinet(new BilanCabinetFictif { Garde = garde }), Confirmer);

            Assert.True(await b.Importer());

            var ligne = Ligne(b.Relecture, Dotation);
            Assert.False(ligne.PeutRetenir);
            Assert.Contains("du 01/01/2025 au 31/12/2025", ligne.Erreur, StringComparison.Ordinal);
            Assert.True(Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Dotation.EstVide);
            // Contrôle positif : le reste du bilan est applicable.
            Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
        }
    }

    [Theory]
    [InlineData("02/01/2025")]
    [InlineData("")]
    public async Task La_dotation_n_est_pas_proposee_si_la_construction_n_est_pas_en_service_au_plus_tard_le_1er_janvier(string miseEnService)
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, miseEnService);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, Dotation);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("01/01/2025", ligne.Erreur, StringComparison.Ordinal);
        Assert.True(Ligne(b.Relecture, Constructions).PeutRetenir);
    }

    [Fact]
    public async Task La_dotation_est_proposee_une_construction_en_service_le_1er_janvier()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, "01/01/2025");
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.True(Ligne(b.Relecture, Dotation).PeutRetenir);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task La_dotation_n_est_pas_proposee_si_le_logement_a_une_autre_immobilisation_amortissable(bool agencements, bool mobilier)
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, agencements: agencements, mobilier: mobilier);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, Dotation);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("plusieurs immobilisations amortissables", ligne.Erreur, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_dotation_est_proposee_sans_terrain_une_seule_construction_amortissable()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, terrain: false);
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.True(Ligne(b.Relecture, Dotation).PeutRetenir);
        Assert.False(Ligne(b.Relecture, Terrain).PeutRetenir);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task La_dotation_n_est_pas_proposee_si_un_des_deux_cumuls_de_la_zone_est_saisi(bool premier)
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        var zone = Immo(bien, NatureImmobilisation.Construction).DeductionDuree;
        (premier ? zone.CumulPremiereAnnee : zone.CumulAnneeSuivante).Texte = "2 520";
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        await b.Importer();

        var ligne = Ligne(b.Relecture, Dotation);
        Assert.False(ligne.PeutRetenir);
        Assert.Contains("les deux cumuls", ligne.Erreur, StringComparison.Ordinal);
    }

    // --- Cumul : jamais tiré du bilan ------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_cumul_du_logement_n_est_jamais_tire_du_bilan_et_un_rappel_dit_comment_le_saisir()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        bien.CumulComptable.Texte = "3 960";
        b.Preparer(Cabinet(), Confirmer);

        Assert.True(await b.Importer());

        var r = b.Relecture;
        Assert.DoesNotContain(r.Lignes, l => l.Code == "lmnp.bien.cumulComptable");
        Assert.Equal("3 960", bien.CumulComptable.Texte);
        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Contains("Le bilan donne le cumul au 31/12/2025 ; le champ attend celui du 31/12/2024 : saisissez-le d'après le bilan de l'exercice précédent ou la liasse.", r.Rappels);
    }

    [Fact]
    public async Task Les_rappels_du_bilan_disent_ce_qui_n_est_jamais_importe()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(Cabinet(), appliquer: false);

        await b.Importer();

        var rappels = string.Join("\n", b.Relecture.Rappels);
        Assert.Contains("date de mise en service", rappels, StringComparison.Ordinal);
        Assert.Contains("durée", rappels, StringComparison.Ordinal);
        Assert.Contains("Frais d'acquisition", rappels, StringComparison.Ordinal);
        Assert.Contains("amortissements différés", rappels, StringComparison.Ordinal);
        Assert.Contains("déficits", rappels, StringComparison.Ordinal);
        Assert.DoesNotContain("liasse est établie par entreprise", rappels, StringComparison.Ordinal);
    }

    // --- Avec une liasse : rien ne change ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Avec_une_liasse_les_valeurs_du_cabinet_restent_de_controle_seul_et_seule_la_liasse_est_ecrite()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        var cabinet = new BilanCabinetFictif { Liasse = new LiasseFictive(), TerrainsBrut = "19 000", ConstructionsBrut = "73 000" };
        b.Preparer(Cabinet(cabinet), Confirmer);

        Assert.True(await b.Importer());

        var r = b.Relecture;
        Assert.Equal("18000", Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte);
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
        Assert.Equal("3960", bien.CumulComptable.Texte);
        Assert.All(new[] { "cabinet-" + Terrain, "cabinet-" + Constructions, "cabinet-" + Dotation }, poste =>
        {
            var ligne = Ligne(r, poste);
            Assert.True(ligne.EstControleSeul, poste);
            Assert.False(ligne.PeutRetenir, poste);
        });
        Assert.Equal("Logement concerné par la liasse", r.Choix!.Titre);
        Assert.Equal("Cette liasse ne concerne que ce logement", r.Choix.LibelleConfirmation);
        Assert.Contains(r.Rappels, x => x.Contains("liasse est établie par entreprise", StringComparison.Ordinal));
    }

    // --- Confirmations (D53) ----------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(false, "10000")]
    [InlineData(true, "18000")]
    public async Task Une_valeur_deja_saisie_est_remplacee_par_une_valeur_du_cabinet_seulement_apres_confirmation(bool oui, string attendu)
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte = "10 000";
        b.Dialogues.ConfirmationsRemplacement.Enqueue(oui);
        b.Preparer(Cabinet(), Confirmer);

        Assert.True(await b.Importer());

        var remplacement = Assert.Single(b.Dialogues.RemplacementsPresentes);
        Assert.Equal(("10000", "18000"), (remplacement.Ancienne, remplacement.Nouvelle));
        Assert.Contains("Terrain", remplacement.Champ, StringComparison.Ordinal);
        Assert.Equal(attendu, Immo(bien, NatureImmobilisation.Terrain).Valeur.Texte.Replace(" ", string.Empty, StringComparison.Ordinal));
        // Les autres valeurs, vides, sont écrites sans question.
        Assert.Equal("72000", Immo(bien, NatureImmobilisation.Construction).Valeur.Texte);
    }

    [Fact]
    public async Task Annuler_n_ecrit_rien_et_ne_leve_pas_l_indicateur_modifie()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        var avant = b.Serialise();
        var modifie = b.Document.Modifie;
        b.Preparer(Cabinet(), Confirmer, appliquer: false);

        Assert.False(await b.Importer());

        Assert.Equal(avant, b.Serialise());
        Assert.True(Immo(bien, NatureImmobilisation.Terrain).Valeur.EstVide);
        Assert.Equal(modifie, b.Document.Modifie);
    }

    [Fact]
    public async Task Le_fichier_du_foyer_est_celui_de_la_meme_saisie_faite_a_la_main()
    {
        var importe = new BancImportBilanLmnp();
        var bienImporte = Studio(importe.Lmnp);
        importe.Preparer(Cabinet(), Confirmer);
        Assert.True(await importe.Importer());

        var main = new BancImportBilanLmnp();
        var bienMain = Studio(main.Lmnp);
        Immo(bienMain, NatureImmobilisation.Terrain).Valeur.Texte = "18000";
        Immo(bienMain, NatureImmobilisation.Construction).Valeur.Texte = "72000";
        Immo(bienMain, NatureImmobilisation.Construction).DeductionDuree.Dotation.Texte = "1440";

        Assert.Equal(main.Serialise(), importe.Serialise());
        Assert.Equal(bienMain.Immobilisations.Count, bienImporte.Immobilisations.Count);
    }
}

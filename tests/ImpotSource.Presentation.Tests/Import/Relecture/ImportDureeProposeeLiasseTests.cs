using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Import.Lecture;
using ImpotSource.Presentation.Tests.Modules;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// J55, étape 2 (D74, partie 2) : après l'import de la liasse, la durée d'amortissement est proposée par l'écran, hors du repli « Je n'ai pas la durée », sans exiger la date de mise en service ;
/// quand rien n'est proposé, la phrase du cas dit pourquoi. PDF fictifs en mémoire (foyer fictif G4 : construction 72 000, dotation 1 440, donc 50 ans).
/// Sources de la fiche du 2026-12-10 : BOI-BIC-AMT-20-10 § 120, 140, 190, 210 à 250, 330 ; 2033-C (lignes 420 à 436, 510 à 526).
/// </summary>
public class ImportDureeProposeeLiasseTests
{
    private const string Marque = "importé, à vérifier";

    private const string PhraseProposition =
        "Durée proposée : 50 ans, valeur brute des constructions divisée par la dotation de l'exercice (lignes 430 et 522 de la liasse). À confirmer auprès de votre comptable.";

    private const string PhraseRienSaisi =
        "Votre comptable ne donne pas la durée ? Dépliez « Je n'ai pas la durée » ci-dessous : une dotation d'une année pleine ou deux cumuls suffisent pour la proposer.";

    private const string PhraseBilanSansDate = "Saisissez d'abord la date de mise en service, puis importez de nouveau le bilan : la durée sera alors proposée.";

    private const string RefusB = "Aucune durée proposée : aucun amortissement n'existait au début de l'exercice ; la dotation de la première année est réduite selon la date de mise en service.";

    private const string RefusC = "Aucune durée proposée : la dotation de l'exercice est nulle ou illisible.";

    private const string RefusD1 =
        "Aucune durée proposée : une entrée, une sortie ou une reprise a modifié la ligne Constructions pendant l'exercice ; la dotation n'est pas celle d'une année pleine.";

    private const string RefusD2 = "Aucune durée proposée : la construction est entièrement amortie ; la dernière dotation n'est que le solde.";

    private const string NonLue520 = "Aucune durée proposée : la ligne 520 de la liasse n'a pas été lue.";
    private const string NonLue522 = "Aucune durée proposée : la ligne 522 de la liasse n'a pas été lue.";
    private const string NonLue432 = "Aucune durée proposée : la ligne 432 de la liasse n'a pas été lue.";
    private const string NonLue434 = "Aucune durée proposée : la ligne 434 de la liasse n'a pas été lue.";
    private const string NonLue524 = "Aucune durée proposée : la ligne 524 de la liasse n'a pas été lue.";
    private const string NonLue526 = "Aucune durée proposée : la ligne 526 de la liasse n'a pas été lue.";

    private const string RefusF =
        "Aucune durée proposée : le terrain n'apparaît pas séparément ou est amorti ; la valeur des constructions ne peut pas servir de base.";

    private static async Task<(BancImportBilanLmnp Banc, BienSaisie Bien, ImmobilisationSaisie Construction)> Importer(LiasseFictive liasse, string miseEnService = "", bool? dotation = null)
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, miseEnService);
        b.Preparer(liasse.Pdf(), r =>
        {
            Confirmer(r);
            if (dotation is { } geste && Ligne(r, "c-522").PeutRetenir)
            {
                Ligne(r, "c-522").Retenir = geste;
            }
        });
        Assert.True(await b.Importer());
        return (b, bien, Immo(bien, NatureImmobilisation.Construction));
    }

    private static async Task<LigneRelecture> LigneDotation(LiasseFictive liasse, string miseEnService = "")
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp, miseEnService);
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);
        await b.Importer();
        return Ligne(b.Relecture, "c-522");
    }

    // --- 1. La date n'est plus exigée pour proposer la ligne 522 -----------------------------------------------------------------------------------

    [Theory]
    [InlineData("02/01/2025")]
    [InlineData("01/04/2025")]
    public async Task Avec_une_date_posterieure_au_debut_de_l_exercice_la_dotation_est_proposee_non_cochee_et_le_motif_dit_de_la_cocher(string miseEnService)
    {
        var ligne = await LigneDotation(new LiasseFictive(), miseEnService);

        Assert.True(ligne.PeutRetenir);
        Assert.False(ligne.Retenir);
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.Contains("Cochez-la pour que l'écran propose la durée", ligne.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_date_la_dotation_est_cochee_d_office_sans_invitation_a_la_cocher()
    {
        var ligne = await LigneDotation(new LiasseFictive(), "");

        Assert.True(ligne.PeutRetenir);
        Assert.True(ligne.Retenir);
        Assert.Equal(NiveauConfiance.AVerifier, ligne.Confiance);
        Assert.DoesNotContain("Cochez-la", ligne.Motif, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_aucun_geste_apres_l_import_l_ecran_propose_la_duree_sans_date()
    {
        var (_, _, construction) = await Importer(new LiasseFictive());

        Assert.Equal(50, construction.DeductionDuree.DureeProposee);
        Assert.StartsWith(PhraseProposition, construction.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("01/04/2022")]
    [InlineData("01/01/2025")]
    public async Task Avec_une_date_au_plus_tard_le_premier_janvier_la_dotation_reste_cochee_par_defaut(string miseEnService)
    {
        var ligne = await LigneDotation(new LiasseFictive(), miseEnService);

        Assert.True(ligne.PeutRetenir);
        Assert.True(ligne.Retenir);
    }

    // --- 2. Les cas non défendables disent pourquoi, avec la phrase de la fiche ---------------------------------------------------------------------

    [Theory]
    [InlineData(520, "0", RefusB)]
    [InlineData(520, "n/a", NonLue520)]
    [InlineData(522, "0", RefusC)]
    [InlineData(522, "n/a", NonLue522)]
    [InlineData(432, "n/a", NonLue432)]
    [InlineData(434, "n/a", NonLue434)]
    [InlineData(524, "n/a", NonLue524)]
    [InlineData(526, "n/a", NonLue526)]
    [InlineData(432, "1 000", RefusD1)]
    [InlineData(434, "1 000", RefusD1)]
    [InlineData(524, "700", RefusD1)]
    [InlineData(526, "72 000", RefusD2)]
    [InlineData(526, "80 000", RefusD2)]
    [InlineData(420, "0", RefusF)]
    [InlineData(510, "451", RefusF)]
    [InlineData(512, "451", RefusF)]
    public async Task La_dotation_n_est_pas_proposee_et_la_phrase_du_cas_dit_pourquoi(int code, string montant, string phrase)
    {
        var liasse = new LiasseFictive();
        liasse.C[code] = montant;

        var ligne = await LigneDotation(liasse, "01/04/2022");

        Assert.False(ligne.PeutRetenir);
        Assert.Contains(phrase, ligne.Erreur, StringComparison.Ordinal);
    }

    // --- 3. Après l'import, l'écran propose la durée de lui-même, hors du repli ------------------------------------------------------------------

    [Fact]
    public async Task Apres_l_import_la_zone_propose_la_duree_avec_la_phrase_sans_montant_et_la_marque_a_verifier()
    {
        var (_, _, construction) = await Importer(new LiasseFictive());

        var zone = construction.DeductionDuree;
        Assert.Equal(50, zone.DureeProposee);
        Assert.True(zone.AfficherHorsZone);
        Assert.True(zone.PeutUtiliser);
        Assert.True(zone.AVerifier);
        Assert.Equal(Marque, zone.LibelleAVerifier);
        Assert.StartsWith(PhraseProposition, zone.Message, StringComparison.Ordinal);
        foreach (var montant in new[] { "72", "1 440", "1440", "18" })
        {
            Assert.DoesNotContain(montant, zone.Message, StringComparison.Ordinal);
        }

        Assert.True(construction.DureeAnnees.EstVide);
        Assert.True(construction.MiseEnService.EstVide);
    }

    [Fact]
    public async Task La_proposition_porte_les_reserves_sur_les_composants_la_duree_de_l_exercice_et_la_reevaluation()
    {
        var (_, _, construction) = await Importer(new LiasseFictive());

        var message = construction.DeductionDuree.Message;
        Assert.Contains("composants", message, StringComparison.Ordinal);
        Assert.Contains("douze mois", message, StringComparison.Ordinal);
        Assert.Contains("réévaluation", message, StringComparison.Ordinal);
        Assert.DoesNotContain("terrain", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_terrain_dont_les_lignes_ne_sont_pas_toutes_lues_devient_une_reserve_et_non_un_blocage()
    {
        var liasse = new LiasseFictive();
        liasse.C[510] = "n/a";

        var (_, _, construction) = await Importer(liasse);

        Assert.Equal(50, construction.DeductionDuree.DureeProposee);
        Assert.Contains("Vérifiez que le terrain figure séparément", construction.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Utiliser_cette_duree_remplit_le_champ_d_un_geste_et_rien_n_est_enregistre_avant()
    {
        var (b, _, construction) = await Importer(new LiasseFictive());
        var avant = b.Serialise();

        Assert.True(construction.DureeAnnees.EstVide);
        construction.DeductionDuree.Utiliser();

        Assert.Equal("50", construction.DureeAnnees.Texte);
        Assert.NotEqual(avant, b.Serialise());
    }

    [Fact]
    public async Task Une_date_posterieure_au_debut_de_l_exercice_alors_que_des_amortissements_existent_est_une_contradiction_non_tranchee()
    {
        var (_, _, construction) = await Importer(new LiasseFictive());
        var zone = construction.DeductionDuree;
        Assert.DoesNotContain("Contradiction", zone.Message, StringComparison.Ordinal);

        construction.MiseEnService.Texte = "01/04/2025";

        Assert.Contains("Contradiction : la date de mise en service saisie (01/04/2025) est postérieure au 01/01/2025 alors que des amortissements existaient au début de l'exercice", zone.Message, StringComparison.Ordinal);
        Assert.Contains("Rien n'est tranché", zone.Message, StringComparison.Ordinal);
        Assert.Equal(50, zone.DureeProposee);

        construction.MiseEnService.Texte = "01/01/2025";
        Assert.DoesNotContain("Contradiction", zone.Message, StringComparison.Ordinal);

        construction.MiseEnService.Texte = "01/04/2022";
        Assert.DoesNotContain("Contradiction", zone.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Modifier_la_valeur_importee_leve_la_marque_et_la_phrase_d_import()
    {
        var (_, _, construction) = await Importer(new LiasseFictive());
        var zone = construction.DeductionDuree;

        construction.Valeur.Texte = "60 000";

        Assert.False(zone.AVerifier);
        Assert.DoesNotContain("lignes 430 et 522 de la liasse", zone.Message, StringComparison.Ordinal);
        Assert.Equal(42, zone.DureeProposee);
    }

    [Fact]
    public async Task Une_duree_non_entiere_garde_le_message_des_composants_de_D46()
    {
        var liasse = new LiasseFictive();
        liasse.C[522] = "1 700";

        var (_, _, construction) = await Importer(liasse);

        var message = construction.DeductionDuree.Message;
        Assert.Contains("Durée exacte : 42,35 ans, non entière.", message, StringComparison.Ordinal);
        Assert.Contains("une seule durée ne reproduira pas exactement ses chiffres", message, StringComparison.Ordinal);
        Assert.Contains("douze mois", message, StringComparison.Ordinal);
    }

    // --- 4. Quand rien n'est proposé, l'écran le dit au même endroit ------------------------------------------------------------------------------

    [Fact]
    public async Task Quand_la_dotation_est_refusee_la_zone_garde_la_phrase_du_cas_sous_le_champ_duree()
    {
        var liasse = new LiasseFictive();
        liasse.C[520] = "0";

        var (_, _, construction) = await Importer(liasse);

        var zone = construction.DeductionDuree;
        Assert.Equal("72000", construction.Valeur.Texte);
        Assert.Null(zone.DureeProposee);
        Assert.True(zone.AfficherHorsZone);
        Assert.False(zone.PeutUtiliser);
        Assert.Equal(RefusB, zone.Message);
    }

    [Fact]
    public async Task Quand_la_ligne_est_proposee_mais_non_cochee_la_zone_invite_a_deplier_Je_n_ai_pas_la_duree()
    {
        var (_, _, construction) = await Importer(new LiasseFictive(), dotation: false);

        var zone = construction.DeductionDuree;
        Assert.True(zone.Dotation.EstVide);
        Assert.Null(zone.DureeProposee);
        Assert.True(zone.AfficherHorsZone);
        Assert.Equal(PhraseRienSaisi, zone.Message);
    }

    [Fact]
    public async Task Annuler_la_relecture_ne_laisse_aucune_phrase_dans_la_zone()
    {
        var liasse = new LiasseFictive();
        liasse.C[520] = "0";
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, "");
        b.Preparer(liasse.Pdf(), Confirmer, appliquer: false);

        await b.Importer();

        Assert.Equal(PhraseRienSaisi, Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Message);
    }

    // --- 5. Hors import : la zone invite, et n'est visible hors repli que tant que la durée manque -------------------------------------------------

    [Fact]
    public void Sans_import_la_zone_hors_repli_invite_tant_que_la_duree_est_vide_puis_se_retire_quand_la_duree_est_saisie()
    {
        var m = OutilsLmnp.Nouveau();
        var immobilisation = OutilsLmnp.Bien(m, "9 000", valeur: "100 000", duree: "").Immobilisations[0];
        var zone = immobilisation.DeductionDuree;

        Assert.True(zone.AfficherHorsZone);
        Assert.Equal(PhraseRienSaisi, zone.Message);
        Assert.False(zone.AVerifier);

        immobilisation.DureeAnnees.Texte = "20";

        Assert.False(zone.AfficherHorsZone);

        zone.Dotation.Texte = "2 000";
        Assert.True(zone.AfficherHorsZone);
    }

    [Fact]
    public void Un_terrain_n_affiche_rien_hors_du_repli()
    {
        var m = OutilsLmnp.Nouveau();
        var immobilisation = OutilsLmnp.Bien(m, "9 000", valeur: "100 000", duree: "").Immobilisations[0];

        immobilisation.Nature = NatureImmobilisation.Terrain;

        Assert.False(immobilisation.DeductionDuree.AfficherHorsZone);
        Assert.Equal(string.Empty, immobilisation.DeductionDuree.Message);
    }

    // --- 6. Construction créée par l'import : même règle -------------------------------------------------------------------------------------------

    [Fact]
    public async Task Une_construction_creee_recoit_la_proposition_quand_la_dotation_est_cochee()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.NomNouveau = "Studio du port";
            r.Choix.Confirme = true;
            r.Creations.Single(c => c.Code == CreationImport.CodeTerrain).Cochee = true;
            r.Creations.Single(c => c.Code == CreationImport.CodeConstruction).Cochee = true;
            Assert.True(Ligne(r, "c-522").Retenir);
        });

        Assert.True(await b.Importer());

        var construction = Assert.Single(b.Lmnp.Biens).Immobilisations[1];
        Assert.Equal(50, construction.DeductionDuree.DureeProposee);
        Assert.StartsWith(PhraseProposition, construction.DeductionDuree.Message, StringComparison.Ordinal);
        Assert.True(construction.DeductionDuree.AfficherHorsZone);
        Assert.True(construction.DeductionDuree.AVerifier);
    }

    [Fact]
    public async Task Une_construction_creee_dont_la_dotation_est_refusee_garde_la_phrase_du_cas()
    {
        var liasse = new LiasseFictive();
        liasse.C[520] = "0";
        var b = new BancImportBilanLmnp();
        b.Preparer(liasse.Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.NomNouveau = "Studio du port";
            r.Choix.Confirme = true;
            r.Creations.Single(c => c.Code == CreationImport.CodeTerrain).Cochee = true;
            r.Creations.Single(c => c.Code == CreationImport.CodeConstruction).Cochee = true;
        });

        Assert.True(await b.Importer());

        var construction = Assert.Single(b.Lmnp.Biens).Immobilisations[1];
        Assert.Equal(RefusB, construction.DeductionDuree.Message);
    }

    // --- 7. Bilan d'un cabinet : mêmes phrases avec ses rubriques ; la date reste exigée (le bilan ne donne pas l'amortissement du début d'exercice) ---------------

    [Fact]
    public async Task Apres_l_import_d_un_bilan_la_zone_propose_la_duree_avec_les_rubriques_du_bilan()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp);
        b.Preparer(new BilanCabinetFictif().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var zone = Immo(bien, NatureImmobilisation.Construction).DeductionDuree;
        Assert.Equal(50, zone.DureeProposee);
        Assert.StartsWith("Durée proposée : 50 ans, valeur brute des constructions divisée par la dotation de l'exercice (rubriques « Constructions » et « Dotations aux amortissements » du bilan). À confirmer auprès de votre comptable.", zone.Message, StringComparison.Ordinal);
        Assert.True(zone.AfficherHorsZone);
        Assert.Equal(Marque, zone.LibelleAVerifier);
        Assert.DoesNotContain("lignes 430 et 522", zone.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_bilan_sans_date_de_mise_en_service_garde_la_phrase_de_refus_du_bilan_sous_le_champ_duree()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, "");
        b.Preparer(new BilanCabinetFictif().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var zone = Immo(bien, NatureImmobilisation.Construction).DeductionDuree;
        Assert.Null(zone.DureeProposee);
        Assert.Equal(PhraseBilanSansDate, zone.Message);
        Assert.True(zone.AfficherHorsZone);

        // Saisir la date ne rend pas la dotation disponible (la ligne a été refusée à l'ouverture de la relecture) : la phrase reste vraie, il faut importer de nouveau.
        bien.Immobilisations.First(i => i.Nature == NatureImmobilisation.Construction).MiseEnService.Texte = "01/04/2022";
        Assert.Equal(PhraseBilanSansDate, zone.Message);
    }

    [Fact]
    public async Task Un_bilan_sans_date_et_a_periode_non_civile_garde_la_phrase_de_la_periode_avant_et_apres_la_saisie_de_la_date()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, "");
        b.Preparer(new BilanCabinetFictif { Garde = ("01/04/2025", "31/12/2025") }.Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var construction = Immo(bien, NatureImmobilisation.Construction);
        Assert.StartsWith("Dotation non proposée : la période de l'exercice n'est pas lue ou n'est pas l'exercice civil", construction.DeductionDuree.Message, StringComparison.Ordinal);
        construction.MiseEnService.Texte = "01/04/2022";
        Assert.StartsWith("Dotation non proposée : la période de l'exercice n'est pas lue ou n'est pas l'exercice civil", construction.DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_bilan_sans_date_avec_plusieurs_immobilisations_amortissables_garde_sa_propre_phrase()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, "", mobilier: true);
        b.Preparer(new BilanCabinetFictif().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        Assert.StartsWith("Dotation non proposée : le logement a plusieurs immobilisations amortissables", Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_bilan_dont_la_date_est_posterieure_garde_la_phrase_de_la_date_et_non_celle_de_la_saisie_a_faire()
    {
        var b = new BancImportBilanLmnp();
        var bien = Studio(b.Lmnp, "02/01/2025");
        b.Preparer(new BilanCabinetFictif().Pdf(), Confirmer);

        Assert.True(await b.Importer());

        var message = Immo(bien, NatureImmobilisation.Construction).DeductionDuree.Message;
        Assert.Contains("postérieure au 01/01/2025", message, StringComparison.Ordinal);
        Assert.NotEqual(PhraseBilanSansDate, message);
    }

    [Fact]
    public void Les_reserves_de_la_proposition_tiennent_en_moins_de_300_caracteres_et_gardent_leurs_trois_reserves()
    {
        foreach (var reserve in new[] { TextesImportLmnp.ReserveDureeLiasse, TextesImportLmnp.ReserveDureeBilan })
        {
            Assert.True(reserve.Length < 300, reserve.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.Contains("composants", reserve, StringComparison.Ordinal);
            Assert.Contains("douze mois", reserve, StringComparison.Ordinal);
        }

        Assert.Contains("réévaluation", TextesImportLmnp.ReserveDureeLiasse, StringComparison.Ordinal);
        Assert.Contains("2033-A", TextesImportLmnp.ReserveDureeLiasse, StringComparison.Ordinal);
    }
}

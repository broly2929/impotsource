using System.ComponentModel;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Phrase de bilan de la relecture (J54, étape 4 ; D73 partie 4) : près de « Appliquer », une phrase dit combien de valeurs seront reprises, combien ne le seront pas et quelles cases « Créer … » non cochées
/// en retiennent. Texte fixe, sans montant ; nulle quand « Appliquer » est inactif (la phrase de blocage parle alors). PDF fictifs en mémoire.
/// </summary>
public class PhraseBilanRelectureTests
{
    private const string DeuxCases = "Cases « Créer le terrain » et « Créer la construction » non cochées (ci-dessus) : cochez-les pour reprendre les valeurs qui en dépendent.";

    private static CreationImport Terrain(RelectureImport r) => r.Creations.Single(c => c.Code == CreationImport.CodeTerrain);

    private static CreationImport Construction(RelectureImport r) => r.Creations.Single(c => c.Code == CreationImport.CodeConstruction);

    private static void ChoisirNouveau(RelectureImport r)
    {
        r.Choix!.Selection = r.Choix.Options.Single();
        r.Choix.NomNouveau = "Studio du port";
        r.Choix.Confirme = true;
    }

    // --- Textes (unitaires) ------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(12, 0, true, "À « Appliquer », 12 valeurs seront reprises.")]
    [InlineData(1, 0, true, "À « Appliquer », 1 valeur sera reprise.")]
    [InlineData(12, 4, true, "À « Appliquer », 12 valeurs seront reprises ; 4 ne le seront pas (lignes décochées, non trouvées ou non applicables à ce logement : voir la colonne « Remarque »).")]
    [InlineData(12, 1, true, "À « Appliquer », 12 valeurs seront reprises ; 1 ne le sera pas (lignes décochées, non trouvées ou non applicables à ce logement : voir la colonne « Remarque »).")]
    [InlineData(12, 4, false, "À « Appliquer », 12 valeurs seront reprises ; 4 ne le seront pas (lignes décochées ou non trouvées : voir la colonne « Remarque »).")]
    [InlineData(1, 1, false, "À « Appliquer », 1 valeur sera reprise ; 1 ne le sera pas (lignes décochées ou non trouvées : voir la colonne « Remarque »).")]
    public void Le_singulier_et_le_pluriel_sont_accordes_et_la_forme_depend_du_choix_du_logement(int n, int k, bool choix, string attendu)
    {
        Assert.Equal(attendu, TextesRelecture.PhraseBilan(n, k, choix, []));
    }

    [Fact]
    public void Les_cases_en_attente_sont_nommees_au_pluriel_ou_au_singulier()
    {
        Assert.Equal(
            "À « Appliquer », 12 valeurs seront reprises ; 4 ne le seront pas. " + DeuxCases,
            TextesRelecture.PhraseBilan(12, 4, true, ["Créer le terrain", "Créer la construction"]));
        Assert.Equal(
            "À « Appliquer », 12 valeurs seront reprises ; 4 ne le seront pas. Case « Créer la construction » non cochée (ci-dessus) : cochez-la pour reprendre les valeurs qui en dépendent.",
            TextesRelecture.PhraseBilan(12, 4, true, ["Créer la construction"]));
    }

    // --- Relecture de la liasse ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Avec_deux_cases_en_attente_la_phrase_les_nomme_et_annonce_les_valeurs_non_ecrites()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.True(r.PeutAppliquer);
        Assert.True(r.APhraseBilan);
        Assert.NotNull(r.PhraseBilan);
        Assert.StartsWith("À « Appliquer », " + r.NombreRetenues + " valeur", r.PhraseBilan, StringComparison.Ordinal);
        Assert.Contains(" ne le seront pas. " + DeuxCases, r.PhraseBilan, StringComparison.Ordinal);
        Assert.DoesNotContain("€", r.PhraseBilan, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cocher_les_deux_cases_retire_la_partie_cases_et_augmente_le_nombre_de_valeurs()
    {
        var b = new BancImportBilanLmnp();
        var avant = 0;
        string? apres = null;
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            avant = r.NombreRetenues;
            Terrain(r).Cochee = true;
            Construction(r).Cochee = true;
            apres = r.PhraseBilan;
        }, appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.True(r.NombreRetenues > avant);
        Assert.NotNull(apres);
        Assert.DoesNotContain("Case", apres, StringComparison.Ordinal);
        Assert.StartsWith("À « Appliquer », " + r.NombreRetenues + " valeurs seront reprises", apres, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Quand_le_terrain_n_est_pas_propose_seule_la_construction_est_nommee_au_singulier()
    {
        var b = new BancImportBilanLmnp();
        var liasse = new LiasseFictive();
        liasse.C[420] = "0";
        b.Preparer(liasse.Pdf(), r => ChoisirNouveau(r), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.False(Terrain(r).Proposee);
        Assert.NotNull(r.PhraseBilan);
        Assert.Contains("Case « Créer la construction » non cochée (ci-dessus) : cochez-la pour reprendre les valeurs qui en dépendent.", r.PhraseBilan, StringComparison.Ordinal);
        Assert.DoesNotContain("Créer le terrain", r.PhraseBilan, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_ligne_retenue_la_phrase_de_bilan_est_nulle_et_la_phrase_de_blocage_est_inchangee()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.NomNouveau = "Studio du port";
        }, appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.False(r.PeutAppliquer);
        Assert.Null(r.PhraseBilan);
        Assert.False(r.APhraseBilan);
        Assert.Equal("Case « Cette liasse ne concerne que ce logement » non cochée : cochez-la pour pouvoir importer.", r.PhraseBlocage);
    }

    [Fact]
    public async Task Cocher_une_ligne_et_une_case_signale_le_changement_de_la_phrase_de_bilan()
    {
        var b = new BancImportBilanLmnp();
        var signaux = new List<string?>();
        string? apresLigne = null;
        string? avantLigne = null;
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            r.PropertyChanged += (_, e) => signaux.Add(e.PropertyName);
            avantLigne = r.PhraseBilan;
            Ligne(r, "c-570").Retenir = false;
            apresLigne = r.PhraseBilan;
            Assert.Contains(nameof(RelectureImport.PhraseBilan), signaux);
            signaux.Clear();
            Terrain(r).Cochee = true;
            Assert.Contains(nameof(RelectureImport.PhraseBilan), signaux);
            Assert.Contains(nameof(RelectureImport.APhraseBilan), signaux);
        }, appliquer: false);

        await b.Importer();

        Assert.NotEqual(avantLigne, apresLigne);
    }

    // --- Relecture sans choix de logement ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_relecture_d_un_avis_d_impot_donne_la_forme_generique_sans_case_ni_logement()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf(), appliquer: false);

        await b.Importer();

        var r = b.Relecture;
        Assert.True(r.PeutAppliquer);
        Assert.NotNull(r.PhraseBilan);
        Assert.StartsWith("À « Appliquer », ", r.PhraseBilan, StringComparison.Ordinal);
        Assert.DoesNotContain("Créer", r.PhraseBilan, StringComparison.Ordinal);
        Assert.DoesNotContain("logement", r.PhraseBilan, StringComparison.Ordinal);
        Assert.DoesNotContain("€", r.PhraseBilan, StringComparison.Ordinal);
    }

    // --- Comptes écrits en dur (aucune formule du code recopiée) -----------------------------------------------------------------------------------

    [Fact]
    public async Task Liasse_fictive_sur_un_nouveau_logement_donne_1_valeur_reprise_et_3_non_reprises_puis_4_et_0_apres_les_deux_cases()
    {
        // LiasseFictive (foyer fictif G4), lignes de valeur : 420 terrain (18 000), 430 construction (72 000), 522 dotation (1 440), 570 cumul (3 960). Comptées à la main : sur un nouveau logement, seul le cumul 570
        // est cochable d'emblée (n = 1) ; terrain, construction et dotation ne le sont pas (k = 3). Une fois les deux cases cochées, 420 et 430 sont cochées, la dotation 522 est cochée d'office depuis J55 (D74 partie 2) : n = 4, k = 0.
        var b = new BancImportBilanLmnp();
        string? avant = null;
        string? apres = null;
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            avant = r.PhraseBilan;
            Terrain(r).Cochee = true;
            Construction(r).Cochee = true;
            apres = r.PhraseBilan;
        }, appliquer: false);

        await b.Importer();

        Assert.Equal(
            "À « Appliquer », 1 valeur sera reprise ; 3 ne le seront pas. " + DeuxCases,
            avant);
        Assert.Equal(
            "À « Appliquer », 4 valeurs seront reprises.",
            apres);
    }

    [Fact]
    public async Task Avis_d_impot_fictif_2024_donne_12_valeurs_reprises_et_aucune_non_reprise()
    {
        // Avis2024 fictif : dix déficits (2015 à 2024) et deux plafonds (déclarant 1 et 2) = 12 lignes de valeur, toutes cochées d'emblée (compté dans le banc : 10 déficits + 2 plafonds) : n = 12, k = 0.
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(ImportAvisImpotRevenuBanc.Avis2024().Pdf(), appliquer: false);

        await b.Importer();

        Assert.Equal("À « Appliquer », 12 valeurs seront reprises.", b.Relecture.PhraseBilan);
    }
}

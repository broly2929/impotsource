using ImpotSource.Core;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Import.Lecture;
using static ImpotSource.Presentation.Tests.Import.Relecture.BancImportBilanLmnp;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Création du logement depuis l'import (J40, étape 2, D59) : sans logement dans le module, la relecture propose « Nouveau logement » avec une zone de saisie du nom (jamais tiré du PDF) ; le logement n'est créé qu'au clic
/// sur « Appliquer », avec la fabrique du bouton « Ajouter un bien » ; aucune immobilisation n'est jamais créée ; seul le cumul de la liasse est applicable à un nouveau logement.
/// </summary>
public class CreationLogementImportTests
{
    private const string PhraseNom = "Saisissez le nom du nouveau logement.";

    private const string MotifTerrainAbsent = "Aucune immobilisation de nature « Terrain (non amorti) » dans ce nouveau logement.";

    private const string MotifConstructionAbsente = "Aucune immobilisation de nature « Construction » dans ce nouveau logement.";

    private const string PhraseSansLigne =
        "Rien de ce document ne peut être repris dans un nouveau logement : aucun logement n'est créé. Créez le logement dans l'onglet Logements avec ses immobilisations, puis relancez l'import, ou saisissez les montants à la main.";

    private static void ChoisirNouveau(RelectureImport r, string nom = "Studio du port")
    {
        r.Choix!.Selection = r.Choix.Options.Single();
        r.Choix.NomNouveau = nom;
        r.Choix.Confirme = true;
    }

    // --- Plus de message avant le sélecteur ------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_logement_le_clic_ouvre_le_selecteur_de_PDF_sans_message_prealable()
    {
        var b = new BancImportBilanLmnp();
        b.Dialogues.FichiersPdf.Enqueue(null);

        Assert.False(await b.Lmnp.ImporterLiasseAsync());

        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Equal(["pdf"], b.Dialogues.Journal);
        Assert.Empty(b.Lmnp.Biens);
    }

    // --- Le choix du logement ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_logement_le_choix_propose_seulement_Nouveau_logement_avec_une_zone_de_nom_et_rien_n_est_cree()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        Assert.False(await b.Importer());

        var choix = b.Relecture.Choix!;
        Assert.Equal("Nouveau logement", Assert.Single(choix.Options).Libelle);
        Assert.True(choix.NouveauChoisi);
        Assert.Equal("Nom du nouveau logement", choix.LibelleNom);
        Assert.Equal(string.Empty, choix.NomNouveau);
        Assert.False(choix.Confirme);
        Assert.Empty(b.Lmnp.Biens);
    }

    [Fact]
    public async Task Avec_un_logement_la_zone_de_nom_n_existe_pas_et_Nouveau_logement_n_est_pas_propose()
    {
        var b = new BancImportBilanLmnp();
        Studio(b.Lmnp);
        b.Preparer(new LiasseFictive().Pdf(), appliquer: false);

        await b.Importer();

        var choix = b.Relecture.Choix!;
        Assert.Equal("1 — Studio rue des Acacias", Assert.Single(choix.Options).Libelle);
        Assert.False(choix.NouveauChoisi);
    }

    [Fact]
    public async Task Le_nom_vide_ou_blanc_bloque_Appliquer_avec_la_phrase_du_nom()
    {
        var b = new BancImportBilanLmnp();
        var notifications = new List<string?>();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.Confirme = true;
            Assert.Equal(PhraseNom, r.PhraseBlocage);
            Assert.False(r.PeutAppliquer);
            r.Choix.NomNouveau = "   ";
            Assert.Equal(PhraseNom, r.PhraseBlocage);
            Assert.False(r.PeutAppliquer);
            ((System.ComponentModel.INotifyPropertyChanged)r).PropertyChanged += (_, e) => notifications.Add(e.PropertyName);
            r.Choix.NomNouveau = "Studio du port";
            Assert.Null(r.PhraseBlocage);
            Assert.True(r.PeutAppliquer);
        }, appliquer: false);

        await b.Importer();

        Assert.Contains(nameof(RelectureImport.PhraseBlocage), notifications);
        Assert.Contains(nameof(RelectureImport.PeutAppliquer), notifications);
    }

    [Fact]
    public async Task La_confirmation_reste_exigee_pour_un_nouveau_logement_meme_nomme()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            r.Choix!.Selection = r.Choix.Options.Single();
            r.Choix.NomNouveau = "Studio du port";
            Assert.Equal("Case « Cette liasse ne concerne que ce logement » non cochée : cochez-la pour pouvoir importer.", r.PhraseBlocage);
            Assert.False(r.PeutAppliquer);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Un_nom_que_la_saisie_refuserait_bloque_Appliquer_avec_le_message_du_champ()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r, new string('x', 500));
            Assert.False(r.PeutAppliquer);
            Assert.StartsWith("Texte trop long", r.PhraseBlocage, StringComparison.Ordinal);
        }, appliquer: false);

        await b.Importer();

        Assert.Empty(b.Lmnp.Biens);
    }

    // --- Lignes applicables à un nouveau logement ---------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Pour_un_nouveau_logement_seul_le_cumul_de_la_liasse_est_applicable_les_autres_lignes_disent_quoi_faire()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Assert.True(Ligne(r, "c-570").PeutRetenir);
            Assert.True(Ligne(r, "c-570").Retenir);
            foreach (var code in new[] { "c-420", "c-430", "c-522" })
            {
                Assert.False(Ligne(r, code).PeutRetenir, code);
                Assert.StartsWith(code == "c-420" ? MotifTerrainAbsent : MotifConstructionAbsente, Ligne(r, code).Erreur, StringComparison.Ordinal);
            }

            Assert.Equal(1, r.NombreRetenues);
        }, appliquer: false);

        await b.Importer();
    }

    [Fact]
    public async Task Un_bilan_de_cabinet_seul_n_a_aucune_ligne_applicable_a_un_nouveau_logement_Appliquer_reste_gris_et_rien_n_est_cree()
    {
        var b = new BancImportBilanLmnp();
        var avant = b.Serialise();
        b.Preparer(new BilanCabinetFictif().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Assert.Equal("Logement concerné par le bilan", r.Choix!.Titre);
            Assert.Equal(0, r.NombreRetenues);
            Assert.False(r.PeutAppliquer);
            Assert.Equal(PhraseSansLigne, r.PhraseBlocage);
            Assert.All(new[] { "terrains-brut", "constructions-brut", "dotations-amortissements" }, p =>
            {
                Assert.False(Ligne(r, p).PeutRetenir, p);
                Assert.Equal(p == "terrains-brut" ? MotifTerrainAbsent : MotifConstructionAbsente, Ligne(r, p).Erreur);
            });
        }, appliquer: false);

        Assert.False(await b.Importer());

        Assert.Empty(b.Lmnp.Biens);
        Assert.Equal(avant, b.Serialise());
        Assert.False(b.Document.Modifie);
    }

    // --- Création au clic sur Appliquer ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_logement_n_est_cree_qu_au_clic_sur_Appliquer_et_Annuler_ne_cree_rien()
    {
        var b = new BancImportBilanLmnp();
        var avant = b.Serialise();
        var modifie = b.Document.Modifie;
        var biensPendantLaRelecture = -1;
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            biensPendantLaRelecture = b.Lmnp.Biens.Count;
        }, appliquer: false);

        Assert.False(await b.Importer());

        Assert.Equal(0, biensPendantLaRelecture);
        Assert.Empty(b.Lmnp.Biens);
        Assert.Equal(avant, b.Serialise());
        Assert.Equal(modifie, b.Document.Modifie);
    }

    [Fact]
    public async Task Appliquer_cree_le_logement_nomme_par_l_utilisateur_avec_le_cumul_marque_et_sans_aucune_immobilisation()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r, "  Studio du port  "));

        Assert.True(await b.Importer());

        var bien = Assert.Single(b.Lmnp.Biens);
        Assert.Equal("Studio du port", bien.Libelle.Texte);
        Assert.Equal("3960", bien.CumulComptable.Texte);
        Assert.Equal("importé, à vérifier", bien.CumulComptable.LibelleAVerifier);
        Assert.Empty(bien.Immobilisations);
        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Le_logement_cree_par_l_import_est_identique_a_celui_du_bouton_Ajouter_un_bien_et_au_meme_nom_et_cumul_saisis_a_la_main()
    {
        var importe = new BancImportBilanLmnp();
        importe.Preparer(new LiasseFictive().Pdf(), r => ChoisirNouveau(r));
        Assert.True(await importe.Importer());

        var main = new BancImportBilanLmnp();
        var bien = main.Lmnp.AjouterBien();
        bien.Libelle.Texte = "Studio du port";
        bien.CumulComptable.Texte = "3960";

        Assert.Equal(main.Serialise(), importe.Serialise());
        var cree = importe.Lmnp.Biens.Single();
        Assert.Equal(bien.TitulaireCode, cree.TitulaireCode);
        Assert.Equal(bien.NonLoueSurExercice, cree.NonLoueSurExercice);
    }

    [Fact]
    public async Task Le_nom_du_logement_n_est_jamais_tire_du_PDF()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            Assert.Equal(string.Empty, r.Choix!.NomNouveau);
            ChoisirNouveau(r, "Mon nom");
        });

        Assert.True(await b.Importer());

        Assert.Equal("Mon nom", Assert.Single(b.Lmnp.Biens).Libelle.Texte);
    }

    [Fact]
    public async Task Sans_ligne_ecrite_aucun_logement_n_est_cree()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r);
            Ligne(r, "c-570").Retenir = false;
            Assert.False(r.PeutAppliquer);
        });

        Assert.False(await b.Importer());

        Assert.Empty(b.Lmnp.Biens);
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Changer_le_nom_apres_la_confirmation_ne_retire_pas_la_confirmation()
    {
        var b = new BancImportBilanLmnp();
        b.Preparer(new LiasseFictive().Pdf(), r =>
        {
            ChoisirNouveau(r, "A");
            r.Choix!.NomNouveau = "B";
            Assert.True(r.Choix!.Confirme);
            Assert.True(r.PeutAppliquer);
        });

        Assert.True(await b.Importer());

        Assert.Equal("B", Assert.Single(b.Lmnp.Biens).Libelle.Texte);
    }
}

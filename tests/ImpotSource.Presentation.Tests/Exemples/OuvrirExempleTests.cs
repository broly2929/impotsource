using System.ComponentModel;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Tests.Exemples;

/// <summary>Ouverture d'un exemple fictif (J33, D50) : confirmation avant d'abandonner une saisie modifiée, état du document (chemin, protection, nom, titre), « Enregistrer » par « Enregistrer sous », module actif de la coquille.</summary>
public class OuvrirExempleTests
{
    private const string Salarie = "couple-salarie-deux-enfants";
    private const string Titre = "Couple salarié, deux enfants";
    private static readonly string NomAffiche = "Exemple fictif : " + Titre;

    private static (string[] Textes, string? Chemin, string Nom, string Titre, ModeProtection? Mode, bool Modifie, bool EstExemple, IModule Module) Instantane(BancExemples b) =>
        (b.Textes(), b.Document.CheminCourant, b.Document.Nom, b.Coquille.TitreFenetre, b.Document.Mode, b.Document.Modifie, b.Document.EstExemple, b.Coquille.ModuleActif);

    // --- (c) confirmation -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Une_saisie_modifiee_demande_confirmation_et_un_refus_ne_change_rien()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        Outils.Remplir(banc.Coquille.Ir, ("1AJ", "12345"));
        Assert.True(banc.Document.Modifie);
        var avant = Instantane(banc);
        banc.Dialogues.Journal.Clear();
        banc.Dialogues.Confirmations.Enqueue(false);

        Assert.False(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Equal(["confirmer"], banc.Dialogues.Journal);
        var apres = Instantane(banc);
        Assert.Equal(avant.Textes, apres.Textes);
        Assert.Equal(avant.Chemin, apres.Chemin);
        Assert.Equal(avant.Nom, apres.Nom);
        Assert.Equal(avant.Titre, apres.Titre);
        Assert.Equal(avant.Mode, apres.Mode);
        Assert.Equal(avant.Modifie, apres.Modifie);
        Assert.Equal(avant.EstExemple, apres.EstExemple);
        Assert.Same(avant.Module, apres.Module);
        Assert.Equal(BancExemples.CheminOuvert, banc.Document.CheminCourant);
        Assert.Equal(ModeProtection.CompteWindows, banc.Document.Mode);
        Assert.False(banc.Document.EstExemple);
        Assert.Empty(banc.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Une_confirmation_acceptee_remplace_la_saisie_une_seule_fois()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        Outils.Remplir(banc.Coquille.Ir, ("1AJ", "12345"));
        banc.Dialogues.Journal.Clear();
        banc.Dialogues.Confirmations.Enqueue(true);

        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Equal(["confirmer"], banc.Dialogues.Journal);
        Assert.True(banc.Document.EstExemple);
        Assert.NotEqual("12345", banc.Coquille.Ir.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Une_saisie_non_modifiee_ne_demande_aucune_confirmation()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        banc.Dialogues.Journal.Clear();

        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Empty(banc.Dialogues.Journal);
        Assert.True(banc.Document.EstExemple);
    }

    // --- Etat du document après l'ouverture ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task L_ouverture_efface_le_chemin_et_la_protection_et_remet_modifie_a_faux()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        Assert.NotNull(banc.Document.CheminCourant);
        Assert.NotNull(banc.Document.Mode);

        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Null(banc.Document.CheminCourant);
        Assert.Null(banc.Document.Mode);
        Assert.False(banc.Document.Modifie);
        Assert.True(banc.Document.EstExemple);
        Assert.Null(banc.Document.DerniereErreur);
    }

    [Fact]
    public async Task L_ouverture_notifie_l_exemple_le_nom_le_chemin_et_la_protection()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        var notifies = new List<string?>();
        ((INotifyPropertyChanged)banc.Document).PropertyChanged += (_, e) => notifies.Add(e.PropertyName);

        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Contains(nameof(DocumentFoyer.EstExemple), notifies);
        Assert.Contains(nameof(DocumentFoyer.Nom), notifies);
        Assert.Contains(nameof(DocumentFoyer.CheminCourant), notifies);
        Assert.Contains(nameof(DocumentFoyer.Mode), notifies);
    }

    [Theory]
    [InlineData("couple-salarie-deux-enfants", "ir")]
    [InlineData("proprietaire-plus-de-75-ans", "taxe-fonciere")]
    [InlineData("studio-meuble-premiere-annee", "lmnp")]
    [InlineData("salarie-location-meublee-micro", "lmnp")]
    [InlineData("couple-emploi-domicile-dons", "ir")]
    [InlineData("bilan-comptable-seul", "lmnp")]
    public void La_coquille_active_le_module_d_ouverture_sur_son_parcours_par_questions(string identifiant, string module)
    {
        var banc = new BancExemples();
        // Autre module actif et vue experte partout : l'ouverture ramène le module d'ouverture, en parcours par questions.
        var ir = (ModuleIr)banc.Coquille.Modules[0];
        var lmnp = (ModuleLmnp)banc.Coquille.Modules[1];
        var tf = (ModuleTaxeFonciere)banc.Coquille.Modules[2];
        ir.BasculerVersVueExperte();
        lmnp.BasculerVersVueExperte();
        tf.BasculerVersVueExperte();
        banc.Coquille.ModuleActif = identifiant == "proprietaire-plus-de-75-ans" ? lmnp : tf;

        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(identifiant)));

        Assert.Equal(module, banc.Coquille.ModuleActif.Identifiant);
        Assert.True(banc.Coquille.ModuleActif switch { ModuleIr m => m.VueParcoursActive, ModuleLmnp m => m.VueParcoursActive, ModuleTaxeFonciere m => m.VueParcoursActive, _ => false });
    }

    [Fact]
    public void Un_refus_de_confirmation_ne_change_pas_le_module_actif()
    {
        var banc = new BancExemples();
        banc.Coquille.ModuleActif = banc.Coquille.Modules[2];
        Outils.Remplir(banc.Coquille.Ir, ("1AJ", "1"));
        banc.Dialogues.Confirmations.Enqueue(false);

        Assert.False(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Equal("taxe-fonciere", banc.Coquille.ModuleActif.Identifiant);
    }

    // --- (d) Enregistrer, Enregistrer sous, Ouvrir -----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Enregistrer_un_exemple_demande_un_nouveau_nom_propose_par_defaut_et_n_ecrit_jamais_sur_le_fichier_precedent()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        var precedent = banc.Stockage.Fichiers[BancExemples.CheminOuvert].ToArray();
        var ecrituresAvant = banc.Stockage.Ecritures;
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        banc.Dialogues.Journal.Clear();
        banc.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Documents/mon-foyer.impotsource");
        banc.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));

        Assert.True(await banc.Document.EnregistrerAsync(), banc.Document.DerniereErreur?.Message);

        Assert.Equal(["enregistrer", "protection"], banc.Dialogues.Journal);
        Assert.Equal("foyer.impotsource", banc.Dialogues.NomSuggere);
        Assert.Equal(precedent, banc.Stockage.Fichiers[BancExemples.CheminOuvert]);
        Assert.Equal(ecrituresAvant + 1, banc.Stockage.Ecritures);
        Assert.True(banc.Stockage.Fichiers.ContainsKey("/memoire/Documents/mon-foyer.impotsource"));
        Assert.False(banc.Document.EstExemple);
        Assert.Equal("/memoire/Documents/mon-foyer.impotsource", banc.Document.CheminCourant);
        Assert.Equal("mon-foyer.impotsource", banc.Document.Nom);
    }

    [Fact]
    public async Task Annuler_l_enregistrement_d_un_exemple_ne_l_ecrit_nulle_part_et_il_reste_un_exemple()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        var ecrituresAvant = banc.Stockage.Ecritures;
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        banc.Dialogues.FichiersAEnregistrer.Enqueue(null);

        Assert.False(await banc.Document.EnregistrerAsync());

        Assert.Equal(ecrituresAvant, banc.Stockage.Ecritures);
        Assert.True(banc.Document.EstExemple);
        Assert.Null(banc.Document.CheminCourant);
        Assert.Equal(NomAffiche, banc.Document.Nom);
    }

    [Fact]
    public async Task Enregistrer_sous_reussi_met_fin_a_l_exemple()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        banc.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Documents/autre.impotsource");
        banc.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));

        Assert.True(await banc.Document.EnregistrerSousAsync(), banc.Document.DerniereErreur?.Message);

        Assert.False(banc.Document.EstExemple);
        Assert.Equal("autre.impotsource", banc.Document.Nom);
        Assert.StartsWith("autre.impotsource — ", banc.Coquille.TitreFenetre, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_enregistrement_en_echec_laisse_l_exemple_en_place()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        banc.Stockage.EcritureEnEchec = true;
        banc.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Documents/autre.impotsource");
        banc.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));

        Assert.False(await banc.Document.EnregistrerSousAsync());

        Assert.True(banc.Document.EstExemple);
        Assert.Equal(NomAffiche, banc.Document.Nom);
    }

    [Fact]
    public async Task Ouvrir_un_fichier_remet_l_indicateur_a_faux()
    {
        var banc = new BancExemples();
        await banc.AvoirUnFichierOuvertAsync();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        banc.Dialogues.FichiersAOuvrir.Enqueue(BancExemples.CheminOuvert);

        Assert.True(await banc.Document.OuvrirAsync(), banc.Document.DerniereErreur?.Message);

        Assert.False(banc.Document.EstExemple);
        Assert.Equal("ancien.impotsource", banc.Document.Nom);
    }

    // --- retouche du reviewer de l'étape 1 : un import PDF réussi fait de l'exemple un foyer qui contient des données importées ------------------------------------

    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";

    private static void PreparerImport(BancExemples banc, bool appliquer)
    {
        banc.Stockage.Fichiers[CheminPdf] = ImpotSource.Presentation.Tests.Import.PdfDeTest.DeclarationStandard();
        banc.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        banc.Dialogues.Revues.Enqueue(appliquer);
    }

    [Fact]
    public async Task Un_import_pdf_reussi_sur_un_exemple_remet_l_indicateur_a_faux_et_retire_le_nom_d_exemple()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));
        Assert.True(banc.Document.EstExemple);
        var notifies = new List<string?>();
        ((INotifyPropertyChanged)banc.Document).PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        PreparerImport(banc, appliquer: true);
        // J54 (D73) : la déclaration complète l'exemple au lieu de le remplacer ; chaque valeur renseignée remplacée est confirmée.
        for (var i = 0; i < 30; i++)
        {
            banc.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        }

        Assert.True(await banc.Document.ImporterDeclarationAsync(), banc.Document.DerniereErreurImport?.Message);

        Assert.False(banc.Document.EstExemple);
        Assert.Contains(nameof(DocumentFoyer.EstExemple), notifies);
        Assert.DoesNotContain("Exemple fictif", banc.Document.Nom, StringComparison.Ordinal);
        Assert.DoesNotContain("Exemple fictif", banc.Coquille.TitreFenetre, StringComparison.Ordinal);
        Assert.Null(banc.Document.CheminCourant);
        Assert.True(banc.Document.Modifie);
    }

    [Fact]
    public async Task Un_import_annule_refuse_ou_en_echec_laisse_l_exemple_en_place()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        // Revue refusée (« Annuler ») : rien ne change.
        PreparerImport(banc, appliquer: false);
        Assert.False(await banc.Document.ImporterDeclarationAsync());
        Assert.True(banc.Document.EstExemple);
        Assert.Equal(NomAffiche, banc.Document.Nom);

        // PDF illisible : échec d'import, rien ne change.
        banc.Stockage.Fichiers[CheminPdf] = [1, 2, 3];
        banc.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        Assert.False(await banc.Document.ImporterDeclarationAsync());
        Assert.True(banc.Document.EstExemple);
        Assert.Equal(NomAffiche, banc.Document.Nom);
    }

    // --- (e) nom et titre ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_nom_et_le_titre_affichent_exemple_fictif_pendant_toute_la_duree_meme_apres_une_modification()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple(Salarie)));

        Assert.Equal(NomAffiche, banc.Document.Nom);
        Assert.StartsWith(NomAffiche + " — ", banc.Coquille.TitreFenetre, StringComparison.Ordinal);

        Outils.Remplir(banc.Coquille.Ir, ("1AJ", "40000"));

        Assert.True(banc.Document.Modifie);
        Assert.True(banc.Document.EstExemple);
        Assert.Equal(NomAffiche, banc.Document.Nom);
        Assert.StartsWith(NomAffiche + "* — ", banc.Coquille.TitreFenetre, StringComparison.Ordinal);
    }
}

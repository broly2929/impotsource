using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Test de capture (J54, constat de recette 0.50.0) puis comportement du bouton unique (D73). Constat : le PDF de la déclaration de revenus, importé par le seul bouton d'import du module Impôt sur le revenu, était refusé par
/// l'adaptateur de l'avis (« Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu. ») parce que la coquille ne passait que les descripteurs d'avis à <c>DocumentFoyer.ImporterDocumentAsync</c>, alors que la
/// déclaration n'était lue que par le menu Fichier. Comportement attendu : le bouton « Importer une déclaration ou un avis d'impôt (PDF)… » (<see cref="ModuleIr.ImporterAvisAsync"/>) reconnaît le document ; une déclaration ouvre
/// la revue de la déclaration, puis « Appliquer » COMPLÈTE le foyer (D53) ; le menu Fichier suit le même chemin. PDF fictifs versionnés (D32).
/// </summary>
public class ImportDeclarationParLeModuleIrTests
{
    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";

    private static byte[] Fixture(string nom) =>
        File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", nom));

    [Fact]
    public async Task Le_bouton_du_module_IR_importe_la_declaration_par_sa_revue_et_renseigne_les_cases_sans_message_d_erreur()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var ir = coquille.Modules.OfType<ModuleIr>().Single();
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var document = coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        stockage.Fichiers[CheminPdf] = Fixture("declaration-2025-principale.pdf");
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        dialogues.Revues.Enqueue(true);

        var importe = await ir.ImporterAvisAsync();

        Assert.Empty(dialogues.Erreurs);
        Assert.Null(document.DerniereErreurImport);
        Assert.True(importe);
        var revue = Assert.Single(dialogues.RevuesRecues);
        Assert.Equal(2025, revue.Millesime);
        Assert.Equal("M", vm.Formulaire["Situation"].Texte);
        Assert.Equal("1971", vm.Formulaire["0DA"].Texte);
        Assert.Equal("1968", vm.Formulaire["0DB"].Texte);
        Assert.Equal("2", vm.Formulaire["0CF"].Texte);
        Assert.Equal("12345", vm.Formulaire["1AJ"].Texte);
        Assert.Equal("4567", vm.Formulaire["1BJ"].Texte);
        Assert.True(vm.Formulaire["1AJ"].AVerifier);
        Assert.True(document.Modifie);
    }

    // --- J54 étape 1 : la déclaration importée par le bouton COMPLÈTE le foyer (D53, D73) --------------------------------------------------------------

    private const string CheminFoyer = "/memoire/Documents/foyer.impotsource";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(Vm);
            Ir = Coquille.Modules.OfType<ModuleIr>().Single();
            Lmnp = Coquille.Modules.OfType<ModuleLmnp>().Single();
            Tf = Coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public MainViewModel Vm { get; }

        public Coquille Coquille { get; }

        public ModuleIr Ir { get; }

        public ModuleLmnp Lmnp { get; }

        public ModuleTaxeFonciere Tf { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public Banc Declaration(string fixture)
        {
            Stockage.Fichiers[CheminPdf] = Fixture(fixture);
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Revues.Enqueue(true);
            return this;
        }

        public async Task EnregistrerAsync()
        {
            Dialogues.FichiersAEnregistrer.Enqueue(CheminFoyer);
            Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
            Assert.True(await Document.EnregistrerSousAsync());
        }

        public static string[] CodesDesChamps(Banc b) => [.. b.Vm.Formulaire.Champs.Concat(b.Vm.Formulaire.ChampsVariantes).Select(c => c.Code)];

        public string[] Sections() => [.. Vm.SectionsFichier.Select(s => s.CleSection + "=" + (s.EcrireSection()?.ToJsonString() ?? "vide"))];
    }

    [Fact]
    public async Task La_declaration_complete_le_foyer_sans_toucher_aux_sections_ni_au_chemin_ni_a_la_protection_ni_demander_l_abandon()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("6NS", "100"));
        b.Lmnp.AjouterBien().Libelle.Texte = "Studio fictif";
        b.Tf.Situation.Rfr.Texte = "40000";
        await b.EnregistrerAsync();
        var sectionsAvant = b.Sections();
        Assert.Contains(sectionsAvant, s => !s.EndsWith("=vide", StringComparison.Ordinal));
        b.Declaration("declaration-2025-principale.pdf");
        b.Dialogues.Journal.Clear();

        Assert.True(await b.Ir.ImporterAvisAsync());

        Assert.Equal(["pdf", "revue"], b.Dialogues.Journal);
        Assert.Equal(sectionsAvant, b.Sections());
        Assert.Equal(CheminFoyer, b.Document.CheminCourant);
        Assert.Equal(ModeProtection.CompteWindows, b.Document.Mode);
        Assert.Equal("100", b.Vm.Formulaire["6NS"].Texte);
        Assert.Equal("12345", b.Vm.Formulaire["1AJ"].Texte);
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Un_remplacement_est_confirme_avant_toute_ecriture_et_chaque_refus_laisse_son_champ()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("1AJ", "999"), ("1BJ", "888"));
        b.Declaration("declaration-2025-principale.pdf");
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        // Les confirmations d'abord, les écritures ensuite : pendant la confirmation, aucune case n'est encore écrite.
        b.Dialogues.ActionRemplacement = () => Assert.Equal(string.Empty, b.Vm.Formulaire["0DA"].Texte);

        await b.Ir.ImporterAvisAsync();

        Assert.Equal(2, b.Dialogues.RemplacementsPresentes.Count);
        Assert.Equal(["888", "999"], b.Dialogues.RemplacementsPresentes.Select(r => r.Ancienne).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal("999", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("888", b.Vm.Formulaire["1BJ"].Texte);
        Assert.Equal("1971", b.Vm.Formulaire["0DA"].Texte);
        Assert.DoesNotContain("confirmer", b.Dialogues.Journal);
    }

    [Fact]
    public async Task Un_remplacement_accepte_ecrit_la_valeur_avec_la_marque_a_verifier()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("1AJ", "999"));
        b.Declaration("declaration-2025-principale.pdf");
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);

        Assert.True(await b.Ir.ImporterAvisAsync());

        Assert.Equal("12345", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("à vérifier", b.Vm.Formulaire["1AJ"].LibelleAVerifier);
        Assert.False(b.Vm.Formulaire["0DA"].AVerifier);
    }

    [Fact]
    public async Task Une_declaration_dont_toutes_les_valeurs_sont_deja_celles_du_foyer_ne_leve_pas_l_indicateur_modifie()
    {
        var b = new Banc().Declaration("declaration-2025-principale.pdf");
        Assert.True(await b.Ir.ImporterAvisAsync());
        await b.EnregistrerAsync();
        Assert.False(b.Document.Modifie);
        b.Declaration("declaration-2025-principale.pdf");

        Assert.False(await b.Ir.ImporterAvisAsync());

        Assert.False(b.Document.Modifie);
        Assert.True(b.Document.DernierImportSansChangement);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Une_situation_non_lue_reste_telle_quelle_si_elle_est_renseignee()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("Situation", "V"));
        b.Declaration("declaration-2025-sans-marque.pdf");

        Assert.True(await b.Ir.ImporterAvisAsync());

        Assert.Equal("V", b.Vm.Formulaire["Situation"].Texte);
        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.Equal("12345", b.Vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Une_situation_non_lue_sur_un_foyer_neuf_est_a_saisir()
    {
        var b = new Banc().Declaration("declaration-2025-sans-marque.pdf");

        Assert.True(await b.Ir.ImporterAvisAsync());

        Assert.Equal(string.Empty, b.Vm.Formulaire["Situation"].Texte);
        Assert.Equal("À saisir", b.Vm.Formulaire["Situation"].LibelleAVerifier);
        Assert.Equal(EtatCalcul.Incomplet, b.Vm.Etat);
    }

    [Fact]
    public async Task L_import_de_la_declaration_leve_la_marque_d_exemple()
    {
        var b = new Banc();
        Assert.True(b.Coquille.OuvrirExemple(ImpotSource.Presentation.Exemples.CatalogueExemples.Exemples.First(e => e.IdentifiantModule == ModuleIr.IdentifiantIr)));
        Assert.True(b.Document.EstExemple);
        b.Declaration("declaration-2025-principale.pdf");
        for (var i = 0; i < 30; i++)
        {
            b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        }

        Assert.True(await b.Ir.ImporterAvisAsync());

        Assert.False(b.Document.EstExemple);
    }

    [Fact]
    public async Task Une_declaration_apres_un_avis_n_ajoute_aucun_message_d_import()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());
        Assert.True(await b.Importer());
        Assert.True(b.Ir.AMessageImport);
        b.Stockage.Fichiers[CheminPdf] = Fixture("declaration-2025-principale.pdf");
        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        b.Dialogues.Revues.Enqueue(true);

        Assert.True(await b.Importer());

        Assert.Equal(string.Empty, b.Ir.MessageImport);
        Assert.False(b.Ir.AMessageImport);
        Assert.Single(b.Dialogues.RevuesRecues);
    }

    [Fact]
    public async Task Le_menu_Fichier_suit_le_meme_chemin_que_le_bouton_sans_confirmation_d_abandon_ni_remise_a_zero()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("6NS", "100"));
        b.Lmnp.AjouterBien().Libelle.Texte = "Studio fictif";
        await b.EnregistrerAsync();
        Outils.Remplir(b.Vm, ("6NS", "150"));
        Assert.True(b.Document.Modifie);
        var sectionsAvant = b.Sections();
        b.Declaration("declaration-2025-principale.pdf");
        b.Dialogues.Journal.Clear();

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["pdf", "revue"], b.Dialogues.Journal);
        Assert.Equal(sectionsAvant, b.Sections());
        Assert.Equal(CheminFoyer, b.Document.CheminCourant);
        Assert.Equal("150", b.Vm.Formulaire["6NS"].Texte);
        Assert.Equal("12345", b.Vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Le_menu_Fichier_reconnait_aussi_un_avis_d_impot_et_ouvre_la_relecture_de_l_import()
    {
        var b = new ImportAvisImpotRevenuBanc();
        b.Preparer(new AvisImpotRevenuFictif().Pdf());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Single(b.Dialogues.RelecturesRecues);
        Assert.Empty(b.Dialogues.RevuesRecues);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Un_refus_de_tous_les_remplacements_ne_vide_ni_ne_marque_la_situation_et_ne_leve_pas_modifie()
    {
        var b = new Banc();
        Outils.Remplir(b.Vm, ("1AJ", "999"));
        await b.EnregistrerAsync();
        b.Declaration("declaration-2025-principale.pdf");
        // Une seule ligne appliquée, qui remplace une valeur renseignée ; la situation n'est pas lue.
        b.Document.Analyseur = (_, _) => ResultatAnalyse.Reussi(new ImportDeclaration(2025, false, [new LigneImport("1AJ", "Salaires - déclarant 1", "40000", StatutImport.AVerifier, null)]));
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);

        Assert.False(await b.Ir.ImporterAvisAsync());

        Assert.Equal("999", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("C", b.Vm.Formulaire["Situation"].Texte);
        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Une_ligne_appliquee_dont_le_code_n_est_aucun_champ_est_une_erreur_de_programmation_sans_aucune_ecriture()
    {
        // Choix prudent : jamais d'ignorance silencieuse. Le catalogue de l'analyse et les champs coïncident (contrôlé ci-dessous) ; un code inconnu ferait donc perdre une valeur lue.
        var codes = Banc.CodesDesChamps(new Banc());
        Assert.All(ImpotSource.Presentation.Catalogue.Champs, c => Assert.Contains(c.Code, codes));

        var b = new Banc();
        b.Declaration("declaration-2025-principale.pdf");
        b.Document.Analyseur = (_, _) => ResultatAnalyse.Reussi(new ImportDeclaration(2025, false,
        [
            new LigneImport("1AJ", "Salaires - déclarant 1", "40000", StatutImport.AVerifier, null),
            new LigneImport("ZZZ", "Code inexistant", "1", StatutImport.AVerifier, null),
        ]));

        Assert.False(await b.Ir.ImporterAvisAsync());

        Assert.Equal(MotifImport.AnalyseImpossible, b.Document.DerniereErreurImport!.Motif);
        Assert.Equal(string.Empty, b.Vm.Formulaire["1AJ"].Texte);
        Assert.False(b.Document.Modifie);
    }
}

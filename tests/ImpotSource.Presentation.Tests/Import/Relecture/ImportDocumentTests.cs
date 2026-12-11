using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Orchestration de l'import d'un document décrit par un descripteur (J36 étape 2b, D53) : choix du PDF, lecture hors du thread de l'interface, refus typés, relecture, confirmation des remplacements AVANT
/// l'écriture, écriture des seules lignes retenues dans le module visé, marque « importé, à vérifier », foyer complété (jamais remplacé), fichier du foyer inchangé, aucune copie du PDF.
/// </summary>
public class ImportDocumentTests
{
    private const string CheminPdf = "/memoire/Telechargements/releve.pdf";
    private const string CheminFoyer = "/memoire/Documents/foyer.impotsource";
    private const string Marque = "importé, à vérifier";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(Vm);
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public MainViewModel Vm { get; }

        public Coquille Coquille { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public Banc Preparer(IEnumerable<(double X, double Y, string Texte)>? elements = null, bool appliquer = true) => Preparer(Pdf(elements ?? Elements()), appliquer);

        public Banc Preparer(byte[] pdf, bool appliquer = true)
        {
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Relectures.Enqueue(appliquer);
            return this;
        }

        public Banc Saisir(params (string, string)[] saisie)
        {
            Outils.Remplir(Vm, saisie);
            return this;
        }

        public Task<bool> Importer(params DescripteurDocument[] descripteurs) => Document.ImporterDocumentAsync(descripteurs.Length == 0 ? [Descripteur()] : descripteurs);

        public async Task EnregistrerAsync()
        {
            Dialogues.FichiersAEnregistrer.Enqueue(CheminFoyer);
            Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
            Assert.True(await Document.EnregistrerSousAsync());
            Dialogues.Journal.Clear();
        }

        public string Texte(string code) => Vm.Formulaire[code].Texte;
    }

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    /// <summary>Sortie sérialisée du foyer, comparée caractère pour caractère avant et après un refus ou un Annuler.</summary>
    private static string Serialise(MainViewModel vm) => System.Convert.ToHexString(ContenuFoyer.Serialiser(vm.Formulaire, vm.SectionsFichier));

    private static string[] Marques(MainViewModel vm) => vm.Formulaire.Champs.Where(c => c.AVerifier).Select(c => c.Code).ToArray();

    private static (string[] Textes, string[] Marques, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode, bool Exemple, string Serialise) Instantane(Banc b) =>
        (Textes(b.Vm), Marques(b.Vm), b.Vm.TitreFenetre, b.Document.CheminCourant, b.Document.Modifie, b.Document.Mode, b.Document.EstExemple, Serialise(b.Vm));

    private static void AssertInchange(Banc b, (string[] Textes, string[] Marques, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode, bool Exemple, string Serialise) avant)
    {
        var apres = Instantane(b);
        Assert.Equal(avant.Textes, apres.Textes);
        Assert.Equal(avant.Marques, apres.Marques);
        Assert.Equal(avant.Titre, apres.Titre);
        Assert.Equal(avant.Chemin, apres.Chemin);
        Assert.Equal(avant.Modifie, apres.Modifie);
        Assert.Equal(avant.Mode, apres.Mode);
        Assert.Equal(avant.Exemple, apres.Exemple);
        Assert.Equal(avant.Serialise, apres.Serialise);
    }

    // --- Chaîne complète ---------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_chaine_pdf_lecture_relecture_ecrit_les_lignes_cochees_dans_les_champs_avec_la_marque()
    {
        var b = new Banc().Preparer();

        Assert.True(await b.Importer());

        Assert.Equal("42000", b.Texte("1AJ"));
        Assert.Equal("12000", b.Texte("1AS"));
        Assert.Equal("18500", b.Texte("1BJ"));
        Assert.Equal("72500", b.Texte("2DC"));
        Assert.Equal(string.Empty, b.Texte("1AK"));
        Assert.Equal(new[] { "1AJ", "1AS", "1BJ", "2DC" }.Order().ToArray(), Marques(b.Vm).Order().ToArray());
        Assert.Equal(Marque, RelectureImport.LibelleImporte);
        Assert.All(new[] { "1AJ", "1AS", "1BJ", "2DC" }, c => Assert.Equal(Marque, b.Vm.Formulaire[c].LibelleAVerifier));
        Assert.True(b.Document.Modifie);
        Assert.Null(b.Document.CheminCourant);
        Assert.Null(b.Document.DerniereErreurImport);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Equal(["pdf", "relecture"], b.Dialogues.Journal);
        Assert.Equal("Relevé de démonstration", Assert.Single(b.Dialogues.RelecturesRecues).Titre);
    }

    [Fact]
    public async Task Le_foyer_est_complete_et_non_remplace_les_autres_champs_gardent_leur_valeur()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("6NS", "100"), ("1AK", "800")).Preparer();

        Assert.True(await b.Importer());

        Assert.Equal("1970", b.Texte("0DA"));
        Assert.Equal("100", b.Texte("6NS"));
        Assert.Equal("800", b.Texte("1AK"));
        Assert.Equal("42000", b.Texte("1AJ"));
        Assert.False(b.Vm.Formulaire["6NS"].AVerifier);
    }

    [Fact]
    public async Task Aucune_confirmation_d_abandon_meme_si_le_foyer_est_modifie()
    {
        var b = new Banc().Saisir(("0DA", "1970")).Preparer();
        Assert.True(b.Document.Modifie);

        Assert.True(await b.Importer());

        Assert.DoesNotContain("confirmer", b.Dialogues.Journal);
    }

    [Fact]
    public async Task Seules_les_lignes_cochees_sont_ecrites()
    {
        var b = new Banc().Preparer();
        b.Dialogues.ActionRelecture = r => r.Lignes.Single(l => l.PosteId == "pensions").Retenir = false;

        Assert.True(await b.Importer());

        Assert.Equal(string.Empty, b.Texte("1AS"));
        Assert.False(b.Vm.Formulaire["1AS"].AVerifier);
        Assert.Equal("42000", b.Texte("1AJ"));
    }

    [Fact]
    public async Task La_valeur_modifiee_dans_la_relecture_est_celle_qui_est_ecrite_et_une_ligne_non_trouvee_peut_etre_saisie()
    {
        var b = new Banc().Preparer();
        b.Dialogues.ActionRelecture = r =>
        {
            r.Lignes.Single(l => l.PosteId == "salaires").Valeur = "41 000";
            var frais = r.Lignes.Single(l => l.PosteId == "frais-reels");
            frais.Valeur = "1 500";
            frais.Retenir = true;
        };

        Assert.True(await b.Importer());

        Assert.Equal("41000", b.Texte("1AJ"));
        Assert.Equal("1500", b.Texte("1AK"));
        Assert.True(b.Vm.Formulaire["1AK"].AVerifier);
    }

    // --- Remplacement ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_remplacement_est_confirme_avant_toute_ecriture_puis_ecrit()
    {
        var b = new Banc().Saisir(("1AJ", "30000")).Preparer();
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);
        var vuALaConfirmation = new List<string>();
        b.Dialogues.ActionRemplacement = () => vuALaConfirmation.AddRange([b.Texte("1AJ"), b.Texte("1AS"), b.Texte("2DC")]);

        Assert.True(await b.Importer());

        Assert.Equal(("Salaires — déclarant 1", "30000", "42000"), Assert.Single(b.Dialogues.RemplacementsPresentes));
        Assert.Equal(["30000", string.Empty, string.Empty], vuALaConfirmation);
        Assert.Equal(["pdf", "relecture", "remplacement"], b.Dialogues.Journal);
        Assert.Equal("42000", b.Texte("1AJ"));
        Assert.True(b.Vm.Formulaire["1AJ"].AVerifier);
    }

    [Fact]
    public async Task Un_remplacement_refuse_laisse_ce_champ_intact_sans_marque_et_les_autres_lignes_sont_ecrites()
    {
        var b = new Banc().Saisir(("1AJ", "30000")).Preparer();
        b.Dialogues.ConfirmationsRemplacement.Enqueue(false);

        Assert.True(await b.Importer());

        Assert.Equal("30000", b.Texte("1AJ"));
        Assert.False(b.Vm.Formulaire["1AJ"].AVerifier);
        Assert.Equal("12000", b.Texte("1AS"));
        Assert.True(b.Vm.Formulaire["1AS"].AVerifier);
    }

    [Fact]
    public async Task Une_valeur_identique_a_l_ancienne_ne_demande_aucune_confirmation_et_n_est_pas_ecrite()
    {
        var b = new Banc().Saisir(("1AJ", "42 000")).Preparer();

        Assert.True(await b.Importer());

        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Equal("42 000", b.Texte("1AJ"));
        Assert.False(b.Vm.Formulaire["1AJ"].AVerifier);
        Assert.Equal("12000", b.Texte("1AS"));
    }

    [Fact]
    public async Task Un_champ_vide_est_ecrit_sans_confirmation()
    {
        var b = new Banc().Preparer();

        Assert.True(await b.Importer());

        Assert.Empty(b.Dialogues.RemplacementsPresentes);
        Assert.Equal(["pdf", "relecture"], b.Dialogues.Journal);
    }

    // --- Annuler, rien d'écrit ---------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Annuler_ne_change_rien_ni_foyer_ni_chemin_ni_modifie_ni_marques()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("1AJ", "30000")).Preparer(appliquer: false);
        var avant = Instantane(b);

        Assert.False(await b.Importer());

        AssertInchange(b, avant);
        Assert.Equal(["pdf", "relecture"], b.Dialogues.Journal);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Null(b.Document.DerniereErreurImport);
    }

    [Fact]
    public async Task Annuler_sur_un_foyer_enregistre_laisse_modifie_a_faux()
    {
        var b = new Banc().Saisir(("0DA", "1970"));
        await b.EnregistrerAsync();
        b.Preparer(appliquer: false);
        var avant = Instantane(b);

        Assert.False(await b.Importer());

        Assert.False(b.Document.Modifie);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Tous_les_remplacements_refuses_n_ecrivent_rien_et_ne_levent_pas_modifie()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("1AJ", "1"), ("1AS", "2"), ("1BJ", "3"), ("2DC", "4"), ("Situation", "M"));
        await b.EnregistrerAsync();
        b.Preparer();
        foreach (var _ in Enumerable.Range(0, 4))
        {
            b.Dialogues.ConfirmationsRemplacement.Enqueue(false);
        }

        var avant = Instantane(b);

        Assert.False(await b.Importer());

        Assert.Equal(4, b.Dialogues.RemplacementsPresentes.Count);
        AssertInchange(b, avant);
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Le_chemin_et_la_protection_du_foyer_sont_inchanges_par_l_import()
    {
        var b = new Banc().Saisir(("0DA", "1970"));
        await b.EnregistrerAsync();
        b.Preparer();

        Assert.True(await b.Importer());

        Assert.Equal(CheminFoyer, b.Document.CheminCourant);
        Assert.Equal(ModeProtection.CompteWindows, b.Document.Mode);
        Assert.True(b.Document.Modifie);
        Assert.Equal("foyer.impotsource*", b.Vm.TitreFenetre[..b.Vm.TitreFenetre.IndexOf(' ', StringComparison.Ordinal)]);
    }

    [Fact]
    public async Task Un_exemple_fictif_complete_par_import_n_est_plus_un_exemple()
    {
        var b = new Banc().Preparer();
        Assert.True(b.Document.OuvrirExemple(CatalogueExemples.Exemples[0]));
        Assert.True(b.Document.EstExemple);
        foreach (var _ in Enumerable.Range(0, 4))
        {
            b.Dialogues.ConfirmationsRemplacement.Enqueue(true);   // l'exemple renseigne déjà des cases : chaque remplacement est confirmé
        }

        var avant = b.Vm.TitreFenetre;

        Assert.True(await b.Importer());

        Assert.False(b.Document.EstExemple);
        Assert.NotEqual(avant, b.Vm.TitreFenetre);
        Assert.True(b.Document.Modifie);
    }

    // --- Marque ------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_marque_est_levee_a_la_premiere_modification_du_champ_seulement()
    {
        var b = new Banc().Preparer();
        Assert.True(await b.Importer());

        b.Vm.Formulaire["1AJ"].Texte = "43000";

        Assert.False(b.Vm.Formulaire["1AJ"].AVerifier);
        Assert.Equal(string.Empty, b.Vm.Formulaire["1AJ"].LibelleAVerifier);
        Assert.True(b.Vm.Formulaire["1AS"].AVerifier);
    }

    // --- Refus typés -------------------------------------------------------------------------------------------------------------------------------

    private static IEnumerable<(double X, double Y, string Texte)> SansValeurs() =>
        Elements().Where(e => e.Y >= 772);

    [Theory]
    [InlineData("autre", MotifImport.DocumentNonReconnu)]
    [InlineData("reperes", MotifImport.RepereIdentiteManquant)]
    [InlineData("millesime", MotifImport.MillesimeDifferent)]
    [InlineData("aucune", MotifImport.AucuneValeurReconnue)]
    public async Task Un_document_refuse_affiche_un_message_fixe_et_ne_change_rien(string cas, MotifImport motif)
    {
        IEnumerable<(double X, double Y, string Texte)> elements = cas switch
        {
            "autre" => new List<(double X, double Y, string Texte)> { (40.0, 800.0, "Tout autre document sans rapport"), (40.0, 786.0, "Facture n 1234") },
            "reperes" => Elements(foyer: "Autre foyer"),
            "millesime" => Elements(annee: "Année des revenus : 2024"),
            _ => SansValeurs(),
        };
        var b = new Banc().Saisir(("1AJ", "5")).Preparer(elements);
        var avant = Instantane(b);

        Assert.False(await b.Importer());

        var erreur = Assert.Single(b.Dialogues.Erreurs);
        Assert.Equal(motif, b.Document.DerniereErreurImport!.Motif);
        Assert.DoesNotContain("Facture", erreur, StringComparison.Ordinal);
        Assert.Equal(["pdf", "erreur"], b.Dialogues.Journal);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Un_pdf_aux_chiffres_sans_correspondance_est_refuse_avec_renvoi_a_la_saisie_manuelle_et_sans_rien_changer()
    {
        // Libellés lisibles, chiffres écrits dans une police sans table de correspondance et sans nom de glyphe : aucun montant ne peut être lu, aucun n'est deviné (pas d'OCR, D53).
        var pdf = PdfPoliceSansUnicode.Type0(NomsDeGlyphes.Absents, 52, new PdfPoliceSansUnicode.Element(40, 700, "Salaires et traitements", false), new PdfPoliceSansUnicode.Element(300, 700, "42 000,00", true));
        var b = new Banc().Saisir(("1AJ", "5")).Preparer(pdf);
        var avant = Instantane(b);

        Assert.False(await b.Importer());

        var erreur = Assert.Single(b.Dialogues.Erreurs);
        Assert.Equal(MotifImport.GlyphesIllisibles, b.Document.DerniereErreurImport!.Motif);
        Assert.Contains("saisissez les montants à la main", erreur, StringComparison.Ordinal);
        Assert.DoesNotContain("Salaires", erreur, StringComparison.Ordinal);
        Assert.Equal(["pdf", "erreur"], b.Dialogues.Journal);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Un_pdf_sans_texte_est_refuse_avec_son_message()
    {
        var builder = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
        builder.AddPage(595, 842);
        var b = new Banc().Preparer(builder.Build());

        Assert.False(await b.Importer());

        Assert.Equal(MotifImport.PdfSansTexte, b.Document.DerniereErreurImport!.Motif);
        Assert.Contains("scanné", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sans_descripteur_le_document_est_non_reconnu()
    {
        var b = new Banc().Preparer();

        Assert.False(await b.Document.ImporterDocumentAsync([]));

        Assert.Equal(MotifImport.DocumentNonReconnu, b.Document.DerniereErreurImport!.Motif);
    }

    [Fact]
    public async Task Un_module_sans_cible_d_import_donne_un_refus_a_message_fixe()
    {
        var b = new Banc().Preparer();
        // Depuis J38 les trois modules ont une cible : on retire celle de la taxe foncière pour garder le cas « module sans cible ».
        b.Document.DefinirCiblesImport([b.Coquille.Modules.OfType<ImpotSource.Presentation.Modules.Ir.ModuleIr>().Single()]);

        Assert.False(await b.Importer(Descripteur() with { Module = ModuleCible.TaxeFonciere }));

        Assert.Equal(MotifImport.AnalyseImpossible, b.Document.DerniereErreurImport!.Motif);
        Assert.Contains("module", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Empty(b.Dialogues.RelecturesRecues);
    }

    [Fact]
    public async Task Un_fichier_illisible_est_refuse_par_le_message_du_stockage()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue("/memoire/absent.pdf");

        Assert.False(await b.Importer());

        Assert.Equal(MotifImport.FichierIllisible, b.Document.DerniereErreurImport!.Motif);
    }

    [Fact]
    public async Task Le_choix_du_pdf_annule_ne_fait_rien()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue(null);

        Assert.False(await b.Importer());

        Assert.Equal(["pdf"], b.Dialogues.Journal);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Une_exception_imprevue_donne_un_message_fixe_sans_le_contenu_du_pdf_et_le_foyer_est_inchange()
    {
        var b = new Banc().Saisir(("1AJ", "5")).Preparer();
        b.Document.LecteurDocument = (_, _) => throw new InvalidOperationException("secret 12345 Dupont");
        var avant = Instantane(b);

        Assert.False(await b.Importer());

        var message = Assert.Single(b.Dialogues.Erreurs);
        Assert.DoesNotContain("secret", message, StringComparison.Ordinal);
        Assert.DoesNotContain("12345", message, StringComparison.Ordinal);
        Assert.Equal(MotifImport.AnalyseImpossible, b.Document.DerniereErreurImport!.Motif);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task La_lecture_se_fait_par_l_executeur_hors_du_thread_de_l_interface_pendant_CalculEnCours()
    {
        var b = new Banc().Preparer();
        var executions = 0;
        var calculEnCoursPendant = false;
        b.Document.Executeur = travail =>
        {
            executions++;
            calculEnCoursPendant = b.Document.CalculEnCours;
            travail();
            return Task.CompletedTask;
        };

        Assert.True(await b.Importer());

        Assert.Equal(1, executions);
        Assert.True(calculEnCoursPendant);
        Assert.False(b.Document.CalculEnCours);
    }

    [Fact]
    public async Task Un_calcul_en_cours_refuse_l_import_sans_dialogue()
    {
        var b = new Banc().Preparer();
        var fin = new TaskCompletionSource();
        b.Document.Executeur = _ => fin.Task;
        var premier = b.Importer();

        Assert.True(b.Document.CalculEnCours);
        Assert.False(await b.Importer());
        fin.SetResult();
        await premier;
    }

    // --- Fichier du foyer et aucune copie du PDF ---------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_foyer_complete_par_import_est_serialise_comme_la_meme_saisie_faite_a_la_main()
    {
        var b = new Banc().Saisir(("0DA", "1970")).Preparer();
        Assert.True(await b.Importer());
        var manuel = new Banc().Saisir(("0DA", "1970"), ("1AJ", "42000"), ("1AS", "12000"), ("1BJ", "18500"), ("2DC", "72500"));

        Assert.Equal(
            ContenuFoyer.Serialiser(manuel.Vm.Formulaire, manuel.Vm.SectionsFichier),
            ContenuFoyer.Serialiser(b.Vm.Formulaire, b.Vm.SectionsFichier));
    }

    [Fact]
    public async Task Le_foyer_enregistre_apres_import_se_rouvre_sans_marque_avec_les_memes_valeurs()
    {
        var b = new Banc().Saisir(("0DA", "1970")).Preparer();
        Assert.True(await b.Importer());
        await b.EnregistrerAsync();
        b.Dialogues.FichiersAOuvrir.Enqueue(CheminFoyer);

        Assert.True(await b.Document.OuvrirAsync());

        Assert.Equal("42000", b.Texte("1AJ"));
        Assert.Empty(Marques(b.Vm));
    }

    [Fact]
    public async Task Le_pdf_n_est_ni_copie_ni_ecrit_et_aucun_fichier_temporaire_n_est_laisse()
    {
        var temporaires = () => Directory.GetFiles(Path.GetTempPath(), "*.pdf").Order().ToArray();
        var avant = temporaires();
        var b = new Banc().Preparer();

        Assert.True(await b.Importer());

        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Equal([CheminPdf], b.Stockage.Fichiers.Keys.ToArray());
        Assert.Equal(avant, temporaires());
    }

    [Fact]
    public async Task Le_dossier_initial_du_dialogue_est_celui_de_D31_et_n_est_pas_modifie()
    {
        var b = new Banc().Preparer();
        var initial = b.Document.DossierInitial;

        Assert.True(await b.Importer());

        Assert.Equal(initial, b.Dialogues.DossierInitialPdf);
        Assert.Equal(initial, b.Document.DossierInitial);
    }
}

using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// Orchestration de l'import du PDF de la déclaration (D32) : choix du PDF, lecture, analyse, revue, application, marque « à vérifier ». Amendé en J54 (D73) : la déclaration importée COMPLÈTE le foyer (D53) au lieu de le remplacer :
/// plus de confirmation d'abandon, plus de remise à zéro, chemin et protection conservés ; chaque remplacement d'une valeur renseignée est confirmé.
/// </summary>
public class ImportDeclarationDocumentTests
{
    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";
    private const string CheminFoyer = "/memoire/Documents/foyer.impotsource";
    private static readonly string TitreBase = "ImpotSource " + InformationsApplication.Version + " — Revenus 2025 — imposition 2026";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Document = Vm.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
        }

        public MainViewModel Vm { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        /// <summary>Dépose le PDF « sur le disque » et prépare le choix du fichier et la réponse de la revue.</summary>
        public Banc Preparer(byte[] pdf, bool appliquer = true)
        {
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            Dialogues.Revues.Enqueue(appliquer);
            return this;
        }

        public Banc Saisir(params (string, string)[] saisie)
        {
            Outils.Remplir(Vm, saisie);
            return this;
        }
    }

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    private static string[] Marques(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Where(c => c.AVerifier).Select(c => c.Code).ToArray();

    private static (string[] Textes, string[] Marques, EtatCalcul Etat, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode) Instantane(Banc b) =>
        (Textes(b.Vm), Marques(b.Vm), b.Vm.Etat, b.Vm.TitreFenetre, b.Document.CheminCourant, b.Document.Modifie, b.Document.Mode);

    private static void AssertInchange(Banc b, (string[] Textes, string[] Marques, EtatCalcul Etat, string Titre, string? Chemin, bool Modifie, ModeProtection? Mode) avant)
    {
        var apres = Instantane(b);
        Assert.Equal(avant.Textes, apres.Textes);
        Assert.Equal(avant.Marques, apres.Marques);
        Assert.Equal(avant.Etat, apres.Etat);
        Assert.Equal(avant.Titre, apres.Titre);
        Assert.Equal(avant.Chemin, apres.Chemin);
        Assert.Equal(avant.Modifie, apres.Modifie);
        Assert.Equal(avant.Mode, apres.Mode);
    }

    // --- Application ---------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Appliquer_renseigne_les_cases_reprises_et_a_verifier()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal("C", b.Vm.Formulaire["Situation"].Texte);
        Assert.Equal(string.Empty, b.Vm.Formulaire["0DA"].Texte);   // année de naissance : non importée en v1 (D35), à saisir
        Assert.Equal("40000", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("200", b.Vm.Formulaire["7UD"].Texte);
        Assert.Equal("100", b.Vm.Formulaire["7UF"].Texte);
        Assert.Equal(string.Empty, b.Vm.Formulaire["1BJ"].Texte);
        Assert.Equal(EtatCalcul.Incomplet, b.Vm.Etat);   // l'année de naissance (0DA) n'est pas importée en v1 : à saisir (D35)
        Assert.Null(b.Document.DerniereErreurImport);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Appliquer_complete_le_foyer_sans_remettre_a_zero_les_champs_absents_de_la_declaration()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("Situation", "M"), ("0DB", "1972"), ("1BJ", "9999"), ("6NS", "100"), ("AltFraisReels1", "5")).Preparer(PdfDeTest.DeclarationStandard());
        // Seule la situation (M, remplacée par C) est une valeur renseignée remplacée par une valeur différente.
        b.Dialogues.ConfirmationsRemplacement.Enqueue(true);

        Assert.True(await b.Document.ImporterDeclarationAsync());

        var attendu = new MainViewModel(Outils.Parametres);
        Outils.Remplir(attendu, ("0DA", "1970"), ("Situation", "C"), ("0DB", "1972"), ("1BJ", "9999"), ("6NS", "100"), ("AltFraisReels1", "5"), ("1AJ", "40000"), ("7UD", "200"), ("7UF", "100"));
        Assert.Equal(Textes(attendu), Textes(b.Vm));
        Assert.Equal([("Situation de famille", "M", "C")], b.Dialogues.RemplacementsPresentes.Select(r => (r.Champ, r.Ancienne, r.Nouvelle)).ToArray());
    }

    [Fact]
    public async Task Appliquer_fait_une_seule_revalidation_et_un_seul_recalcul()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        var recalculs = 0;
        var saisies = 0;
        b.Vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.Etat)) { recalculs++; } };
        b.Vm.Formulaire.SaisieModifiee += (_, _) => saisies++;

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(1, recalculs);
        Assert.Equal(1, saisies);
    }

    [Fact]
    public async Task Le_foyer_garde_son_chemin_et_sa_protection_et_devient_modifie()
    {
        var b = new Banc().Saisir(("0DA", "1980"), ("1AJ", "40000"));
        b.Dialogues.FichiersAEnregistrer.Enqueue(CheminFoyer);
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await b.Document.EnregistrerSousAsync());
        var avant = b.Stockage.Fichiers[CheminFoyer].ToArray();
        var nom = b.Document.Nom;
        b.Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        // J54 (D73) : le foyer est complété, jamais remplacé : chemin, protection et nom conservés (avant J54, le document devenait un foyer « Sans titre » non enregistré).
        Assert.Equal(CheminFoyer, b.Document.CheminCourant);
        Assert.Equal(ModeProtection.CompteWindows, b.Document.Mode);
        Assert.True(b.Document.Modifie);
        Assert.Equal(nom, b.Document.Nom);
        Assert.Equal(nom + "* — " + TitreBase, b.Vm.TitreFenetre);
        Assert.Equal(avant, b.Stockage.Fichiers[CheminFoyer]);

        // « Enregistrer » écrit au chemin courant, sans dialogue : le fichier du foyer porte alors la saisie complétée.
        Assert.True(await b.Document.EnregistrerAsync());
        Assert.NotEqual(avant, b.Stockage.Fichiers[CheminFoyer]);
        Assert.False(b.Document.Modifie);
    }

    [Fact]
    public async Task Le_foyer_importe_s_enregistre_comme_une_saisie_manuelle_sans_la_marque()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(await b.Document.ImporterDeclarationAsync());
        Assert.NotEmpty(Marques(b.Vm));

        var manuel = new MainViewModel(Outils.Parametres);
        Outils.Remplir(manuel, ("Situation", "C"), ("1AJ", "40000"), ("7UD", "200"), ("7UF", "100"));

        // Contenu D28 inchangé : seuls les textes sont enregistrés, aucune marque.
        Assert.Equal(ContenuFoyer.Serialiser(manuel.Formulaire), ContenuFoyer.Serialiser(b.Vm.Formulaire));
        Assert.DoesNotContain("verifier", Encoding.UTF8.GetString(ContenuFoyer.Serialiser(b.Vm.Formulaire)), StringComparison.OrdinalIgnoreCase);
    }

    // --- Marque « à vérifier » -----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Les_champs_a_verifier_portent_une_marque_les_champs_repris_non()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["1AJ", "7UD", "7UF"], Marques(b.Vm));
        Assert.Equal("à vérifier", b.Vm.Formulaire["1AJ"].LibelleAVerifier);
        Assert.False(b.Vm.Formulaire["0DA"].AVerifier);
        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.Equal(string.Empty, b.Vm.Formulaire["0DA"].LibelleAVerifier);
    }

    [Fact]
    public async Task Un_pdf_du_millesime_precedent_donne_la_marque_annee_precedente()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard(2024));

        Assert.True(await b.Document.ImporterDeclarationAsync());

        // 7UD change de sens d'un millésime à l'autre : ignorée, donc sans marque ni valeur.
        Assert.Equal(["1AJ", "7UF"], Marques(b.Vm));
        Assert.Equal("année précédente, à vérifier", b.Vm.Formulaire["1AJ"].LibelleAVerifier);
        Assert.Equal(string.Empty, b.Vm.Formulaire["7UD"].Texte);
    }

    [Fact]
    public async Task La_marque_est_levee_a_la_premiere_modification_par_l_utilisateur_et_notifiee()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(await b.Document.ImporterDeclarationAsync());
        var champ = b.Vm.Formulaire["1AJ"];
        var notifiees = new List<string?>();
        champ.PropertyChanged += (_, e) => notifiees.Add(e.PropertyName);

        champ.Texte = "41000";

        Assert.False(champ.AVerifier);
        Assert.Equal(string.Empty, champ.LibelleAVerifier);
        Assert.Contains(nameof(ChampSaisie.AVerifier), notifiees);
        Assert.Contains(nameof(ChampSaisie.LibelleAVerifier), notifiees);
        Assert.Equal(["7UD", "7UF"], Marques(b.Vm));

        // Une modification ultérieure, ou un retour à la valeur importée, ne la rétablit pas.
        champ.Texte = "40000";
        Assert.False(champ.AVerifier);
    }

    [Fact]
    public async Task La_marque_est_notifiee_a_l_application()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        var notifiees = new List<string?>();
        b.Vm.Formulaire["1AJ"].PropertyChanged += (_, e) => notifiees.Add(e.PropertyName);

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Contains(nameof(ChampSaisie.AVerifier), notifiees);
        Assert.Contains(nameof(ChampSaisie.LibelleAVerifier), notifiees);
    }

    [Fact]
    public async Task Un_second_import_complete_le_premier_sans_effacer_ses_marques()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(await b.Document.ImporterDeclarationAsync());
        b.Preparer(PdfDeTest.Positionne(
            [(40, 780, "Declaration en ligne des revenus 2025"), (40, 766, "Formulaire 2042")],
            [],
            [(40, 780, "1BJ Salaires - Declarant 2 : 5")]));

        Assert.True(await b.Document.ImporterDeclarationAsync());

        // J54 (D73) : les marques du premier import restent (avant J54, tout était remis à zéro). Ce second PDF n'a pas de page 2 : la situation, encore à sa valeur initiale (C, reprise du premier PDF sans pouvoir être
        // distinguée de la valeur initiale), est « À saisir » (D36).
        Assert.Equal(["Situation", "1AJ", "1BJ", "7UD", "7UF"], Marques(b.Vm));
        Assert.Equal(RevueImport.LibelleASaisir, b.Vm.Formulaire["Situation"].LibelleAVerifier);
        Assert.Equal("40000", b.Vm.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Ouvrir_un_fichier_apres_un_import_efface_les_marques()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(await b.Document.ImporterDeclarationAsync());
        b.Stockage.Fichiers[CheminFoyer] = await FichierFoyer();
        b.Dialogues.Confirmations.Enqueue(true);
        b.Dialogues.FichiersAOuvrir.Enqueue(CheminFoyer);

        Assert.True(await b.Document.OuvrirAsync());

        Assert.Empty(Marques(b.Vm));
    }

    private static async Task<byte[]> FichierFoyer()
    {
        var source = new Banc().Saisir(("0DA", "1980"), ("1AJ", "40000"), ("Situation", "C"));
        source.Dialogues.FichiersAEnregistrer.Enqueue(CheminFoyer);
        source.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await source.Document.EnregistrerSousAsync());
        return source.Stockage.Fichiers[CheminFoyer];
    }

    // --- Ordre des dialogues -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Sans_modification_l_ordre_est_choix_du_pdf_puis_revue()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["pdf", "revue"], b.Dialogues.Journal);
    }

    [Fact]
    public async Task Aucune_confirmation_d_abandon_meme_si_le_foyer_est_modifie()
    {
        // J54 (D73) : le foyer est complété, pas remplacé ; la confirmation d'abandon d'avant le choix du PDF n'existe plus.
        var b = new Banc().Saisir(("0DA", "1980")).Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(b.Document.Modifie);

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["pdf", "revue"], b.Dialogues.Journal);
    }

    [Fact]
    public async Task Choix_du_pdf_annule_viewmodel_inchange()
    {
        var b = new Banc().Saisir(("0DA", "1980"));
        b.Dialogues.FichiersPdf.Enqueue(null);
        var avant = Instantane(b);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["pdf"], b.Dialogues.Journal);
        AssertInchange(b, avant);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Annuler_sur_l_ecran_de_revue_ne_change_rien()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("1AJ", "5")).Preparer(PdfDeTest.DeclarationStandard(), appliquer: false);
        var avant = Instantane(b);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(["pdf", "revue"], b.Dialogues.Journal);
        AssertInchange(b, avant);
        Assert.Single(b.Dialogues.RevuesRecues);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    // --- Dossier initial -----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_dialogue_s_ouvre_dans_le_dossier_initial_sans_le_modifier()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        Assert.Equal("/memoire/Documents", b.Document.DossierInitial);

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal("/memoire/Documents", b.Dialogues.DossierInitialPdf);
        Assert.Equal("/memoire/Documents", b.Document.DossierInitial);
    }

    [Fact]
    public async Task Le_dernier_dossier_de_la_session_est_propose_et_l_import_ne_le_change_pas()
    {
        var b = new Banc();
        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Bureau/foyer.impotsource");
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Equal("/memoire/Bureau", b.Document.DossierInitial);
        b.Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal("/memoire/Bureau", b.Dialogues.DossierInitialPdf);
        Assert.Equal("/memoire/Bureau", b.Document.DossierInitial);

        // Un import qui échoue ne le change pas non plus.
        b.Dialogues.FichiersPdf.Enqueue("/memoire/Telechargements/absent.pdf");
        Assert.False(await b.Document.ImporterDeclarationAsync());
        Assert.Equal("/memoire/Bureau", b.Document.DossierInitial);
    }

    // --- Revue ---------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_revue_recoit_les_lignes_et_les_compteurs()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());

        Assert.True(await b.Document.ImporterDeclarationAsync());

        var revue = Assert.Single(b.Dialogues.RevuesRecues);
        Assert.Equal(2025, revue.Millesime);
        Assert.False(revue.AnneePrecedente);
        Assert.Equal(["0DA", "1AJ", "1BJ", "1CJ", "7UD", "7UF", "Situation"], revue.Lignes.Select(l => l.Code).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(1, revue.NombreRepris);
        Assert.Equal(3, revue.NombreAVerifier);
        Assert.Equal(3, revue.NombreIgnores);   // 0DA (D39 : libellé « date de naissance » absent), 1CJ (code non reconnu), 1BJ (ligne sans « : » : code non lu) ; situation C : aucune ligne 0DB
        Assert.Contains(revue.Lignes, l => l.Code == "1CJ" && l.StatutBrut == StatutImport.Ignore && l.Motif!.Contains("code non reconnu", StringComparison.Ordinal));
        Assert.Contains(revue.Lignes, l => l.Code == "0DA" && l.StatutBrut == StatutImport.Ignore && l.Motif!.Contains("à saisir", StringComparison.Ordinal));
    }

    // --- Erreurs : message, ViewModel inchangé, aucune revue -----------------------------------------------------------------------------------------

    public static TheoryData<string, MotifImport> Echecs => new()
    {
        { "pasunpdf", MotifImport.PasUnPdf },
        { "sanstexte", MotifImport.PdfSansTexte },
        // J54 (D73) : par le bouton unique, un PDF qui n'est pas une déclaration est lu comme un avis d'impôt puis refusé comme « document non reconnu » (la 2044 et le titre d'avis sans repères ne sont ni l'un ni l'autre).
        { "autre", MotifImport.DocumentNonReconnu },
        { "avis", MotifImport.DocumentNonReconnu },
        { "millesime", MotifImport.MillesimeDifferent },
        { "aucunecase", MotifImport.AucuneCaseReconnue },
        { "illisible", MotifImport.FichierIllisible },
    };

    private static byte[]? PdfEchec(string cas) => cas switch
    {
        "pasunpdf" => Encoding.ASCII.GetBytes("Ceci n'est pas un PDF"),
        "sanstexte" => new UglyToad.PdfPig.Writer.PdfDocumentBuilder().Also(b => b.AddPage(595, 842)).Build(),
        "autre" => PdfDeTest.Creer(["Formulaire 2044", "Revenus fonciers", "4BA 100"]),
        "avis" => PdfDeTest.Creer(["AVIS D'IMPOT 2025", "Revenus 2024"]),
        "millesime" => PdfDeTest.DeclarationStandard(2023),
        "aucunecase" => PdfDeTest.Declaration(2025, "Traitements ..... 1AJ ........ 1BJ"),
        _ => null,
    };

    [Theory]
    [MemberData(nameof(Echecs))]
    public async Task Un_echec_affiche_le_message_et_laisse_le_viewmodel_inchange(string cas, MotifImport motif)
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("1AJ", "5"));
        var pdf = PdfEchec(cas);
        if (pdf is not null)
        {
            b.Stockage.Fichiers[CheminPdf] = pdf;
        }

        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        var avant = Instantane(b);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(motif, b.Document.DerniereErreurImport!.Motif);
        Assert.Equal([b.Document.DerniereErreurImport.Message], b.Dialogues.Erreurs);
        Assert.Equal(["pdf", "erreur"], b.Dialogues.Journal);
        Assert.Empty(b.Dialogues.RevuesRecues);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Un_titre_d_avis_sans_repere_n_est_ni_une_declaration_ni_un_avis_reconnu_et_ne_renvoie_a_aucun_second_bouton()
    {
        // J54 (D73) : le renvoi « importez-le par … » de l'analyse de la déclaration (AnalyseDeclarationTests) n'est plus atteint par le bouton unique : un avis réel est lu, un titre sans repères est refusé comme un avis non reconnu.
        var b = new Banc();
        b.Stockage.Fichiers[CheminPdf] = PdfEchec("avis")!;
        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.Equal("Ce document n'est pas un avis d'impôt sur le revenu : aucun nombre n'a été lu.", b.Document.DerniereErreurImport!.Message);
        Assert.DoesNotContain("« Importer", b.Document.DerniereErreurImport.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task La_derniere_erreur_d_import_est_effacee_par_l_import_suivant()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue("/memoire/absent.pdf");
        Assert.False(await b.Document.ImporterDeclarationAsync());
        Assert.NotNull(b.Document.DerniereErreurImport);
        var notifications = new List<string?>();
        b.Document.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        b.Preparer(PdfDeTest.DeclarationStandard());
        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Null(b.Document.DerniereErreurImport);
        Assert.Contains(nameof(DocumentFoyer.DerniereErreurImport), notifications);
    }

    // --- Situation non lue (D36) ---------------------------------------------------------------------------------------------------------------------

    private static ResultatAnalyse ImportSansSituation() => ResultatAnalyse.Reussi(new ImportDeclaration(2025, false,
    [
        new LigneImport("Situation", "Situation de famille", string.Empty, StatutImport.Ignore, "signalé : aucune situation cochée, situation non importée"),
        new LigneImport("1AJ", "Salaires - déclarant 1", "40000", StatutImport.AVerifier, null),
    ]));

    [Fact]
    public async Task Une_situation_non_lue_deja_renseignee_est_laissee_telle_quelle_et_les_montants_sont_appliques()
    {
        // J54 (D73) : la situation préalablement saisie (M) n'est plus remise à zéro par l'import ; la situation non lue n'est « À saisir » que si elle n'est pas renseignée (voir Une_situation_non_lue_sur_un_foyer_neuf_est_a_saisir).
        var b = new Banc().Saisir(("Situation", "M"), ("0DA", "1970"), ("0DB", "1972")).Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => ImportSansSituation();

        Assert.True(await b.Document.ImporterDeclarationAsync());

        var situation = b.Vm.Formulaire["Situation"];
        Assert.Equal("M", situation.Texte);
        Assert.False(situation.AVerifier);
        Assert.Null(situation.Erreur);
        // Les montants sont appliqués et marqués « à vérifier » comme d'habitude.
        Assert.Equal("40000", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal(RevueImport.LibelleAVerifier, b.Vm.Formulaire["1AJ"].LibelleAVerifier);
        Assert.Equal(["1AJ"], Marques(b.Vm));
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task Une_situation_non_lue_sur_un_foyer_a_la_situation_initiale_est_videe_marquee_a_saisir_et_le_calcul_reste_incomplet()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => ImportSansSituation();

        Assert.True(await b.Document.ImporterDeclarationAsync());

        var situation = b.Vm.Formulaire["Situation"];
        Assert.Equal(string.Empty, situation.Texte);
        Assert.True(situation.AVerifier);
        Assert.Equal("À saisir", situation.LibelleAVerifier);
        Assert.NotEqual(RevueImport.LibelleAVerifier, situation.LibelleAVerifier);
        Assert.Equal("Situation de famille obligatoire.", situation.Erreur);
        Assert.Equal(EtatCalcul.Incomplet, b.Vm.Etat);
        Assert.Equal(["1AJ", "Situation"], Marques(b.Vm).Order(StringComparer.Ordinal).ToArray());
        Assert.True(b.Document.Modifie);
    }

    [Fact]
    public async Task La_marque_a_saisir_disparait_des_que_la_situation_est_saisie()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => ImportSansSituation();
        Assert.True(await b.Document.ImporterDeclarationAsync());

        b.Vm.Formulaire["Situation"].Texte = "M";

        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.Equal(string.Empty, b.Vm.Formulaire["Situation"].LibelleAVerifier);
        Assert.Null(b.Vm.Formulaire["Situation"].Erreur);
    }

    [Fact]
    public async Task La_marque_a_saisir_n_est_pas_enregistree_et_un_second_import_avec_situation_la_leve()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => ImportSansSituation();
        Assert.True(await b.Document.ImporterDeclarationAsync());
        b.Dialogues.FichiersAEnregistrer.Enqueue(CheminFoyer);
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));

        Assert.True(await b.Document.EnregistrerSousAsync());

        // Le fichier enregistré porte une situation vide ; rouvert, il ne porte aucune marque « À saisir ».
        var relu = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        relu.Stockage.Fichiers[CheminFoyer] = b.Stockage.Fichiers[CheminFoyer];
        relu.Dialogues.FichiersAOuvrir.Enqueue(CheminFoyer);
        Assert.True(await relu.Document.OuvrirAsync());
        Assert.Equal(string.Empty, relu.Vm.Formulaire["Situation"].Texte);
        Assert.DoesNotContain("Situation", Marques(relu.Vm));

        // Second import, avec situation reprise : la marque est levée et M est renseigné.
        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        b.Dialogues.Revues.Enqueue(true);
        b.Document.Analyseur = (_, _) => ResultatAnalyse.Reussi(new ImportDeclaration(2025, false, [new LigneImport("Situation", "Situation de famille", "M", StatutImport.Repris, null)]));
        Assert.True(await b.Document.ImporterDeclarationAsync());
        Assert.Equal("M", b.Vm.Formulaire["Situation"].Texte);
        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.Equal(string.Empty, b.Vm.Formulaire["Situation"].LibelleAVerifier);
    }

    [Fact]
    public async Task Une_situation_lue_est_reprise_sans_marque_a_saisir()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => ResultatAnalyse.Reussi(new ImportDeclaration(2025, false, [new LigneImport("Situation", "Situation de famille", "M", StatutImport.Repris, null)]));

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal("M", b.Vm.Formulaire["Situation"].Texte);
        Assert.False(b.Vm.Formulaire["Situation"].AVerifier);
        Assert.Empty(Marques(b.Vm));
    }

    [Fact]
    public async Task Un_pdf_fictif_sans_marque_laisse_la_situation_a_saisir_et_applique_les_montants()
    {
        var chemin = Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", "declaration-2025-sans-marque.pdf");
        var b = new Banc().Preparer(File.ReadAllBytes(chemin));

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(string.Empty, b.Vm.Formulaire["Situation"].Texte);
        Assert.Equal("À saisir", b.Vm.Formulaire["Situation"].LibelleAVerifier);
        Assert.Equal("12345", b.Vm.Formulaire["1AJ"].Texte);
        Assert.Equal("2", b.Vm.Formulaire["0CF"].Texte);
        Assert.Equal(EtatCalcul.Incomplet, b.Vm.Etat);
    }

    // --- Exceptions imprévues ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Une_exception_imprevue_est_traduite_en_erreur_a_message_fixe_et_le_viewmodel_reste_inchange()
    {
        var b = new Banc().Saisir(("0DA", "1970"), ("1AJ", "5")).Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => throw new InvalidOperationException("secret : 1AJ 52 580 DUPONT");
        var avant = Instantane(b);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        var erreur = b.Document.DerniereErreurImport!;
        Assert.Equal(MotifImport.AnalyseImpossible, erreur.Motif);
        Assert.Equal("Ce PDF n'a pas pu être analysé : il ne peut pas être importé.", erreur.Message);
        Assert.Equal([erreur.Message], b.Dialogues.Erreurs);
        Assert.Empty(b.Dialogues.RevuesRecues);
        Assert.False(b.Document.CalculEnCours);
        AssertInchange(b, avant);
    }

    [Fact]
    public async Task Une_OutOfMemoryException_remonte_au_filet_et_CalculEnCours_est_remis_a_faux()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        b.Document.Analyseur = (_, _) => throw new OutOfMemoryException();

        await Assert.ThrowsAsync<OutOfMemoryException>(() => b.Document.ImporterDeclarationAsync());

        Assert.False(b.Document.CalculEnCours);
    }

    // --- Confidentialité -----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Rien_n_est_ecrit_ni_copie_pendant_un_import()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        var pdf = b.Stockage.Fichiers[CheminPdf].ToArray();

        Assert.True(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Equal([CheminPdf], b.Stockage.Fichiers.Keys.ToArray());
        Assert.Equal(pdf, b.Stockage.Fichiers[CheminPdf]);
    }

    [Fact]
    public async Task Rien_n_est_ecrit_en_cas_d_echec_ou_d_annulation()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard(), appliquer: false);
        Assert.False(await b.Document.ImporterDeclarationAsync());
        b.Stockage.Fichiers[CheminPdf] = PdfEchec("pasunpdf")!;
        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);
        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Equal([CheminPdf], b.Stockage.Fichiers.Keys.ToArray());
    }

    [Fact]
    public async Task Les_octets_du_pdf_lus_sont_effaces()
    {
        // Le stockage rend une copie : celle que l'analyse a reçue est effacée, l'original « sur disque » reste intact.
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        byte[]? lu = null;
        var stockage = new StockageEspion(b.Stockage, o => lu = o);
        var vm = new MainViewModel(Outils.Parametres);
        var document = vm.AttacherDocument(stockage, new CompteSimule("alice"), b.Dialogues);

        Assert.True(await document.ImporterDeclarationAsync());

        Assert.NotNull(lu);
        Assert.All(lu!, o => Assert.Equal(0, o));
        Assert.Contains(b.Stockage.Fichiers[CheminPdf], o => o != 0);
    }

    private sealed class StockageEspion(StockageMemoire interne, Action<byte[]> surLecture) : IStockageFoyer
    {
        public string DossierParDefaut => interne.DossierParDefaut;

        public string DossierDe(string chemin) => interne.DossierDe(chemin);

        public string NomFichier(string chemin) => interne.NomFichier(chemin);

        public void VerifierEcriture(string chemin) => interne.VerifierEcriture(chemin);

        public void Ecrire(string chemin, byte[] donnees) => interne.Ecrire(chemin, donnees);

        public void VerifierEcritureEmpreinte(string chemin) => interne.VerifierEcritureEmpreinte(chemin);

        public void EcrireEmpreinte(string chemin, byte[] donnees) => interne.EcrireEmpreinte(chemin, donnees);

        public byte[] Lire(string chemin)
        {
            var octets = interne.Lire(chemin);
            surLecture(octets);
            return octets;
        }
    }

    // --- CalculEnCours -------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Pendant_l_analyse_CalculEnCours_est_vrai_et_une_nouvelle_operation_est_refusee_sans_dialogue()
    {
        var b = new Banc().Preparer(PdfDeTest.DeclarationStandard());
        var porte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        b.Document.Executeur = async travail =>
        {
            await porte.Task;
            travail();
        };

        var tache = b.Document.ImporterDeclarationAsync();

        Assert.False(tache.IsCompleted);
        Assert.True(b.Document.CalculEnCours);
        Assert.False(b.Document.PeutFermer());
        var journal = b.Dialogues.Journal.ToArray();
        Assert.False(await b.Document.ImporterDeclarationAsync());
        Assert.False(await b.Document.OuvrirAsync());
        Assert.Equal(journal, b.Dialogues.Journal);

        porte.SetResult();
        Assert.True(await tache);
        Assert.False(b.Document.CalculEnCours);
    }

    [Fact]
    public async Task CalculEnCours_est_faux_apres_un_echec_d_analyse()
    {
        var b = new Banc();
        b.Stockage.Fichiers[CheminPdf] = PdfEchec("pasunpdf")!;
        b.Dialogues.FichiersPdf.Enqueue(CheminPdf);

        Assert.False(await b.Document.ImporterDeclarationAsync());

        Assert.False(b.Document.CalculEnCours);
    }
}

internal static class Extensions
{
    internal static T Also<T>(this T objet, Action<T> action)
    {
        action(objet);
        return objet;
    }
}

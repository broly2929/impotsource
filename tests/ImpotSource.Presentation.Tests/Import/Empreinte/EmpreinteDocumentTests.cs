using System.Runtime.InteropServices;
using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Orchestration de l'empreinte anonymisée d'un PDF de déclaration (D34) : choix du PDF dans le dossier initial de D31 sans le modifier, lecture par le stockage, production hors du thread
/// de l'interface, erreurs affichées, aperçu en lecture seule, Copier et Enregistrer ; le foyer, le ViewModel, le chemin courant et l'indicateur « modifié » ne changent pas ; rien n'est
/// écrit sans Enregistrer.
/// </summary>
public class EmpreinteDocumentTests
{
    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";
    private const string CheminTxt = "/memoire/Documents/empreinte-declaration.txt";

    private sealed class Banc
    {
        public Banc()
        {
            Vm = new MainViewModel(Outils.Parametres);
            Document = Vm.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues, PressePapiers);
        }

        public MainViewModel Vm { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public PressePapiersSimule PressePapiers { get; } = new();

        public DocumentFoyer Document { get; }

        public Banc Preparer(byte[]? pdf = null)
        {
            Stockage.Fichiers[CheminPdf] = pdf ?? PdfDeTest.Creer(["DECLARATION DES REVENUS 2025", "1AJ Salaires - Declarant 1 : 12 345", "Dupont Jean"]);
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
            return this;
        }
    }

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    /// <summary>Instantané textuel : champs, titre, chemin, indicateur « modifié », mode de protection, état du calcul, dernier dossier.</summary>
    private static string Instantane(Banc b) =>
        string.Join("|", Textes(b.Vm)) + "#" + b.Vm.TitreFenetre + "#" + b.Document.CheminCourant + "#" + b.Document.Modifie + "#" + b.Document.Mode + "#" + b.Vm.Etat + "#" + b.Document.DossierInitial;

    private static byte[] Fixture(string nom) => File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", nom));

    // --- Flux nominal ---------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_choix_du_pdf_puis_l_apercu_donnent_une_empreinte_anonymisee()
    {
        var b = new Banc().Preparer();

        Assert.True(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal(["pdf", "apercu"], b.Dialogues.Journal);
        var apercu = Assert.Single(b.Dialogues.ApercusRecus);
        Assert.StartsWith("# Empreinte anonymisée ImpotSource " + InformationsApplication.Version + " (format 6)\n", apercu.Texte, StringComparison.Ordinal);
        Assert.Contains("1AJ Salaires - Declarant {N} : {N}", apercu.Texte, StringComparison.Ordinal);
        Assert.DoesNotContain("Dupont", apercu.Texte, StringComparison.Ordinal);
        Assert.Empty(b.Dialogues.Erreurs);
    }

    [Fact]
    public async Task Le_dialogue_du_pdf_s_ouvre_dans_le_dossier_initial_de_D31_et_ne_le_modifie_pas()
    {
        var b = new Banc().Preparer();
        Assert.Equal("/memoire/Documents", b.Document.DossierInitial);

        await b.Document.ProduireEmpreinteAsync();

        Assert.Equal("/memoire/Documents", b.Dialogues.DossierInitialPdf);
        Assert.Equal("/memoire/Documents", b.Document.DossierInitial);
    }

    [Fact]
    public async Task Apres_un_enregistrement_le_dialogue_du_pdf_s_ouvre_dans_le_dernier_dossier_utilise_et_l_empreinte_ne_le_change_pas()
    {
        var b = new Banc();
        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Autre/foyer.impotsource");
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await b.Document.EnregistrerSousAsync());
        Assert.Equal("/memoire/Autre", b.Document.DossierInitial);
        b.Preparer();
        b.Dialogues.FichiersEmpreinte.Enqueue("/memoire/Ailleurs/empreinte-declaration.txt");
        b.Dialogues.ActionApercu = a => Assert.True(a.Enregistrer());

        Assert.True(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal("/memoire/Autre", b.Dialogues.DossierInitialPdf);
        Assert.Equal("/memoire/Autre", b.Dialogues.DossierInitialEmpreinte);
        Assert.Equal("/memoire/Autre", b.Document.DossierInitial);
    }

    [Fact]
    public async Task Annuler_le_choix_du_pdf_ne_fait_rien()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue(null);
        var avant = Instantane(b);

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal(["pdf"], b.Dialogues.Journal);
        Assert.Empty(b.Dialogues.ApercusRecus);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Equal(avant, Instantane(b));
    }

    // --- Le foyer n'est pas touché --------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Le_foyer_le_ViewModel_le_chemin_et_l_indicateur_modifie_ne_changent_pas_et_aucune_confirmation_n_est_demandee()
    {
        var b = new Banc();
        b.Dialogues.FichiersAEnregistrer.Enqueue("/memoire/Documents/foyer.impotsource");
        b.Dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Outils.Remplir(b.Vm, ("Situation", "C"), ("0DA", "1980"), ("1AJ", "40000"));
        Assert.True(await b.Document.EnregistrerSousAsync());
        Outils.Remplir(b.Vm, ("1AJ", "41000"));
        Assert.True(b.Document.Modifie);
        b.Preparer();
        var avant = Instantane(b);
        var notifications = new List<string?>();
        b.Document.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);
        b.Vm.PropertyChanged += (_, e) => notifications.Add("vm:" + e.PropertyName);

        Assert.True(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal(avant, Instantane(b));
        Assert.True(b.Document.Modifie);
        Assert.DoesNotContain("confirmer", b.Dialogues.Journal);
        Assert.Equal(["CalculEnCours", "CalculEnCours"], notifications);
    }

    // --- Rien n'est écrit sans Enregistrer ------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Rien_n_est_ecrit_ni_copie_sans_action_dans_l_apercu()
    {
        var b = new Banc().Preparer();
        var fichiers = b.Stockage.Fichiers.Keys.ToArray();

        await b.Document.ProduireEmpreinteAsync();

        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Equal(fichiers, b.Stockage.Fichiers.Keys.ToArray());
        Assert.Empty(b.PressePapiers.Textes);
        Assert.DoesNotContain("empreinte-enregistrer", b.Dialogues.Journal);
    }

    // --- Erreurs --------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Un_fichier_introuvable_est_signale_sans_apercu()
    {
        var b = new Banc();
        b.Dialogues.FichiersPdf.Enqueue("/memoire/absent.pdf");
        var avant = Instantane(b);

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal(["pdf", "erreur"], b.Dialogues.Journal);
        Assert.Contains("introuvable", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Equal(avant, Instantane(b));
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_un_pdf_est_signale()
    {
        var b = new Banc().Preparer("ceci n'est pas un pdf"u8.ToArray());

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal("Ce fichier n'est pas un PDF lisible.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Empty(b.Dialogues.ApercusRecus);
    }

    [Fact]
    public async Task Un_pdf_chiffre_est_signale()
    {
        var b = new Banc().Preparer(Fixture("erreur-chiffre.pdf"));

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        Assert.Contains("mot de passe", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Empty(b.Dialogues.ApercusRecus);
    }

    [Fact]
    public async Task Un_pdf_sans_texte_est_signale()
    {
        var b = new Banc().Preparer(Fixture("erreur-sans-texte.pdf"));

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        Assert.Equal("Ce PDF ne contient pas de texte (document scanné ou image) : aucune empreinte ne peut en être produite.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Empty(b.Dialogues.ApercusRecus);
    }

    [Fact]
    public async Task Une_exception_imprevue_donne_un_message_fixe_qui_ne_cite_pas_l_exception()
    {
        var b = new Banc().Preparer();
        b.Document.ProducteurEmpreinte = (_, _) => throw new InvalidOperationException("montant 12 345 et nom Dupont");
        var avant = Instantane(b);

        Assert.False(await b.Document.ProduireEmpreinteAsync());

        var message = Assert.Single(b.Dialogues.Erreurs);
        Assert.Equal("Ce PDF n'a pas pu être analysé : aucune empreinte ne peut en être produite.", message);
        Assert.DoesNotContain("Dupont", message, StringComparison.Ordinal);
        Assert.Equal(avant, Instantane(b));
        Assert.False(b.Document.CalculEnCours);
    }

    // --- Hors du thread de l'interface ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task La_production_passe_par_l_executeur_et_CalculEnCours_est_vrai_pendant_la_production()
    {
        var b = new Banc().Preparer();
        var dansExecuteur = false;
        var vraiPendant = false;
        b.Document.Executeur = travail =>
        {
            dansExecuteur = true;
            try
            {
                travail();
            }
            finally
            {
                dansExecuteur = false;
            }

            return Task.CompletedTask;
        };
        b.Document.ProducteurEmpreinte = (_, _) =>
        {
            vraiPendant = dansExecuteur && b.Document.CalculEnCours;
            return "texte";
        };

        Assert.True(await b.Document.ProduireEmpreinteAsync());

        Assert.True(vraiPendant);
        Assert.False(b.Document.CalculEnCours);
        Assert.Equal("texte", b.Dialogues.ApercusRecus[0].Texte);
    }

    [Fact]
    public async Task Pendant_la_production_les_autres_operations_sont_refusees_sans_dialogue()
    {
        var b = new Banc().Preparer();
        var porte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        b.Document.Executeur = async travail =>
        {
            await porte.Task;
            travail();
        };

        var tache = b.Document.ProduireEmpreinteAsync();

        Assert.True(b.Document.CalculEnCours);
        var journal = b.Dialogues.Journal.ToArray();
        Assert.False(await b.Document.ProduireEmpreinteAsync());
        Assert.False(await b.Document.ImporterDeclarationAsync());
        Assert.Equal(journal, b.Dialogues.Journal);

        porte.SetResult();
        Assert.True(await tache);
        Assert.False(b.Document.CalculEnCours);
    }

    // --- Aperçu : lecture seule, avertissement, Copier ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task L_apercu_est_en_lecture_seule_et_porte_l_avertissement()
    {
        var b = new Banc().Preparer();

        await b.Document.ProduireEmpreinteAsync();

        var apercu = b.Dialogues.ApercusRecus[0];
        Assert.Equal(ApercuEmpreinte.TexteAvertissement, apercu.Avertissement);
        foreach (var fuite in new[] { "Relisez et retouchez", "situation de famille", "oui/non", "parent isolé", "résidence alternée", "initiales", "largeur", "[x]", "{N}", "codes numériques", "document", "nom identique à un mot admis", "nom « Parent »", "bloc « Polices »", "glyphes distincts non résolus", "aucun nom de glyphe n'y est écrit", "Copier", "historique", "synchronisation du presse-papiers Windows", "Enregistrer" })
        {
            Assert.Contains(fuite, apercu.Avertissement, StringComparison.Ordinal);
        }
        Assert.DoesNotContain("nombre de chiffres", apercu.Avertissement, StringComparison.Ordinal);
        Assert.DoesNotContain("déclaration", apercu.Avertissement, StringComparison.OrdinalIgnoreCase);
        Assert.Null(typeof(ApercuEmpreinte).GetProperty(nameof(ApercuEmpreinte.Texte))!.SetMethod);
        Assert.Null(typeof(ApercuEmpreinte).GetProperty(nameof(ApercuEmpreinte.Avertissement))!.SetMethod);
        Assert.Null(apercu.Statut);
    }

    [Fact]
    public async Task Copier_place_le_texte_dans_le_presse_papiers_et_rien_d_autre()
    {
        var b = new Banc().Preparer();
        b.Dialogues.ActionApercu = a => Assert.True(a.Copier());
        var avant = Instantane(b);

        await b.Document.ProduireEmpreinteAsync();

        Assert.Equal([b.Dialogues.ApercusRecus[0].Texte], b.PressePapiers.Textes);
        Assert.Equal("Empreinte copiée dans le presse-papiers.", b.Dialogues.ApercusRecus[0].Statut);
        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Equal(avant, Instantane(b));
    }

    [Fact]
    public async Task Un_presse_papiers_indisponible_donne_une_erreur_sans_planter()
    {
        var b = new Banc().Preparer();
        b.PressePapiers.Echec = new ExternalException("CLIPBRD_E_CANT_OPEN : détail technique");
        var copie = true;
        b.Dialogues.ActionApercu = a => copie = a.Copier();

        await b.Document.ProduireEmpreinteAsync();

        Assert.False(copie);
        Assert.Equal("La copie dans le presse-papiers a échoué : le presse-papiers est indisponible.", Assert.Single(b.Dialogues.Erreurs));
        Assert.Null(b.Dialogues.ApercusRecus[0].Statut);
    }

    [Fact]
    public async Task Sans_presse_papiers_Copier_signale_une_erreur()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var document = vm.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        stockage.Fichiers[CheminPdf] = PdfDeTest.Creer(["Une ligne"]);
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        var copie = true;
        dialogues.ActionApercu = a => copie = a.Copier();

        await document.ProduireEmpreinteAsync();

        Assert.False(copie);
        Assert.Single(dialogues.Erreurs);
    }

    // --- Enregistrer ----------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Enregistrer_ecrit_le_texte_en_UTF_8_sans_BOM_dans_le_fichier_choisi()
    {
        var b = new Banc().Preparer();
        b.Dialogues.FichiersEmpreinte.Enqueue(CheminTxt);
        var enregistre = false;
        b.Dialogues.ActionApercu = a => enregistre = a.Enregistrer();
        var avant = Instantane(b);

        await b.Document.ProduireEmpreinteAsync();

        Assert.True(enregistre);
        var apercu = b.Dialogues.ApercusRecus[0];
        Assert.Equal("/memoire/Documents", b.Dialogues.DossierInitialEmpreinte);
        Assert.Equal("empreinte-document.txt", b.Dialogues.NomSuggereEmpreinte);
        Assert.Equal(1, b.Stockage.Ecritures);
        var octets = b.Stockage.Fichiers[CheminTxt];
        Assert.Equal(apercu.Texte, new UTF8Encoding(false, true).GetString(octets));
        Assert.NotEqual(0xEF, octets[0]);
        Assert.Equal("Empreinte enregistrée.", apercu.Statut);
        Assert.Equal(avant, Instantane(b));
        Assert.Empty(b.PressePapiers.Textes);
    }

    [Fact]
    public async Task Annuler_le_dialogue_d_enregistrement_n_ecrit_rien()
    {
        var b = new Banc().Preparer();
        b.Dialogues.FichiersEmpreinte.Enqueue(null);
        var enregistre = true;
        b.Dialogues.ActionApercu = a => enregistre = a.Enregistrer();

        await b.Document.ProduireEmpreinteAsync();

        Assert.False(enregistre);
        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Empty(b.Dialogues.Erreurs);
        Assert.Null(b.Dialogues.ApercusRecus[0].Statut);
    }

    [Theory]
    [InlineData("/depot-git/empreinte.txt")]
    [InlineData("/memoire/Documents/empreinte.impotsource")]
    [InlineData("/memoire/Documents/empreinte.pdf")]
    public async Task Un_emplacement_refuse_est_signale_et_rien_n_est_ecrit(string chemin)
    {
        var b = new Banc().Preparer();
        b.Dialogues.FichiersEmpreinte.Enqueue(chemin);
        var enregistre = true;
        b.Dialogues.ActionApercu = a => enregistre = a.Enregistrer();

        await b.Document.ProduireEmpreinteAsync();

        Assert.False(enregistre);
        Assert.Equal(0, b.Stockage.Ecritures);
        Assert.Contains("Emplacement refusé", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_echec_d_ecriture_est_signale()
    {
        var b = new Banc().Preparer();
        b.Stockage.EcritureEnEchec = true;
        b.Dialogues.FichiersEmpreinte.Enqueue(CheminTxt);
        var enregistre = true;
        b.Dialogues.ActionApercu = a => enregistre = a.Enregistrer();

        await b.Document.ProduireEmpreinteAsync();

        Assert.False(enregistre);
        Assert.Contains("Écriture impossible", Assert.Single(b.Dialogues.Erreurs), StringComparison.Ordinal);
        Assert.Equal(0, b.Stockage.Ecritures);
    }
}

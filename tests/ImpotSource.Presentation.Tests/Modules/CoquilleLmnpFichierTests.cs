using System.Text;
using ImpotSource.Core;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Fichier du foyer et module « Location meublée » (J19, passe B) : le module est enregistré dans la section « locationMeublee » (contenu 2), l'indicateur de modifications et Ouvrir le couvrent,
/// un fichier 0.15 à 0.18 (contenu 1) s'ouvre avec un module vide. Foyers fictifs.
/// </summary>
public class CoquilleLmnpFichierTests
{
    private const string Chemin = "/memoire/Documents/foyer.impotsource";

    // Contenu 1 tel qu'écrit par 0.18.0 : figé en octets, ne pas modifier. Foyer fictif.
    private const string ContenuV018 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"}}";

    private static (Coquille Coquille, StockageMemoire Stockage, DialoguesScriptes Dialogues, CompteSimule Compte) Nouvelle(StockageMemoire? stockage = null, CompteSimule? compte = null)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        stockage ??= new StockageMemoire();
        compte ??= new CompteSimule("alice");
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        return (coquille, stockage, dialogues, compte);
    }

    private static ModuleLmnp Lmnp(Coquille c) => Assert.IsType<ModuleLmnp>(c.Modules[1]);

    private static async Task EnregistrerSous(Coquille coquille, DialoguesScriptes dialogues)
    {
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync(), coquille.Document.DerniereErreur?.Message);
    }

    private static async Task<bool> Ouvrir(Coquille coquille, DialoguesScriptes dialogues)
    {
        dialogues.FichiersAOuvrir.Enqueue(Chemin);
        return await coquille.Document!.OuvrirAsync();
    }

    [Fact]
    public async Task Un_foyer_sans_saisie_LMNP_s_enregistre_en_contenu_1_lisible_par_0_18()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "4000"));
        await EnregistrerSous(coquille, dialogues);
        var contenu = FormatFichier.Ouvrir(FormatFichier.Analyser(stockage.Fichiers[Chemin]), compte).Contenu;
        Assert.Equal(ContenuV018, Encoding.UTF8.GetString(contenu));
    }

    [Fact]
    public async Task Aller_retour_complet_foyer_et_module_LMNP_via_la_coquille()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "C"), ("0DA", "1980"), ("1AJ", "30000"));
        OutilsLmnp.BienE3(Lmnp(coquille));
        Lmnp(coquille).Deficits[3].Montant.Texte = "900";
        await EnregistrerSous(coquille, dialogues);
        var contenu = FormatFichier.Ouvrir(FormatFichier.Analyser(stockage.Fichiers[Chemin]), compte).Contenu;
        Assert.StartsWith("{\"contenu\":2,", Encoding.UTF8.GetString(contenu), StringComparison.Ordinal);

        var (neuve, _, dialoguesNeuve, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(neuve, dialoguesNeuve), neuve.Document!.DerniereErreur?.Message);
        Assert.Equal("30000", neuve.Ir.Formulaire["1AJ"].Texte);
        Assert.Equal(Lmnp(coquille).EcrireSection()!.ToJsonString(), Lmnp(neuve).EcrireSection()!.ToJsonString());
        Assert.Equal(Lmnp(coquille).ResultatsBiens, Lmnp(neuve).ResultatsBiens);
        Assert.Equal(Lmnp(coquille).Reprise!.Deficits, Lmnp(neuve).Reprise!.Deficits);
        Assert.False(neuve.Document.Modifie);
        Assert.Equal(contenu, ContenuFoyer.Serialiser(neuve.Ir.Formulaire, [Lmnp(neuve)]));
    }

    [Fact]
    public async Task Un_fichier_0_18_s_ouvre_sans_erreur_dans_une_application_neuve_avec_un_module_LMNP_vide()
    {
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(ContenuV018), ProtectionDocument.Compte(), compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.True(Lmnp(coquille).EstVide);
        Assert.Equal(EtatCalcul.Calcule, coquille.Ir.Etat);
        Assert.False(coquille.Document.Modifie);
        Assert.Empty(dialogues.Erreurs);
    }

    [Fact]
    public async Task Ouvrir_un_contenu_1_remet_le_module_LMNP_a_vide()
    {
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(ContenuV018), ProtectionDocument.Compte(), compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        OutilsLmnp.BienE3(Lmnp(coquille));
        dialogues.Confirmations.Enqueue(true);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.True(Lmnp(coquille).EstVide);
        Assert.Empty(Lmnp(coquille).Biens);
        Assert.Equal("4000", coquille.Ir.Formulaire["5NA"].Texte);
        Assert.False(coquille.Document.Modifie);
        Assert.Empty(dialogues.Erreurs);
    }

    [Fact]
    public async Task Une_modification_du_module_LMNP_marque_le_document_modifie_et_l_enregistrement_l_efface()
    {
        var (coquille, _, dialogues, _) = Nouvelle();
        Assert.False(coquille.Document!.Modifie);
        var bien = Lmnp(coquille).AjouterBien();
        Assert.True(coquille.Document.Modifie);
        Assert.Contains("*", coquille.TitreFenetre, StringComparison.Ordinal);
        await EnregistrerSous(coquille, dialogues);
        Assert.False(coquille.Document.Modifie);
        bien.Libelle.Texte = "Studio";
        Assert.True(coquille.Document.Modifie);
        Lmnp(coquille).ChargerSection(null);
        Assert.True(coquille.Document.Modifie);
    }

    [Fact]
    public async Task Un_contenu_2_avec_un_champ_LMNP_invalide_s_ouvre_le_champ_est_recharge_et_signale()
    {
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        const string invalide = "{\"contenu\":2,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"locationMeublee\":{\"biens\":[{\"libelle\":\"A\",\"loyers\":\"abc\"}]}}";
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(invalide), ProtectionDocument.Compte(), compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        Outils.Remplir(coquille.Ir, ("1AJ", "777"));
        dialogues.Confirmations.Enqueue(true);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.Equal("1", coquille.Ir.Formulaire["1AJ"].Texte);
        var loyers = Assert.Single(Lmnp(coquille).Biens).Loyers;
        Assert.Equal("abc", loyers.Texte);
        Assert.True(loyers.HasErreur);
        Assert.Empty(dialogues.Erreurs);
    }

    [Fact]
    public async Task Un_foyer_avec_un_champ_LMNP_invalide_s_enregistre_et_se_rouvre_avec_l_IR_et_le_LMNP_et_l_erreur_visible()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "C"), ("0DA", "1980"), ("1AJ", "30000"));
        var bien = Lmnp(coquille).AjouterBien();
        bien.Libelle.Texte = "Studio";
        bien.Loyers.Texte = "12,5x";
        bien.DateAcquisition.Texte = "31/02/2020";
        await EnregistrerSous(coquille, dialogues);

        var (neuve, _, dialoguesNeuve, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(neuve, dialoguesNeuve), neuve.Document!.DerniereErreur?.Message);
        Assert.Equal("30000", neuve.Ir.Formulaire["1AJ"].Texte);
        var rouvert = Assert.Single(Lmnp(neuve).Biens);
        Assert.Equal("Studio", rouvert.Libelle.Texte);
        Assert.Equal("12,5x", rouvert.Loyers.Texte);
        Assert.True(rouvert.Loyers.HasErreur);
        Assert.Equal("31/02/2020", rouvert.DateAcquisition.Texte);
        Assert.True(rouvert.DateAcquisition.HasErreur);
        Assert.Equal(Lmnp(coquille).EcrireSection()!.ToJsonString(), Lmnp(neuve).EcrireSection()!.ToJsonString());
    }

    [Fact]
    public async Task Un_contenu_2_de_forme_invalide_reste_refuse_et_laisse_le_foyer_inchange()
    {
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        const string invalide = "{\"contenu\":2,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"locationMeublee\":{\"biens\":[{\"libelle\":\"A\",\"bonus\":\"x\"}]}}";
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(invalide), ProtectionDocument.Compte(), compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        Outils.Remplir(coquille.Ir, ("1AJ", "777"));
        dialogues.Confirmations.Enqueue(true);
        Assert.False(await Ouvrir(coquille, dialogues));
        Assert.Equal(MotifErreur.ContenuInvalide, coquille.Document!.DerniereErreur!.Motif);
        Assert.Equal("777", coquille.Ir.Formulaire["1AJ"].Texte);
        Assert.True(Lmnp(coquille).EstVide);
        Assert.Single(dialogues.Erreurs);
    }

    [Fact]
    public async Task Un_contenu_version_4_est_refuse()
    {
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes("{\"contenu\":4,\"millesime\":2025,\"champs\":{},\"locationMeublee\":{}}"), ProtectionDocument.Compte(), compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        Assert.False(await Ouvrir(coquille, dialogues));
        Assert.Contains("version de contenu 4", coquille.Document!.DerniereErreur!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Importer_une_declaration_laisse_le_module_LMNP_intact_et_le_document_est_modifie()
    {
        var (coquille, stockage, dialogues, _) = Nouvelle();
        OutilsLmnp.BienE3(Lmnp(coquille));
        stockage.Fichiers["/memoire/Documents/decl.pdf"] = ImpotSource.Presentation.Tests.Import.PdfDeTest.DeclarationStandard();
        coquille.Document!.Analyseur = (_, _) => ImpotSource.Presentation.Import.ResultatAnalyse.Reussi(new ImpotSource.Presentation.Import.ImportDeclaration(
            2025, false, [new ImpotSource.Presentation.Import.LigneImport("Situation", "Situation de famille", "M", ImpotSource.Presentation.Import.StatutImport.Repris, null)]));
        dialogues.FichiersPdf.Enqueue("/memoire/Documents/decl.pdf");
        dialogues.Revues.Enqueue(true);
        Assert.True(await coquille.Document.ImporterDeclarationAsync(), coquille.Document.DerniereErreurImport?.Message);
        // J54 (D73) : la déclaration complète le foyer ; la section du module Location meublée n'est pas touchée (avant J54, elle était remise à vide).
        Assert.False(Lmnp(coquille).EstVide);
        Assert.True(coquille.Document.Modifie);
    }
}

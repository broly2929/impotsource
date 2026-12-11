using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Fichier du foyer et module « Taxe foncière » (J26, D48), à travers la coquille : la section « taxeFonciere » (contenu 3) est enregistrée et rouverte, l'astérisque du titre et Ouvrir la couvrent, les fichiers
/// 0.25.0 (contenus 1 et 2) s'ouvrent avec un module vide, un contenu refusé ne modifie rien, bascule entre modules sans perte. Foyers fictifs ; chiffrement D28 inchangé.
/// </summary>
public class CoquilleTaxeFonciereFichierTests
{
    private const string Chemin = "/memoire/Documents/foyer.impotsource";

    private const string ContenuV025Version1 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"5NA\":\"4000\",\"Situation\":\"M\"}}";

    private const string ContenuV025Version2 =
        "{\"contenu\":2,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"locationMeublee\":{\"optionFrais\":\"incorporation\",\"biens\":[{\"libelle\":\"Studio\",\"titulaire\":\"declarant1\",\"loyers\":\"12 000\"}]}}";

    private static (Coquille Coquille, StockageMemoire Stockage, DialoguesScriptes Dialogues, CompteSimule Compte) Nouvelle(StockageMemoire? stockage = null, CompteSimule? compte = null)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        stockage ??= new StockageMemoire();
        compte ??= new CompteSimule("alice");
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        return (coquille, stockage, dialogues, compte);
    }

    private static ModuleTaxeFonciere Tf(Coquille c) => Assert.IsType<ModuleTaxeFonciere>(c.Modules[2]);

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

    private static string Contenu(StockageMemoire stockage, CompteSimule compte) => Encoding.UTF8.GetString(FormatFichier.Ouvrir(FormatFichier.Analyser(stockage.Fichiers[Chemin]), compte).Contenu);

    private static StockageMemoire AvecContenu(string json, CompteSimule compte)
    {
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(Encoding.UTF8.GetBytes(json), ProtectionDocument.Compte(), compte);
        return stockage;
    }

    [Fact]
    public void Le_module_taxe_fonciere_est_enregistre_comme_section_du_fichier_avec_la_cle_taxeFonciere()
    {
        var (coquille, _, _, _) = Nouvelle();
        Assert.Equal(["locationMeublee", "taxeFonciere"], coquille.Ir.SectionsFichier.Select(s => s.CleSection).ToArray());
        Assert.Same(Tf(coquille), coquille.Ir.SectionsFichier[1]);
    }

    [Fact]
    public async Task Un_foyer_sans_saisie_de_module_s_enregistre_en_contenu_1_identique_a_0_25_0()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("5NA", "4000"));
        await EnregistrerSous(coquille, dialogues);
        Assert.Equal(ContenuV025Version1, Contenu(stockage, compte));
    }

    [Fact]
    public async Task Un_foyer_avec_la_seule_saisie_LMNP_s_enregistre_en_contenu_2()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("1AJ", "1"));
        var bien = Lmnp(coquille).AjouterBien();
        bien.Libelle.Texte = "Studio";
        bien.Loyers.Texte = "12 000";
        await EnregistrerSous(coquille, dialogues);
        Assert.Equal(ContenuV025Version2, Contenu(stockage, compte));
    }

    [Theory]
    [InlineData("tf-A1")]
    [InlineData("tf-A2")]
    public async Task Aller_retour_complet_saisie_octets_relecture_dans_une_nouvelle_coquille_meme_saisie_meme_resultat(string cas)
    {
        using var doc = OutilsTaxeFonciere.Golden(cas);
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("Situation", "C"), ("0DA", "1980"), ("1AJ", "30000"));
        var source = Tf(coquille);
        var modele = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        foreach (var (champ, valeur) in source.Champs.Zip(modele.Champs))
        {
            champ.Texte = valeur.Texte;
        }

        source.Teom.CinqPremieresAnnees.Coche = modele.Teom.CinqPremieresAnnees.Coche;
        await EnregistrerSous(coquille, dialogues);
        var json = Contenu(stockage, compte);
        Assert.StartsWith("{\"contenu\":3,", json, StringComparison.Ordinal);
        Assert.Contains("\"taxeFonciere\":{", json, StringComparison.Ordinal);
        Assert.DoesNotContain("locationMeublee", json, StringComparison.Ordinal);

        var (neuve, _, dialoguesNeuve, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(neuve, dialoguesNeuve), neuve.Document!.DerniereErreur?.Message);
        Assert.Equal("30000", neuve.Ir.Formulaire["1AJ"].Texte);
        Assert.Equal(source.EcrireSection()!.ToJsonString(), Tf(neuve).EcrireSection()!.ToJsonString());
        Assert.Equal(source.Champs.Select(c => c.Texte), Tf(neuve).Champs.Select(c => c.Texte));
        Assert.Equal(source.Resultat!.Total, Tf(neuve).Resultat!.Total);
        Assert.Equal(doc.RootElement.GetProperty("Attendu").GetProperty("Total").GetDecimal(), Tf(neuve).Resultat!.Total);
        Assert.Equal(doc.RootElement.GetProperty("Attendu").GetProperty("EcartGlobal").GetDecimal(), Tf(neuve).Resultat!.EcartGlobal);
        Assert.Equal(source.MessagesEcart, Tf(neuve).MessagesEcart);
        Assert.Equal(source.LignesControle, Tf(neuve).LignesControle);
        Assert.True(Lmnp(neuve).EstVide);
        Assert.False(neuve.Document.Modifie);
        Assert.Empty(dialoguesNeuve.Erreurs);
        Assert.Equal(Encoding.UTF8.GetBytes(json), ContenuFoyer.Serialiser(neuve.Ir.Formulaire, neuve.Ir.SectionsFichier));
    }

    [Fact]
    public async Task Les_deux_modules_s_enregistrent_ensemble_en_contenu_3_et_se_rouvrent()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("1AJ", "1"));
        var bien = Lmnp(coquille).AjouterBien();
        bien.Libelle.Texte = "Studio";
        bien.Loyers.Texte = "12 000";
        Tf(coquille).RevenuNet.Texte = "4000";
        Tf(coquille).Commune.Base.Texte = "4000";
        Tf(coquille).Commune.Taux.Texte = "25";
        await EnregistrerSous(coquille, dialogues);
        var json = Contenu(stockage, compte);
        Assert.StartsWith("{\"contenu\":3,", json, StringComparison.Ordinal);
        Assert.Contains("\"locationMeublee\":{", json, StringComparison.Ordinal);
        Assert.Contains("\"taxeFonciere\":{", json, StringComparison.Ordinal);

        var (neuve, _, dialoguesNeuve, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(neuve, dialoguesNeuve), neuve.Document!.DerniereErreur?.Message);
        Assert.Equal(Lmnp(coquille).EcrireSection()!.ToJsonString(), Lmnp(neuve).EcrireSection()!.ToJsonString());
        Assert.Equal(Tf(coquille).EcrireSection()!.ToJsonString(), Tf(neuve).EcrireSection()!.ToJsonString());
        Assert.Equal(1030m, Tf(neuve).Resultat!.Total);
        Assert.Equal(Lmnp(coquille).ResultatsBiens, Lmnp(neuve).ResultatsBiens);
        Assert.False(neuve.Document.Modifie);
    }

    [Fact]
    public async Task Ouvrir_un_contenu_1_ou_2_vide_le_module_taxe_fonciere()
    {
        foreach (var contenu in new[] { ContenuV025Version1, ContenuV025Version2 })
        {
            var compte = new CompteSimule("alice");
            var (coquille, _, dialogues, _) = Nouvelle(AvecContenu(contenu, compte), compte);
            OutilsTaxeFonciere.Remplir(Tf(coquille));
            Assert.False(Tf(coquille).EstVide);
            dialogues.Confirmations.Enqueue(true);
            Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
            Assert.True(Tf(coquille).EstVide);
            Assert.Null(Tf(coquille).Resultat);
            Assert.False(coquille.Document.Modifie);
            Assert.Empty(dialogues.Erreurs);
        }
    }

    [Fact]
    public async Task Ouvrir_un_contenu_3_sans_section_LMNP_vide_le_module_LMNP()
    {
        var compte = new CompteSimule("alice");
        var stockage = AvecContenu("{\"contenu\":3,\"millesime\":2025,\"champs\":{},\"taxeFonciere\":{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"25\"}}}}", compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        OutilsLmnp.BienE3(Lmnp(coquille));
        dialogues.Confirmations.Enqueue(true);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.True(Lmnp(coquille).EstVide);
        Assert.Equal(1030m, Tf(coquille).Resultat!.Total);
        Assert.False(coquille.Document.Modifie);
    }

    [Fact]
    public async Task Un_fichier_0_25_0_s_ouvre_sans_erreur_dans_une_application_neuve_avec_un_module_taxe_fonciere_vide()
    {
        var compte = new CompteSimule("alice");
        var (coquille, _, dialogues, _) = Nouvelle(AvecContenu(ContenuV025Version1, compte), compte);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.True(Tf(coquille).EstVide);
        Assert.False(coquille.Document.Modifie);
        Assert.Empty(dialogues.Erreurs);
    }

    [Fact]
    public async Task Une_modification_du_module_marque_le_document_modifie_l_asterisque_du_titre_et_l_enregistrement_l_efface_le_chargement_ne_la_leve_pas()
    {
        var (coquille, _, dialogues, _) = Nouvelle();
        Assert.False(coquille.Document!.Modifie);
        Assert.DoesNotContain("*", coquille.TitreFenetre, StringComparison.Ordinal);
        Tf(coquille).RevenuNet.Texte = "4000";
        Assert.True(coquille.Document.Modifie);
        Assert.Contains("*", coquille.TitreFenetre, StringComparison.Ordinal);
        await EnregistrerSous(coquille, dialogues);
        Assert.False(coquille.Document.Modifie);
        Assert.DoesNotContain("*", coquille.TitreFenetre, StringComparison.Ordinal);
        Tf(coquille).Teom.CinqPremieresAnnees.Coche = true;
        Assert.True(coquille.Document.Modifie);
        await EnregistrerSous(coquille, dialogues);
        Tf(coquille).ChargerSection(null);
        Assert.False(coquille.Document.Modifie);
    }

    [Fact]
    public async Task La_valeur_locative_n_est_pas_enregistree_et_ne_marque_pas_le_document_modifie()
    {
        var (coquille, stockage, dialogues, compte) = Nouvelle();
        Tf(coquille).ValeurLocative.Texte = "7000";
        Assert.False(coquille.Document!.Modifie);
        Tf(coquille).UtiliserBase();
        Assert.True(coquille.Document.Modifie);
        await EnregistrerSous(coquille, dialogues);
        var json = Contenu(stockage, compte);
        Assert.Contains("\"revenuNet\":\"3500\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("7000", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_texte_de_champ_invalide_est_recharge_tel_quel_et_signale()
    {
        var compte = new CompteSimule("alice");
        var stockage = AvecContenu("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{\"revenuNet\":\"4000\",\"collectivites\":{\"commune\":{\"base\":\"4000\",\"taux\":\"abc\"}}}}", compte);
        var (coquille, _, dialogues, _) = Nouvelle(stockage, compte);
        Assert.True(await Ouvrir(coquille, dialogues), coquille.Document!.DerniereErreur?.Message);
        Assert.Equal("abc", Tf(coquille).Commune.Taux.Texte);
        Assert.True(Tf(coquille).Commune.Taux.HasErreur);
        Assert.Empty(dialogues.Erreurs);
    }

    [Theory]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{\"revenuNet\":4000}}")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{},\"locationMeublee\":{\"biens\":[{\"bonus\":\"x\"}]}}")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"locationMeublee\":{}}")]
    [InlineData("{\"contenu\":2,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{}}")]
    [InlineData("{\"contenu\":4,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{}}")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{},\"taxeFonciere\":{}}")]
    [InlineData("{\"contenu\":3,\"millesime\":2025,\"champs\":{\"1AJ\":\"1\"},\"taxeFonciere\":{},\"inconnue\":{}}")]
    public async Task Un_contenu_refuse_ne_modifie_ni_l_IR_ni_le_LMNP_ni_la_taxe_fonciere(string json)
    {
        var compte = new CompteSimule("alice");
        var (coquille, _, dialogues, _) = Nouvelle(AvecContenu(json, compte), compte);
        Outils.Remplir(coquille.Ir, ("1AJ", "777"));
        OutilsLmnp.BienE3(Lmnp(coquille));
        OutilsTaxeFonciere.Remplir(Tf(coquille));
        var lmnp = Lmnp(coquille).EcrireSection()!.ToJsonString();
        var tf = Tf(coquille).EcrireSection()!.ToJsonString();
        dialogues.Confirmations.Enqueue(true);
        Assert.False(await Ouvrir(coquille, dialogues));
        Assert.Equal(MotifErreur.ContenuInvalide, coquille.Document!.DerniereErreur!.Motif);
        Assert.Equal("777", coquille.Ir.Formulaire["1AJ"].Texte);
        Assert.Equal(lmnp, Lmnp(coquille).EcrireSection()!.ToJsonString());
        Assert.Equal(tf, Tf(coquille).EcrireSection()!.ToJsonString());
        Assert.Single(dialogues.Erreurs);
    }

    [Fact]
    public void La_bascule_entre_modules_ne_perd_rien_et_garde_la_meme_instance()
    {
        var (coquille, _, _, _) = Nouvelle();
        var tf = Tf(coquille);
        Outils.Remplir(coquille.Ir, ("1AJ", "30000"));
        OutilsTaxeFonciere.Remplir(tf);
        tf.CasParticuliersOuverts = true;
        tf.SelectionnerAide(tf.Commune.Taux);
        var section = tf.EcrireSection()!.ToJsonString();
        var total = tf.Resultat!.Total;
        var lignes = tf.LignesControle;
        var modifie = coquille.Document!.Modifie;
        foreach (var module in new[] { coquille.Modules[0], coquille.Modules[1], coquille.Modules[2], coquille.Modules[0], coquille.Modules[2] })
        {
            coquille.ModuleActif = module;
            Assert.Same(tf, coquille.Modules[2]);
            Assert.Equal(section, tf.EcrireSection()!.ToJsonString());
            Assert.Equal(total, tf.Resultat!.Total);
            Assert.Same(lignes, tf.LignesControle);
            Assert.True(tf.CasParticuliersOuverts);
            Assert.Same(tf.Commune.Taux, tf.EntreeAideSelectionnee);
            Assert.Equal(modifie, coquille.Document.Modifie);
        }

        Assert.Equal("30000", coquille.Ir.Formulaire["1AJ"].Texte);
    }

    [Fact]
    public async Task Importer_une_declaration_laisse_le_module_taxe_fonciere_intact()
    {
        var (coquille, stockage, dialogues, _) = Nouvelle();
        OutilsTaxeFonciere.Remplir(Tf(coquille));
        stockage.Fichiers["/memoire/Documents/decl.pdf"] = ImpotSource.Presentation.Tests.Import.PdfDeTest.DeclarationStandard();
        coquille.Document!.Analyseur = (_, _) => ImpotSource.Presentation.Import.ResultatAnalyse.Reussi(new ImpotSource.Presentation.Import.ImportDeclaration(
            2025, false, [new ImpotSource.Presentation.Import.LigneImport("Situation", "Situation de famille", "M", ImpotSource.Presentation.Import.StatutImport.Repris, null)]));
        dialogues.FichiersPdf.Enqueue("/memoire/Documents/decl.pdf");
        dialogues.Revues.Enqueue(true);
        Assert.True(await coquille.Document.ImporterDeclarationAsync(), coquille.Document.DerniereErreurImport?.Message);
        // J54 (D73) : la déclaration complète le foyer ; la section du module Taxe foncière n'est pas touchée (avant J54, elle était remise à vide).
        Assert.False(Tf(coquille).EstVide);
        Assert.True(coquille.Document.Modifie);
    }
}

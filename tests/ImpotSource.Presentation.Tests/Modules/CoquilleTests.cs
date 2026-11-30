using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Coquille à modules (D40, J14) : liste ordonnée, module actif, bascule sans perte, modules « à venir » sans effet sur le foyer, fichier du foyer inchangé (contenu 1,
/// octet pour octet) et ouvert indifféremment par 0.13.x et 0.14.0. Foyers fictifs seulement (golden J8, saisies de test).
/// </summary>
public class CoquilleTests
{
    private const string Chemin = "/memoire/Documents/foyer.impotsource";

    // Contenu JSON v1 tel qu'écrit par 0.13.6 (D28) : figé, ne pas modifier. Foyer fictif.
    private const string ContenuV013 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"Situation\":\"M\"}}";

    private static Coquille Nouvelle(Func<ImpotSource.Optimiseur.EntreeOptimisation, ImpotSource.Core.ParametresFoyer, ImpotSource.Optimiseur.ResultatOptimisation>? optimiser = null) =>
        new(optimiser is null ? new MainViewModel(Outils.Parametres) : new MainViewModel(Outils.Parametres, optimiser));

    private static (Coquille Coquille, StockageMemoire Stockage, DialoguesScriptes Dialogues, CompteSimule Compte) AvecDocument(Coquille coquille, StockageMemoire? stockage = null, CompteSimule? compte = null)
    {
        stockage ??= new StockageMemoire();
        compte ??= new CompteSimule("alice");
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        return (coquille, stockage, dialogues, compte);
    }

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    [Fact]
    public void La_liste_des_modules_est_ordonnee_IR_LMNP_taxe_fonciere()
    {
        var coquille = Nouvelle();
        Assert.Equal(["ir", "lmnp", "taxe-fonciere"], coquille.Modules.Select(m => m.Identifiant).ToArray());
        Assert.Equal(["Impôt sur le revenu", "Location meublée (LMNP)", "Taxe foncière"], coquille.Modules.Select(m => m.Nom).ToArray());
        Assert.Equal([EtatModule.Disponible, EtatModule.AVenir, EtatModule.AVenir], coquille.Modules.Select(m => m.Etat).ToArray());
        Assert.Equal([false, true, true], coquille.Modules.Select(m => m.EstAVenir).ToArray());
        Assert.All(coquille.Modules, m => Assert.Null(m.Icone));
        Assert.All(coquille.Modules.Where(m => m.EstAVenir), m => Assert.False(string.IsNullOrWhiteSpace(m.Mention)));
        Assert.True(string.IsNullOrEmpty(coquille.Modules[0].Mention));
        Assert.IsType<ModuleIr>(coquille.Modules[0]);
        Assert.IsType<ModuleLmnp>(coquille.Modules[1]);
        Assert.IsType<ModuleTaxeFonciere>(coquille.Modules[2]);
    }

    [Fact]
    public void Les_mentions_des_modules_a_venir_suivent_D40()
    {
        var coquille = Nouvelle();
        Assert.Contains("à venir", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.Contains("aucune saisie ni aucun calcul", coquille.Modules[1].Mention, StringComparison.Ordinal);
        // J15 (D42) : les cases LMNP se saisissent dans le module IR ; ce module garde le calcul du résultat (recettes, charges, amortissements) pour l'étape 2 (D41).
        Assert.Contains("module Impôt sur le revenu", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.Contains("Location meublée (LMNP)", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.Contains("recettes, charges, amortissements", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.Contains("viendra dans ce module", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.DoesNotContain("ne sont pas pris en compte", coquille.Modules[1].Mention, StringComparison.Ordinal);
        Assert.Contains("hors du périmètre", coquille.Modules[2].Mention, StringComparison.Ordinal);
        Assert.Contains("aucune saisie ni aucun calcul", coquille.Modules[2].Mention, StringComparison.Ordinal);
    }

    [Fact]
    public void L_IR_est_actif_au_demarrage_et_sa_vue_est_le_ViewModel_de_l_IR()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        Assert.Same(coquille.Modules[0], coquille.ModuleActif);
        Assert.Same(vm, coquille.Modules[0].Vue);
        Assert.Same(vm, coquille.Ir);
    }

    [Fact]
    public void L_en_tete_commun_porte_nom_version_millesime_et_mention_legale()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        Assert.Equal(InformationsApplication.Nom, coquille.NomApplication);
        Assert.Equal(InformationsApplication.Version, coquille.Version);
        Assert.Equal(InformationsApplication.Nom + " " + InformationsApplication.Version, coquille.NomEtVersion);
        Assert.Equal(vm.Millesime, coquille.Millesime);
        Assert.Equal("Revenus 2025 — imposition 2026", coquille.Millesime);
        Assert.Equal(vm.MentionLegale, coquille.MentionLegale);
        Assert.False(string.IsNullOrWhiteSpace(coquille.MentionLegale));
        Assert.Same(vm.APropos, coquille.APropos);
    }

    [Fact]
    public void La_version_est_0_15_0()
    {
        Assert.Equal("0.15.0", InformationsApplication.Version);
    }

    [Fact]
    public void Changer_de_module_actif_notifie_et_refuse_un_module_etranger()
    {
        var coquille = Nouvelle();
        var notifies = new List<string?>();
        coquille.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        coquille.ModuleActif = coquille.Modules[1];
        Assert.Same(coquille.Modules[1], coquille.ModuleActif);
        Assert.Contains(nameof(Coquille.ModuleActif), notifies);

        notifies.Clear();
        coquille.ModuleActif = coquille.Modules[1];
        Assert.Empty(notifies);

        Assert.Throws<ArgumentException>(() => coquille.ModuleActif = new ModuleLmnp());
        coquille.ModuleActif = null!;
        Assert.Same(coquille.Modules[1], coquille.ModuleActif);
    }

    [Fact]
    public void Le_document_et_le_titre_sont_delegues_au_ViewModel_de_l_IR_et_relayes()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var notifies = new List<string?>();
        coquille.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        Assert.Null(coquille.Document);
        Assert.Equal(vm.TitreFenetre, coquille.TitreFenetre);

        var document = coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), new DialoguesScriptes());
        Assert.Same(document, coquille.Document);
        Assert.Same(vm.Document, coquille.Document);
        Assert.Contains(nameof(Coquille.Document), notifies);
        Assert.Equal(vm.TitreFenetre, coquille.TitreFenetre);
        Assert.StartsWith("Sans titre — ", coquille.TitreFenetre, StringComparison.Ordinal);

        notifies.Clear();
        Outils.Remplir(vm, ("0DA", "1985"));
        Assert.Contains(nameof(Coquille.TitreFenetre), notifies);
        Assert.StartsWith("Sans titre* — ", coquille.TitreFenetre, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), new DialoguesScriptes()));
    }

    [Fact]
    public async Task La_bascule_IR_LMNP_TF_IR_ne_perd_aucune_saisie_ni_le_resultat_ni_l_etat_du_document()
    {
        var coquille = Nouvelle();
        var (_, stockage, dialogues, _) = AvecDocument(coquille);
        var vm = coquille.Ir;
        Outils.Remplir(vm, ("Situation", "C"), ("0DA", "1985"), ("1AJ", "196472"));
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync());
        Outils.Remplir(vm, ("1AJ", "50000"));
        Assert.True(coquille.Document.Modifie);

        var textes = Textes(vm);
        var lignes = vm.Lignes;
        var trace = vm.Trace;
        var titre = coquille.TitreFenetre;
        var contenu = ContenuFoyer.Serialiser(vm.Formulaire);

        foreach (var module in new[] { coquille.Modules[1], coquille.Modules[2], coquille.Modules[0] })
        {
            coquille.ModuleActif = module;
            Assert.Equal(textes, Textes(vm));
            Assert.Equal(EtatCalcul.Calcule, vm.Etat);
            Assert.Same(lignes, vm.Lignes);
            Assert.Same(trace, vm.Trace);
            Assert.True(coquille.Document.Modifie);
            Assert.Equal(Chemin, coquille.Document.CheminCourant);
            Assert.Equal(titre, coquille.TitreFenetre);
            Assert.Equal(contenu, ContenuFoyer.Serialiser(vm.Formulaire));
        }

        Assert.Same(vm, coquille.Ir);
        Assert.Same(coquille.Modules[0], coquille.ModuleActif);
        Assert.Equal(1, stockage.Ecritures);
    }

    [Fact]
    public void Activer_un_module_a_venir_ne_modifie_ni_le_foyer_ni_le_resultat_ni_l_etat_modifie_et_ne_recalcule_pas()
    {
        var recalculs = 0;
        var coquille = Nouvelle((entree, parametres) =>
        {
            recalculs++;
            return ImpotSource.Optimiseur.Optimiseur.Optimiser(entree, parametres);
        });
        AvecDocument(coquille);
        var vm = coquille.Ir;
        Outils.Remplir(vm, ("Situation", "C"), ("0DA", "1985"), ("1AJ", "196472"));
        var avant = ContenuFoyer.Serialiser(vm.Formulaire);
        var lignes = vm.Lignes;
        var etat = vm.Etat;
        var modifie = coquille.Document!.Modifie;
        var appels = recalculs;
        Assert.True(appels > 0);
        Assert.True(modifie);

        foreach (var module in coquille.Modules.Where(m => m.EstAVenir))
        {
            coquille.ModuleActif = module;
            Assert.Equal(avant, ContenuFoyer.Serialiser(vm.Formulaire));
            Assert.Same(lignes, vm.Lignes);
            Assert.Equal(etat, vm.Etat);
            Assert.Equal(modifie, coquille.Document.Modifie);
            Assert.Equal(appels, recalculs);
        }
    }

    [Fact]
    public void Un_foyer_vide_reste_vide_apres_activation_des_modules_a_venir()
    {
        var coquille = Nouvelle();
        AvecDocument(coquille);
        var avant = ContenuFoyer.Serialiser(coquille.Ir.Formulaire);
        Assert.Equal("{\"contenu\":1,\"millesime\":2025,\"champs\":{}}", System.Text.Encoding.UTF8.GetString(avant));
        coquille.ModuleActif = coquille.Modules[1];
        coquille.ModuleActif = coquille.Modules[2];
        Assert.Equal(avant, ContenuFoyer.Serialiser(coquille.Ir.Formulaire));
        Assert.False(coquille.Document!.Modifie);
    }

    private static async Task<byte[]> EnregistrerPuisLire(Coquille coquille, StockageMemoire stockage, DialoguesScriptes dialogues)
    {
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync(), coquille.Document.DerniereErreur?.Message);
        return stockage.Fichiers[Chemin];
    }

    [Fact]
    public async Task Un_fichier_ecrit_par_0_13_6_se_rouvre_en_0_14_0_et_la_serialisation_redonne_les_memes_octets()
    {
        var octetsV013 = System.Text.Encoding.UTF8.GetBytes(ContenuV013);
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(octetsV013, ProtectionDocument.Compte(), compte);

        var coquille = Nouvelle();
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await coquille.Document!.OuvrirAsync(), coquille.Document.DerniereErreur?.Message);

        var vm = coquille.Ir;
        Assert.Equal("M", vm.Formulaire["Situation"].Texte);
        Assert.Equal("1980", vm.Formulaire["0DA"].Texte);
        Assert.Equal("1982", vm.Formulaire["0DB"].Texte);
        Assert.Equal("30000", vm.Formulaire["1AJ"].Texte);
        Assert.Equal(EtatCalcul.Calcule, vm.Etat);
        Assert.False(coquille.Document.Modifie);

        // Résultat attendu : celui du ViewModel de l'IR seul, rejoué sur la même saisie.
        var temoin = Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        Assert.Equal(temoin.Lignes, vm.Lignes);
        Assert.Equal(temoin.Trace, vm.Trace);

        Assert.Equal(octetsV013, ContenuFoyer.Serialiser(vm.Formulaire));
        Assert.Equal(ContenuV013, System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(vm.Formulaire)));

        // Réécrit par 0.14.0 puis rouvert par le chiffrement : le contenu en clair est exactement celui de 0.13.6.
        var ecrit = await EnregistrerPuisLire(coquille, stockage, dialogues);
        var ouvert = FormatFichier.Ouvrir(FormatFichier.Analyser(ecrit), compte);
        Assert.Equal(octetsV013, ouvert.Contenu);
    }

    // Contenu JSON v1 tel qu'écrit par 0.14.0 (D40 : octet pour octet celui de 0.13.6) : figé, ne pas modifier. Foyer fictif.
    private const string ContenuV014 = "{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"Situation\":\"M\"}}";

    [Fact]
    public async Task Un_fichier_ecrit_par_0_14_0_se_rouvre_en_0_15_0_sans_cases_LMNP_et_la_serialisation_redonne_les_memes_octets()
    {
        var octets = System.Text.Encoding.UTF8.GetBytes(ContenuV014);
        var compte = new CompteSimule("alice");
        var stockage = new StockageMemoire();
        stockage.Fichiers[Chemin] = FormatFichier.Ecrire(octets, ProtectionDocument.Compte(), compte);

        var coquille = Nouvelle();
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await coquille.Document!.OuvrirAsync(), coquille.Document.DerniereErreur?.Message);

        var vm = coquille.Ir;
        Assert.Equal(EtatCalcul.Calcule, vm.Etat);
        Assert.Equal("30000", vm.Formulaire["1AJ"].Texte);
        Assert.All(vm.SectionLocationMeublee.Champs, c => Assert.Equal(string.Empty, c.Texte));
        Assert.Null(vm.Lmnp);
        Assert.False(coquille.Document.Modifie);
        Assert.Equal(octets, ContenuFoyer.Serialiser(vm.Formulaire));
        Assert.StartsWith("{\"contenu\":1,", System.Text.Encoding.UTF8.GetString(ContenuFoyer.Serialiser(vm.Formulaire)), StringComparison.Ordinal);
    }

    private static readonly string[] CasesLmnpSaisissables =
    [
        .. new[] { "G", "H", "I", "J", "K", "L", "A", "M", "Y" }.SelectMany(s => new[] { "5N" + s, "5O" + s, "5P" + s }),
        "5WE", "5XE", "5YE", "5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ",
    ];

    [Fact]
    public async Task Enregistrer_puis_rouvrir_un_foyer_LMNP_restitue_toutes_les_cases_et_le_contenu_reste_en_version_1()
    {
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        using (vm.GrouperModifications())
        {
            for (var i = 0; i < CasesLmnpSaisissables.Length; i++)
            {
                vm.Formulaire[CasesLmnpSaisissables[i]].Texte = (100 * (i + 1)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        Assert.True(vm.EstCalcule, vm.MessageEtat);
        Assert.NotNull(vm.Lmnp);
        var contenu = ContenuFoyer.Serialiser(vm.Formulaire);
        var json = System.Text.Encoding.UTF8.GetString(contenu);
        Assert.StartsWith("{\"contenu\":1,\"millesime\":2025,\"champs\":{", json, StringComparison.Ordinal);
        Assert.All(CasesLmnpSaisissables, c => Assert.Contains("\"" + c + "\":\"", json, StringComparison.Ordinal));

        var coquille = new Coquille(vm);
        var (_, stockage, dialogues, compte) = AvecDocument(coquille);
        var ecrit = await EnregistrerPuisLire(coquille, stockage, dialogues);
        Assert.Equal(contenu, FormatFichier.Ouvrir(FormatFichier.Analyser(ecrit), compte).Contenu);

        var neuve = Nouvelle();
        var dialoguesNeuve = new DialoguesScriptes();
        neuve.AttacherDocument(stockage, compte, dialoguesNeuve);
        dialoguesNeuve.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await neuve.Document!.OuvrirAsync(), neuve.Document.DerniereErreur?.Message);

        Assert.Equal(Textes(vm), Textes(neuve.Ir));
        Assert.Equal(contenu, ContenuFoyer.Serialiser(neuve.Ir.Formulaire));
        Assert.Equal(vm.Lignes, neuve.Ir.Lignes);
        Assert.Equal(vm.Lmnp!.Resultat, neuve.Ir.Lmnp!.Resultat);
        Assert.Equal(vm.Lmnp.Reports, neuve.Ir.Lmnp.Reports);
        Assert.Equal(vm.Lmnp.Alertes, neuve.Ir.Lmnp.Alertes);
    }

    [Fact]
    public async Task Une_case_de_source_etrangere_enregistree_se_rouvre_et_le_refus_du_moteur_est_restitue()
    {
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "C"), ("0DA", "1980"), ("1AJ", "30000"), ("5EY", "500"));
        Assert.Equal(EtatCalcul.Refuse, vm.Etat);
        var coquille = new Coquille(vm);
        var (_, stockage, dialogues, compte) = AvecDocument(coquille);
        await EnregistrerPuisLire(coquille, stockage, dialogues);

        var neuve = Nouvelle();
        var dialoguesNeuve = new DialoguesScriptes();
        neuve.AttacherDocument(stockage, compte, dialoguesNeuve);
        dialoguesNeuve.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await neuve.Document!.OuvrirAsync(), neuve.Document.DerniereErreur?.Message);

        Assert.Equal("500", neuve.Ir.Formulaire["5EY"].Texte);
        Assert.Equal(EtatCalcul.Refuse, neuve.Ir.Etat);
        Assert.Equal(vm.MessageRefus, neuve.Ir.MessageRefus);
    }

    private static List<string> CasRejouables()
    {
        var cas = new List<string>();
        foreach (var fichier in Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            var nom = Path.GetFileNameWithoutExtension(fichier)["simulateur-j8-".Length..];
            using var document = GoldenViewModelTests.Lire(nom);
            if (GoldenViewModelTests.AAnnees(document.RootElement.GetProperty("Saisie")))
            {
                cas.Add(nom);
            }
        }

        return cas;
    }

    public static TheoryData<string> Rejouables => new(CasRejouables());

    [Theory]
    [MemberData(nameof(Rejouables))]
    public async Task Enregistrer_puis_rouvrir_via_la_coquille_donne_un_contenu_et_un_resultat_identiques_sur_chaque_golden(string cas)
    {
        using var golden = GoldenViewModelTests.Lire(cas);
        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var vm = GoldenViewModelTests.Rejouer(golden.RootElement.GetProperty("Saisie"));
        var contenuAvant = ContenuFoyer.Serialiser(vm.Formulaire);

        var coquille = new Coquille(vm);
        var (_, stockage, dialogues, compte) = AvecDocument(coquille);
        coquille.ModuleActif = coquille.Modules[1];
        var ecrit = await EnregistrerPuisLire(coquille, stockage, dialogues);
        Assert.Equal(contenuAvant, FormatFichier.Ouvrir(FormatFichier.Analyser(ecrit), compte).Contenu);

        var neuve = Nouvelle();
        var dialoguesNeuve = new DialoguesScriptes();
        neuve.AttacherDocument(stockage, compte, dialoguesNeuve);
        dialoguesNeuve.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await neuve.Document!.OuvrirAsync(), neuve.Document.DerniereErreur?.Message);

        Assert.Equal(contenuAvant, ContenuFoyer.Serialiser(neuve.Ir.Formulaire));
        Assert.Equal(Textes(vm), Textes(neuve.Ir));
        Assert.Equal(vm.Etat, neuve.Ir.Etat);
        Assert.Equal(vm.Lignes, neuve.Ir.Lignes);
        Assert.Equal(vm.Trace, neuve.Ir.Trace);
        Assert.False(neuve.Document.Modifie);
    }
}

using System.ComponentModel;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Bascule parcours / vue experte du module IR (D50, J29) et confirmation d'effacement par les dialogues de la coquille ; fichier du foyer sans champ nouveau.</summary>
public class ModuleIrParcoursTests
{
    private const string Chemin = "/memoire/Documents/foyer.impotsource";

    private static ModuleIr Module(out MainViewModel vm)
    {
        vm = new MainViewModel(Outils.Parametres);
        return new ModuleIr(vm);
    }

    [Fact]
    public void Le_module_expose_le_parcours_construit_sur_le_formulaire_de_l_IR_avec_l_annee_et_le_taux_du_millesime()
    {
        var m = Module(out var vm);
        Assert.Same(vm.Formulaire, m.Parcours.Formulaire);
        Assert.Contains("1er janvier 2025", m.Parcours["F1"].Aide, StringComparison.Ordinal);
        Assert.Contains(Formats.Pourcentage(10m), m.Parcours["R2v"].Aide, StringComparison.Ordinal);
        Assert.Equal(10m, vm.TauxDeductionForfaitairePourcent);
        Assert.Same(vm, m.Vue);
        Assert.Same(vm, m.ViewModel);
    }

    [Fact]
    public void Le_parcours_est_la_vue_active_au_demarrage()
    {
        var m = Module(out _);
        Assert.True(m.VueParcoursActive);
        Assert.False(m.VueExperteActive);
        Assert.Equal("Afficher _toutes les cases", m.LibelleBascule);
    }

    [Fact]
    public void La_bascule_dans_les_deux_sens_change_la_vue_le_libelle_et_notifie_sans_toucher_la_saisie()
    {
        var m = Module(out var vm);
        Outils.Remplir(vm, ("0DA", "1985"), ("1AJ", "30000"));
        var avant = OutilsParcours.Textes(vm.Formulaire);
        var lignes = vm.Lignes;
        var noms = new List<string?>();
        ((INotifyPropertyChanged)m).PropertyChanged += (_, e) => noms.Add(e.PropertyName);

        m.BasculerVersVueExperte();
        Assert.False(m.VueParcoursActive);
        Assert.True(m.VueExperteActive);
        Assert.Equal("Revenir aux _questions", m.LibelleBascule);
        Assert.Contains(nameof(ModuleIr.VueParcoursActive), noms);
        Assert.Contains(nameof(ModuleIr.LibelleBascule), noms);
        noms.Clear();
        m.BasculerVersVueExperte();
        Assert.Empty(noms);

        m.BasculerVersParcours();
        Assert.True(m.VueParcoursActive);
        Assert.Equal("Afficher _toutes les cases", m.LibelleBascule);
        Assert.Contains(nameof(ModuleIr.VueExperteActive), noms);
        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
        Assert.Same(lignes, vm.Lignes);
    }

    [Fact]
    public void Changer_de_module_puis_revenir_conserve_la_vue_active_pendant_la_session()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var ir = (ModuleIr)coquille.Modules[0];
        ir.BasculerVersVueExperte();
        coquille.ModuleActif = coquille.Modules[1];
        coquille.ModuleActif = coquille.Modules[2];
        coquille.ModuleActif = ir;
        Assert.False(ir.VueParcoursActive);
        ir.BasculerVersParcours();
        coquille.ModuleActif = coquille.Modules[1];
        coquille.ModuleActif = ir;
        Assert.True(ir.VueParcoursActive);
    }

    [Fact]
    public void Une_nouvelle_coquille_redemarre_sur_le_parcours_la_vue_n_est_jamais_memorisee()
    {
        var premiere = new Coquille(new MainViewModel(Outils.Parametres));
        ((ModuleIr)premiere.Modules[0]).BasculerVersVueExperte();
        var seconde = new Coquille(new MainViewModel(Outils.Parametres));
        Assert.True(((ModuleIr)seconde.Modules[0]).VueParcoursActive);
    }

    [Fact]
    public async Task Ouvrir_enregistrer_et_importer_ne_changent_pas_la_vue_active()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var ir = (ModuleIr)coquille.Modules[0];
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        ir.Parcours["F2"].Reponse = "1985";

        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync(), coquille.Document.DerniereErreur?.Message);
        Assert.True(ir.VueParcoursActive);

        ir.BasculerVersVueExperte();
        dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await coquille.Document.OuvrirAsync(), coquille.Document.DerniereErreur?.Message);
        Assert.False(ir.VueParcoursActive);
        Assert.Equal("1985", ir.Parcours["F2"].Reponse);

        dialogues.FichiersPdf.Enqueue(null);
        await coquille.Document.ImporterDeclarationAsync();
        Assert.False(ir.VueParcoursActive);
    }

    [Fact]
    public async Task Un_fichier_ecrit_depuis_le_parcours_est_identique_a_celui_de_la_vue_experte_et_s_ouvre_en_reponses_deduites_des_cases()
    {
        var stockage = new StockageMemoire();
        var compte = new CompteSimule("alice");

        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, compte, dialogues);
        var parcours = ((ModuleIr)coquille.Modules[0]).Parcours;
        parcours["F1"].Reponse = "M";
        parcours["F2"].Reponse = "1980";
        parcours["F3"].Reponse = "1982";
        parcours["R1"].Reponse = "oui";
        parcours["R1a"].Reponse = "30000";
        parcours["R3"].Reponse = "oui";
        parcours["P2"].Reponse = "oui";
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync(), coquille.Document.DerniereErreur?.Message);
        var clair = FormatFichier.Ouvrir(FormatFichier.Analyser(stockage.Fichiers[Chemin]), compte).Contenu;

        var temoin = Outils.Remplir(new MainViewModel(Outils.Parametres), ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        Assert.Equal(ContenuFoyer.Serialiser(temoin.Formulaire), clair);
        Assert.Equal("{\"contenu\":1,\"millesime\":2025,\"champs\":{\"0DA\":\"1980\",\"0DB\":\"1982\",\"1AJ\":\"30000\",\"Situation\":\"M\"}}", System.Text.Encoding.UTF8.GetString(clair));

        // Ouverture : les réponses sont déduites des cases ; l'état de session (portes « oui » sans case) n'est pas enregistré.
        var autre = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues2 = new DialoguesScriptes();
        autre.AttacherDocument(stockage, compte, dialogues2);
        dialogues2.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await autre.Document!.OuvrirAsync(), autre.Document.DerniereErreur?.Message);
        var p = ((ModuleIr)autre.Modules[0]).Parcours;
        Assert.Equal("M", p["F1"].Reponse);
        Assert.Equal("1980", p["F2"].Reponse);
        Assert.Equal("1982", p["F3"].Reponse);
        Assert.Equal("oui", p["R1"].Reponse);
        Assert.Equal("30000", p["R1a"].Reponse);
        Assert.Equal(string.Empty, p["R3"].Reponse);
        Assert.Equal(string.Empty, p["P2"].Reponse);
    }

    [Fact]
    public void La_coquille_confirme_l_effacement_d_une_porte_par_les_dialogues_attaches_accepte()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        var p = ((ModuleIr)coquille.Modules[0]).Parcours;
        p["R1a"].Reponse = "30000";
        dialogues.ConfirmationsEffacementParcours.Enqueue(true);
        p["R1"].Reponse = "non";
        Assert.True(coquille.Ir.Formulaire["1AJ"].EstVide);
        var presente = Assert.Single(dialogues.EffacementsParcoursPresentes);
        Assert.Equal([("1AJ", "30000", string.Empty)], presente.Select(c => (c.Code, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.Equal(["effacementParcours"], dialogues.Journal.ToArray());
    }

    [Fact]
    public void La_coquille_ne_change_rien_si_l_utilisateur_refuse()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        var p = ((ModuleIr)coquille.Modules[0]).Parcours;
        p["R1a"].Reponse = "30000";
        dialogues.ConfirmationsEffacementParcours.Enqueue(false);
        p["R1"].Reponse = "non";
        Assert.Equal("30000", coquille.Ir.Formulaire["1AJ"].Texte);
        Assert.Equal("oui", p["R1"].Reponse);
    }

    [Fact]
    public void La_coquille_sans_dialogues_attaches_ne_change_rien()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var p = ((ModuleIr)coquille.Modules[0]).Parcours;
        p["R1a"].Reponse = "30000";
        p["R1"].Reponse = "non";
        Assert.Equal("30000", coquille.Ir.Formulaire["1AJ"].Texte);
        Assert.Equal("oui", p["R1"].Reponse);
    }
}

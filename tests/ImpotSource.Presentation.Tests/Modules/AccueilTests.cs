using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Accueil;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Exemples;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Page d'accueil par tâches (J47, D60 arbitrage 2 (a), cadrage § 3.2 variante A) : accueil actif au démarrage, six tâches, quatre étapes conseillées dont l'état est LU sur l'existant (jamais de calcul), navigation. Foyers fictifs seulement.
/// </summary>
public class AccueilTests
{
    private static (Coquille Coquille, DialoguesScriptes Dialogues) Nouvelle(Func<ImpotSource.Optimiseur.EntreeOptimisation, ImpotSource.Core.ParametresFoyer, ImpotSource.Optimiseur.ResultatOptimisation>? optimiser = null)
    {
        var coquille = new Coquille(optimiser is null ? new MainViewModel(Outils.Parametres) : new MainViewModel(Outils.Parametres, optimiser));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        return (coquille, dialogues);
    }

    private static ModuleIr Ir(Coquille c) => (ModuleIr)c.Modules[0];

    private static ModuleLmnp Lmnp(Coquille c) => (ModuleLmnp)c.Modules[1];

    private static ModuleTaxeFonciere Tf(Coquille c) => (ModuleTaxeFonciere)c.Modules[2];

    private static EtatEtape[] Etats(Coquille c) => c.Accueil.Etapes.Select(e => e.Etat).ToArray();

    // ---- Démarrage et barre latérale -------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void L_accueil_est_actif_au_demarrage_et_son_ViewModel_est_sa_vue()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        Assert.Same(coquille.Accueil, coquille.ModuleActif);
        Assert.Same(coquille.Accueil, coquille.Accueil.Vue);
        Assert.Equal("accueil", coquille.Accueil.Identifiant);
        Assert.Equal("Accueil", coquille.Accueil.Nom);
        Assert.Equal(EtatModule.Disponible, coquille.Accueil.Etat);
        Assert.False(coquille.Accueil.EstAVenir);
        Assert.Null(coquille.Accueil.Icone);
        Assert.Equal("Disponible", coquille.Accueil.EtatAffiche);
        Assert.Equal(string.Empty, coquille.Accueil.Mention);
    }

    [Fact]
    public void La_barre_laterale_est_Accueil_IR_LMNP_taxe_fonciere_et_Modules_reste_a_trois_elements()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        Assert.Equal(["accueil", "ir", "lmnp", "taxe-fonciere"], coquille.ElementsBarre.Select(m => m.Identifiant).ToArray());
        Assert.Same(coquille.Accueil, coquille.ElementsBarre[0]);
        Assert.Equal(["ir", "lmnp", "taxe-fonciere"], coquille.Modules.Select(m => m.Identifiant).ToArray());
        Assert.Equal(3, coquille.Modules.Count);
    }

    [Fact]
    public void Le_module_actif_accepte_l_accueil_et_refuse_un_element_etranger()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        coquille.ModuleActif = coquille.Modules[1];
        coquille.ModuleActif = coquille.Accueil;
        Assert.Same(coquille.Accueil, coquille.ModuleActif);
        Assert.Throws<ArgumentException>(() => coquille.ModuleActif = new ModuleLmnp());
        Assert.Same(coquille.Accueil, coquille.ModuleActif);
    }

    // ---- Tâches ----------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Six_taches_dans_l_ordre_du_cadrage_avec_une_seule_action_principale()
    {
        var taches = new Coquille(new MainViewModel(Outils.Parametres)).Accueil.Taches;
        Assert.Equal(
            ["Connaître mon impôt et mon taux", "Vérifier ma taxe foncière", "Déclarer une location meublée", "Importer mes documents", "Comparer des options", "Ouvrir un exemple"],
            taches.Select(t => t.Libelle).ToArray());
        Assert.Equal(
            [IdTache.ConnaitreImpot, IdTache.VerifierTaxeFonciere, IdTache.DeclarerLocationMeublee, IdTache.ImporterDocuments, IdTache.ComparerOptions, IdTache.OuvrirExemple],
            taches.Select(t => t.Id).ToArray());
        Assert.Equal([IdTache.ConnaitreImpot], taches.Where(t => t.EstPrincipale).Select(t => t.Id).ToArray());
    }

    [Fact]
    public void Chaque_tache_a_une_touche_d_acces_distincte_qui_est_une_lettre_de_son_libelle()
    {
        var taches = new Coquille(new MainViewModel(Outils.Parametres)).Accueil.Taches;
        Assert.Equal(['I', 'T', 'L', 'D', 'C', 'E'], taches.Select(t => t.Touche).ToArray());
        foreach (var t in taches)
        {
            Assert.Equal(1, t.LibelleAvecTouche.Count(c => c == '_'));
            Assert.Equal(t.Libelle, t.LibelleAvecTouche.Replace("_", string.Empty, StringComparison.Ordinal));
            var i = t.LibelleAvecTouche.IndexOf('_', StringComparison.Ordinal);
            Assert.Equal(char.ToUpperInvariant(t.Touche), char.ToUpperInvariant(t.LibelleAvecTouche[i + 1]));
        }
    }

    [Theory]
    [InlineData(IdTache.ConnaitreImpot, 0, true)]
    [InlineData(IdTache.VerifierTaxeFonciere, 2, true)]
    [InlineData(IdTache.DeclarerLocationMeublee, 1, true)]
    public void Une_tache_de_calcul_active_son_module_sur_le_parcours_par_questions(IdTache tache, int indexModule, bool parcours)
    {
        var (coquille, _) = Nouvelle();
        // Le module est d'abord mis sur la vue experte : la tâche doit le ramener au parcours.
        switch (coquille.Modules[indexModule])
        {
            case ModuleIr ir: ir.BasculerVersVueExperte(); break;
            case ModuleLmnp lmnp: lmnp.BasculerVersVueExperte(); break;
            case ModuleTaxeFonciere tf: tf.BasculerVersVueExperte(); break;
        }

        Assert.Equal(SuiteTache.Aucune, coquille.OuvrirTache(tache));
        Assert.Same(coquille.Modules[indexModule], coquille.ModuleActif);
        var vueParcours = coquille.Modules[indexModule] switch { ModuleIr ir => ir.VueParcoursActive, ModuleLmnp lmnp => lmnp.VueParcoursActive, ModuleTaxeFonciere tf => tf.VueParcoursActive, _ => false };
        Assert.Equal(parcours, vueParcours);
    }

    [Fact]
    public void Comparer_des_options_ouvre_la_vue_experte_de_l_IR_sur_l_onglet_Variantes()
    {
        var (coquille, _) = Nouvelle();
        Assert.Equal(SuiteTache.Aucune, coquille.OuvrirTache(IdTache.ComparerOptions));
        Assert.Same(coquille.Modules[0], coquille.ModuleActif);
        Assert.True(Ir(coquille).VueExperteActive);
        Assert.Equal("Variantes", coquille.Ir.OngletActif);
        Assert.Equal(MainViewModel.OngletVariantes, coquille.Ir.OngletActif);
    }

    [Fact]
    public void Importer_mes_documents_n_ouvre_aucun_selecteur_ne_change_pas_de_module_et_deplie_la_liste_des_quatre_emplacements()
    {
        var (coquille, dialogues) = Nouvelle();
        Assert.False(coquille.Accueil.ImportsAffiches);
        Assert.Equal(SuiteTache.Aucune, coquille.OuvrirTache(IdTache.ImporterDocuments));
        Assert.Same(coquille.Accueil, coquille.ModuleActif);
        Assert.True(coquille.Accueil.ImportsAffiches);
        Assert.Empty(dialogues.FichiersPdf);
        Assert.False(coquille.Document!.EstExemple);
        Assert.False(coquille.Document.Modifie);

        var e = coquille.Accueil.Emplacements;
        // J54 (D73) : un seul bouton pour la déclaration et l'avis d'impôt, dans le module Impôt sur le revenu (le menu Fichier mène au même chemin) ; trois emplacements, chacun mène au module dont la barre porte le bouton d'import.
        Assert.Equal(3, e.Count);
        Assert.Equal(["La déclaration de revenus ou l'avis d'impôt sur le revenu", "La liasse ou le bilan de la location meublée", "L'avis de taxe foncière"], e.Select(x => x.Document).ToArray());
        Assert.Same(coquille.Modules[0], e[0].Module);
        Assert.Contains("Importer une déclaration ou un avis d'impôt (PDF)…", e[0].Emplacement, StringComparison.Ordinal);
        Assert.Contains("module Impôt sur le revenu", e[0].Emplacement, StringComparison.Ordinal);
        Assert.DoesNotContain("crée un nouveau foyer", e[0].Emplacement, StringComparison.Ordinal);
        Assert.Same(coquille.Modules[1], e[1].Module);
        Assert.Same(coquille.Modules[2], e[2].Module);
        Assert.Equal(["Aller au module Impôt sur le revenu", "Aller au module Location meublée", "Aller au module Taxe foncière"], e.Select(x => x.LibelleAller).ToArray());
    }

    [Fact]
    public void Ouvrir_un_exemple_demande_la_fenetre_des_exemples_sans_rien_changer()
    {
        var (coquille, _) = Nouvelle();
        Assert.Equal(SuiteTache.ProposerExemples, coquille.OuvrirTache(IdTache.OuvrirExemple));
        Assert.Same(coquille.Accueil, coquille.ModuleActif);
        Assert.False(coquille.Document!.EstExemple);
    }

    [Fact]
    public void Aller_vers_un_module_l_active_et_refuse_un_module_etranger()
    {
        var (coquille, _) = Nouvelle();
        coquille.Accueil.AllerVers(coquille.Modules[2]);
        Assert.Same(coquille.Modules[2], coquille.ModuleActif);
        Assert.Throws<ArgumentException>(() => coquille.Accueil.AllerVers(new ModuleLmnp()));
    }

    [Fact]
    public void L_onglet_actif_de_la_vue_experte_part_sur_Foyer_notifie_au_changement_et_ignore_une_selection_nulle()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var notifies = new List<string?>();
        vm.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        Assert.Equal(MainViewModel.OngletFoyer, vm.OngletActif);

        vm.OngletActif = "Revenus";
        Assert.Equal("Revenus", vm.OngletActif);
        Assert.Contains(nameof(MainViewModel.OngletActif), notifies);

        notifies.Clear();
        vm.OngletActif = "Revenus";
        vm.OngletActif = null!;
        Assert.Empty(notifies);
        Assert.Equal("Revenus", vm.OngletActif);
    }

    // ---- Étapes ----------------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Quatre_etapes_dans_l_ordre_et_la_phrase_d_ordre_exacte()
    {
        var accueil = new Coquille(new MainViewModel(Outils.Parametres)).Accueil;
        Assert.Equal("Étapes conseillées", accueil.TitreEtapes);
        Assert.Equal("L'ordre est conseillé, jamais imposé.", accueil.PhraseOrdre);
        Assert.Equal([1, 2, 3, 4], accueil.Etapes.Select(e => e.Numero).ToArray());
        Assert.Equal(
            ["Importer la déclaration ou partir de zéro", "Location meublée, puis reprise dans l'impôt sur le revenu", "Impôt sur le revenu", "Taxe foncière, avec le revenu fiscal de référence repris de l'impôt sur le revenu"],
            accueil.Etapes.Select(e => e.Titre).ToArray());
        Assert.Equal(["ir", "lmnp", "ir", "taxe-fonciere"], accueil.Etapes.Select(e => e.Module.Identifiant).ToArray());
    }

    [Fact]
    public void Sur_un_foyer_vide_les_quatre_etapes_sont_a_faire_avec_leur_etat_en_toutes_lettres()
    {
        var (coquille, _) = Nouvelle();
        Assert.Equal([EtatEtape.AFaire, EtatEtape.AFaire, EtatEtape.AFaire, EtatEtape.AFaire], Etats(coquille));
        Assert.All(coquille.Accueil.Etapes, e => Assert.Equal("À faire", e.EtatAffiche));
        Assert.All(coquille.Accueil.Etapes, e => Assert.False(string.IsNullOrWhiteSpace(e.Phrase)));
        Assert.Contains("propriétaire", coquille.Accueil.Etapes[3].Phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_exemple_d_impot_rend_faites_les_etapes_1_et_3()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("couple-salarie-deux-enfants")));
        Assert.Equal(EtatEtape.Fait, Etats(banc.Coquille)[0]);
        Assert.Equal(EtatEtape.Fait, Etats(banc.Coquille)[2]);
        Assert.Equal("Fait", banc.Coquille.Accueil.Etapes[0].EtatAffiche);
        Assert.Equal(EtatEtape.AFaire, Etats(banc.Coquille)[3]);
        // IR calculé : la reprise du revenu fiscal de référence est annoncée à l'étape 4.
        Assert.Contains("revenu fiscal de référence", banc.Coquille.Accueil.Etapes[3].Phrase, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_saisie_a_la_main_rend_faite_l_etape_1_et_une_saisie_refusee_ou_incomplete_porte_la_phrase_de_l_etat()
    {
        var (coquille, _) = Nouvelle();
        Outils.Remplir(coquille.Ir, ("0DA", "1985"));
        Assert.Equal(EtatEtape.Fait, Etats(coquille)[0]);
        Assert.Equal(EtatEtape.Fait, Etats(coquille)[2]);
        Assert.Equal("Le calcul de l'impôt est à jour.", coquille.Accueil.Etapes[2].Phrase);

        // Saisie invalide : le calcul est incomplet, l'étape 3 reste à faire et reprend la phrase de l'état.
        Outils.Remplir(coquille.Ir, ("1AJ", "abc"));
        Assert.True(coquille.Ir.EstIncomplet);
        Assert.Equal(EtatEtape.AFaire, Etats(coquille)[2]);
        Assert.StartsWith("Saisie incomplète", coquille.Accueil.Etapes[2].Phrase, StringComparison.Ordinal);
        Assert.Equal(coquille.Ir.MessageEtat, coquille.Accueil.Etapes[2].Phrase);
    }

    [Fact]
    public void Un_foyer_charge_depuis_un_fichier_rend_faite_l_etape_1()
    {
        var banc = new BancExemples();
        Assert.Equal(EtatEtape.AFaire, Etats(banc.Coquille)[0]);
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("proprietaire-plus-de-75-ans")));
        Assert.Equal(EtatEtape.Fait, Etats(banc.Coquille)[0]);
        Assert.Equal(EtatEtape.Fait, Etats(banc.Coquille)[3]);
        Assert.Equal("Fait", banc.Coquille.Accueil.Etapes[3].EtatAffiche);
    }

    [Fact]
    public void La_reponse_non_a_la_question_de_la_location_meublee_rend_l_etape_2_sans_objet()
    {
        var (coquille, _) = Nouvelle();
        Ir(coquille).Parcours["M1"].Reponse = "non";
        Assert.Equal(EtatEtape.SansObjet, Etats(coquille)[1]);
        Assert.Equal("Sans objet", coquille.Accueil.Etapes[1].EtatAffiche);
    }

    [Fact]
    public void L_etape_2_est_faite_seulement_apres_la_reprise_des_cases_dans_l_IR()
    {
        var banc = new BancExemples();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("studio-meuble-premiere-annee")));
        Assert.True(Lmnp(banc.Coquille).EstCalcule);
        // Calculé, mais les cases ne sont pas encore reprises dans l'impôt sur le revenu.
        Assert.Equal(EtatEtape.AFaire, Etats(banc.Coquille)[1]);
        Lmnp(banc.Coquille).ReprendreDansIr();
        Assert.Equal(EtatEtape.Fait, Etats(banc.Coquille)[1]);
    }

    [Fact]
    public void Les_etapes_Aller_menent_au_module_de_l_etape_sans_changer_la_saisie()
    {
        var (coquille, _) = Nouvelle();
        foreach (var etape in coquille.Accueil.Etapes)
        {
            coquille.ModuleActif = coquille.Accueil;
            coquille.Accueil.AllerVers(etape.Module);
            Assert.Same(etape.Module, coquille.ModuleActif);
        }
    }

    [Fact]
    public void Les_etapes_sont_renotifiees_a_l_activation_et_quand_le_document_ou_le_resultat_changent()
    {
        var banc = new BancExemples();
        var notifies = new List<string?>();
        banc.Coquille.Accueil.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        banc.Coquille.ModuleActif = banc.Coquille.Modules[0];
        notifies.Clear();
        banc.Coquille.ModuleActif = banc.Coquille.Accueil;
        Assert.Contains(nameof(ModuleAccueil.Etapes), notifies);

        notifies.Clear();
        Assert.True(banc.Coquille.OuvrirExemple(BancExemples.Exemple("couple-salarie-deux-enfants")));
        Assert.Contains(nameof(ModuleAccueil.Etapes), notifies);
    }

    // ---- Aucun recalcul --------------------------------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Lire_les_etats_et_aller_et_venir_avec_l_accueil_ne_recalcule_rien_et_ne_modifie_pas_le_foyer()
    {
        var appels = 0;
        var (coquille, _) = Nouvelle((entree, parametres) =>
        {
            appels++;
            return ImpotSource.Optimiseur.Optimiseur.Optimiser(entree, parametres);
        });
        Outils.Remplir(coquille.Ir, ("Situation", "M"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"));
        var avant = appels;
        var textes = coquille.Ir.Formulaire.Champs.Select(c => c.Code + "=" + c.Texte).ToArray();
        var modifie = coquille.Document!.Modifie;
        var resultat = coquille.Ir.Resultat;

        for (var i = 0; i < 3; i++)
        {
            _ = coquille.Accueil.Etapes;
            _ = Etats(coquille);
            coquille.OuvrirTache(IdTache.ImporterDocuments);
            coquille.ModuleActif = coquille.Modules[1];
            coquille.ModuleActif = coquille.Modules[2];
            coquille.ModuleActif = coquille.Accueil;
        }

        Assert.Equal(avant, appels);
        Assert.Same(resultat, coquille.Ir.Resultat);
        Assert.Equal(modifie, coquille.Document.Modifie);
        Assert.Equal(textes, coquille.Ir.Formulaire.Champs.Select(c => c.Code + "=" + c.Texte).ToArray());
    }
}

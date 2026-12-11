using System.ComponentModel;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Passe B de J31 (D50) : titres d'écran, choix vide de l'occupation, gabarits par type de réponse, désignations de la confirmation (sans code de case), module Taxe foncière avec son parcours, son bloc de phrases et sa
/// bascule parcours / vue experte sur une seule saisie, confirmation branchée sur les dialogues de la coquille.
/// </summary>
public class ParcoursTfPasseBTests
{
    private const string Chemin = "/memoire/Documents/foyer.impotsource";

    [Fact]
    public void Les_titres_d_ecran_sont_ceux_du_verificateur_et_ceux_de_l_IR_pour_la_lecture_seule_et_le_glossaire()
    {
        Assert.Equal("Ce que ce parcours ne demande pas", ParcoursTaxeFonciere.TitreRenvoi);
        Assert.Equal("Saisies faites dans la vue experte", ParcoursTaxeFonciere.TitreLectureSeule);
        Assert.Equal(ParcoursIr.TitreLectureSeule, ParcoursTaxeFonciere.TitreLectureSeule);
        Assert.Equal("Glossaire", ParcoursTaxeFonciere.TitreGlossaire);
        Assert.Equal(ParcoursIr.TitreGlossaire, ParcoursTaxeFonciere.TitreGlossaire);
        Assert.Equal("D'où vient ce montant ?", ResultatEnPhrasesTaxeFonciere.TitreOrigine);
        Assert.Equal(ImpotSource.Presentation.Modules.Ir.Phrases.ResultatEnPhrases.TitreOrigine, ResultatEnPhrasesTaxeFonciere.TitreOrigine);
        Assert.Equal("Sans réponse", ParcoursTaxeFonciere.LibelleSansReponse);
    }

    [Fact]
    public void Le_choix_de_l_occupation_propose_en_premier_un_choix_vide_sans_reponse_qui_vide_la_liste_du_module()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        var s4 = p["S4"];
        Assert.Equal(3, s4.Choix.Count);
        Assert.Equal([(string.Empty, "Sans réponse"), .. s4.Choix.Select(c => (c.Valeur, c.Libelle))], s4.Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
        s4.Reponse = "nonHabite";
        Assert.Equal("nonHabite", m.Situation.Occupation.Valeur);
        s4.Reponse = string.Empty;
        Assert.True(m.Situation.Occupation.EstVide);
        Assert.Equal(string.Empty, s4.Reponse);
    }

    [Fact]
    public void Aucune_autre_question_a_choix_ni_oui_non_n_a_de_choix_vide()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.All(p.Questions.Where(q => q.Id != "S4"), q => Assert.DoesNotContain(q.Options, o => o.Valeur.Length == 0));
        var (_, ir) = OutilsParcours.Nouveau();
        Assert.All(ir.Questions, q => Assert.DoesNotContain(q.Options, o => o.Valeur.Length == 0));
    }

    [Fact]
    public void Chaque_type_de_reponse_a_son_indicateur_pour_choisir_son_gabarit()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.True(p["S1"].EstDate);
        Assert.True(p["T3b"].EstTaux);
        Assert.True(p["T5a"].EstTaux);
        Assert.True(p["S7b"].EstParts);
        Assert.True(p["S5a"].EstPourcentage);
        Assert.Equal(["S1"], p.Questions.Where(q => q.EstDate).Select(q => q.Id).ToArray());
        Assert.Equal(["S7b"], p.Questions.Where(q => q.EstParts).Select(q => q.Id).ToArray());
        Assert.Equal(["S5a"], p.Questions.Where(q => q.EstPourcentage).Select(q => q.Id).ToArray());
        Assert.False(p["T2"].EstTaux || p["T2"].EstDate || p["T2"].EstParts || p["T2"].EstPourcentage);
        Assert.All(p.Questions.Where(q => q.EstDate || q.EstTaux || q.EstParts || q.EstPourcentage), q => Assert.True(q.EstTexte));
    }

    [Fact]
    public void La_section_de_la_situation_se_coupe_en_deux_listes_autour_du_bouton_de_reprise()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        Assert.Equal(["S1", "S2", "S3", "S4", "S5", "S5a"], p.QuestionsSituation.Select(q => q.Id).ToArray());
        Assert.Equal(["S7a", "S7b"], p.QuestionsFoyerFiscal.Select(q => q.Id).ToArray());
        Assert.Equal(p.SectionSituation.Questions.Select(q => q.Id).ToArray(), p.QuestionsSituation.Concat(p.QuestionsFoyerFiscal).Select(q => q.Id).ToArray());
    }

    [Fact]
    public void L_aide_de_l_introduction_de_la_situation_se_deplie_et_se_replie_en_notifiant_sans_rien_enregistrer()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        var noms = new List<string?>();
        ((INotifyPropertyChanged)p).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.False(p.AideIntroductionDepliee);
        p.BasculerAideIntroduction();
        Assert.True(p.AideIntroductionDepliee);
        Assert.Contains(nameof(ParcoursTaxeFonciere.AideIntroductionDepliee), noms);
        p.BasculerAideIntroduction();
        Assert.False(p.AideIntroductionDepliee);
        Assert.Equal("Aide : " + p.IntroductionSituation[0], p.NomAccessibleAideIntroduction);
        Assert.True(m.EstVide);
    }

    [Fact]
    public void Le_libelle_du_bouton_de_reprise_est_celui_du_bouton_existant()
    {
        Assert.Equal("Reprendre de l'impôt sur le revenu", ParcoursTaxeFonciere.LibelleReprise);
    }

    [Fact]
    public void La_confirmation_de_T5_liste_chaque_case_effacee_avec_son_libelle_sa_valeur_ancienne_et_la_nouvelle_vide_sans_sigle()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Teom.Taux.Texte = "5,6";
        m.Teom.CotisationAvis.Texte = "224";
        m.Teom.BaseAvis.Texte = "4000";
        m.Teom.PartIncitative.Texte = "10";
        m.Teom.CinqPremieresAnnees.Coche = true;
        IReadOnlyList<ChangementCaseIr>? presentes = null;
        p.Confirmation = c =>
        {
            presentes = c;
            return true;
        };
        p["T5"].Reponse = "non";
        Assert.Equal(
            [
                ("Taxe des ordures ménagères : taux", "5,6", string.Empty),
                ("Taxe des ordures ménagères : cotisation", "224", string.Empty),
                ("Taxe des ordures ménagères : base lue sur l'avis", "4000", string.Empty),
                ("Taxe des ordures ménagères : part liée à la quantité de déchets (part incitative)", "10", string.Empty),
                ("Taxe des ordures ménagères : premières années de mise en œuvre de la part incitative", "oui", string.Empty),
            ],
            presentes!.Select(c => (c.Libelle, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.DoesNotContain(presentes!, c => c.Libelle.Contains("TEOM", StringComparison.Ordinal));
    }

    [Fact]
    public void La_confirmation_d_une_ligne_de_l_avis_designe_la_ligne_par_son_mot_simple()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Epci.Base.Texte = "4000";
        m.Epci.Taux.Texte = "5,5";
        IReadOnlyList<ChangementCaseIr>? presentes = null;
        p.Confirmation = c =>
        {
            presentes = c;
            return true;
        };
        p["T4"].Reponse = "non";
        Assert.Equal(["Intercommunalité : base nette", "Intercommunalité : taux"], presentes!.Select(c => c.Libelle).ToArray());
        Assert.DoesNotContain(presentes!, c => c.Libelle.Contains("EPCI", StringComparison.Ordinal));
    }

    [Fact]
    public void Toute_case_d_une_porte_a_une_designation_sans_sigle_seul_ni_code_de_case()
    {
        var (_, p) = OutilsParcoursTf.Nouveau();
        var codes = p.Questions.Where(q => q.EstPorte).SelectMany(q => q.Codes).Concat(["teom.base", "teom.part-incitative", "teom.cinq-annees"]).Distinct().ToList();
        Assert.True(codes.Count >= 27, "Trop peu de codes : le contrôle ne prouve rien.");
        foreach (var code in codes)
        {
            var designation = p.Designer(p.Saisie[code]);
            Assert.False(string.IsNullOrWhiteSpace(designation), code);
            Assert.DoesNotMatch(@"[A-Z]{2,}", designation);
            Assert.DoesNotContain(code, designation, StringComparison.Ordinal);
        }

        Assert.Equal("Frais de gestion : commune, intercommunalité et taxe pour les milieux aquatiques", p.Designer(p.Saisie["frais.tfpb-gemapi"]));
        Assert.Equal("Quote-part de la personne (%)", p.Designer(p.Saisie["situation.quote-part"]));
    }

    [Fact]
    public void Aucun_texte_du_parcours_ne_montre_un_code_de_case()
    {
        var (m, p) = OutilsParcoursTf.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Teom.BaseAvis.Texte = "4000";
        m.Teom.PartIncitative.Texte = "10";
        m.Teom.CinqPremieresAnnees.Coche = true;
        m.Situation.MaintienOrigine.Valeur = "art1391";
        m.Situation.MaintienAnnee.Texte = "2024";
        Assert.All(p.Questions, q => Assert.Equal(string.Empty, q.CodesAffiches));
        Assert.Equal(4, p.ElementsLectureSeule.Count);
        Assert.All(p.ElementsLectureSeule, e => Assert.DoesNotContain("(case", e.Texte, StringComparison.Ordinal));
        Assert.All(p.ElementsLectureSeule.Where(e => e.Code != "situation.maintien"), e => Assert.DoesNotContain(e.Code, e.Texte, StringComparison.Ordinal));
    }

    [Fact]
    public void Le_module_porte_son_parcours_et_son_bloc_de_phrases_sur_une_seule_saisie()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.NotNull(m.Parcours);
        Assert.NotNull(m.Phrases);
        Assert.Equal(ResultatEnPhrasesTaxeFonciere.Titre, m.Phrases.Titre);
        Assert.False(m.Phrases.EstCalcule);
        m.Parcours["T2"].Reponse = "4000";
        m.Parcours["T3a"].Reponse = "4000";
        m.Parcours["T3b"].Reponse = "25";
        Assert.Equal("4000", m.RevenuNet.Texte);
        Assert.True(m.Phrases.EstCalcule);
        Assert.Contains(m.Phrases.Phrases, ph => ph.Id == "F1");
        m.Commune.Taux.Texte = "20";
        Assert.Equal("20", m.Parcours["T3b"].Reponse);
    }

    [Fact]
    public void Le_parcours_est_la_vue_active_au_demarrage_avec_le_libelle_vue_experte()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        Assert.True(m.VueParcoursActive);
        Assert.False(m.VueExperteActive);
        Assert.Equal("Afficher _toutes les cases", m.LibelleBascule);
        Assert.Equal("Afficher _toutes les cases", ModuleTaxeFonciere.LibelleVueExperte);
        Assert.Equal("Revenir aux _questions", ModuleTaxeFonciere.LibelleParcours);
    }

    [Fact]
    public void La_bascule_dans_les_deux_sens_notifie_et_ne_touche_ni_la_saisie_ni_le_resultat_ni_les_reponses()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        OutilsTaxeFonciere.Remplir(m);
        m.Situation.Rfr.Texte = "11000";
        var textes = OutilsParcoursTf.Textes(m);
        var reponses = m.Parcours.Reponses().ToArray();
        var resultat = m.Resultat;
        var noms = new List<string?>();
        ((INotifyPropertyChanged)m).PropertyChanged += (_, e) => noms.Add(e.PropertyName);

        m.BasculerVersVueExperte();
        Assert.False(m.VueParcoursActive);
        Assert.True(m.VueExperteActive);
        Assert.Equal("Revenir aux _questions", m.LibelleBascule);
        Assert.Contains(nameof(ModuleTaxeFonciere.VueParcoursActive), noms);
        Assert.Contains(nameof(ModuleTaxeFonciere.VueExperteActive), noms);
        Assert.Contains(nameof(ModuleTaxeFonciere.LibelleBascule), noms);
        noms.Clear();
        m.BasculerVersVueExperte();
        Assert.Empty(noms);

        m.BasculerVersParcours();
        Assert.True(m.VueParcoursActive);
        Assert.Equal("Afficher _toutes les cases", m.LibelleBascule);
        Assert.Equal(textes, OutilsParcoursTf.Textes(m));
        Assert.Equal(reponses, m.Parcours.Reponses().ToArray());
        Assert.Same(resultat, m.Resultat);
    }

    [Fact]
    public void Une_saisie_faite_dans_la_vue_experte_apres_la_bascule_est_relue_par_le_parcours_et_inversement()
    {
        var m = OutilsTaxeFonciere.Nouveau();
        m.BasculerVersVueExperte();
        m.RevenuNet.Texte = "3500";
        m.BasculerVersParcours();
        Assert.Equal("3500", m.Parcours["T2"].Reponse);
        m.Parcours["T2"].Reponse = "3600";
        m.BasculerVersVueExperte();
        Assert.Equal("3600", m.RevenuNet.Texte);
    }

    [Fact]
    public void La_vue_active_est_conservee_pendant_la_session_et_jamais_memorisee()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = (ModuleTaxeFonciere)coquille.Modules[2];
        tf.BasculerVersVueExperte();
        coquille.ModuleActif = coquille.Modules[0];
        coquille.ModuleActif = tf;
        Assert.False(tf.VueParcoursActive);
        var autre = new Coquille(new MainViewModel(Outils.Parametres));
        Assert.True(((ModuleTaxeFonciere)autre.Modules[2]).VueParcoursActive);
    }

    [Fact]
    public async Task Ouvrir_et_enregistrer_ne_changent_pas_la_vue_active_et_les_reponses_se_deduisent_des_cases()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = (ModuleTaxeFonciere)coquille.Modules[2];
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        tf.Parcours["T2"].Reponse = "4000";
        tf.Parcours["T3a"].Reponse = "4000";
        tf.Parcours["T3b"].Reponse = "25";
        dialogues.FichiersAEnregistrer.Enqueue(Chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));
        Assert.True(await coquille.Document!.EnregistrerSousAsync(), coquille.Document.DerniereErreur?.Message);
        Assert.True(tf.VueParcoursActive);

        tf.BasculerVersVueExperte();
        dialogues.FichiersAOuvrir.Enqueue(Chemin);
        Assert.True(await coquille.Document.OuvrirAsync(), coquille.Document.DerniereErreur?.Message);
        Assert.False(tf.VueParcoursActive);
        Assert.Equal("25", tf.Parcours["T3b"].Reponse);
        Assert.Equal("oui", tf.Parcours["T1"].Reponse);
    }

    [Fact]
    public void La_coquille_branche_la_confirmation_du_parcours_sur_les_dialogues_sans_montrer_les_codes_de_case()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        var tf = (ModuleTaxeFonciere)coquille.Modules[2];
        OutilsTaxeFonciere.Remplir(tf);
        tf.Epci.Base.Texte = "4000";
        tf.Epci.Taux.Texte = "5,5";
        dialogues.ConfirmationsEffacementParcours.Enqueue(true);
        tf.Parcours["T4"].Reponse = "non";
        Assert.True(tf.Epci.Taux.EstVide);
        var presente = Assert.Single(dialogues.EffacementsParcoursPresentes);
        Assert.Equal([("Intercommunalité : base nette", "4000", string.Empty), ("Intercommunalité : taux", "5,5", string.Empty)], presente.Select(c => (c.Libelle, c.Ancienne, c.Nouvelle)).ToArray());
        Assert.All(presente, c => Assert.Equal(string.Empty, c.Code));

        tf.Epci.Taux.Texte = "5,5";
        dialogues.ConfirmationsEffacementParcours.Enqueue(false);
        tf.Parcours["T4"].Reponse = "non";
        Assert.Equal("5,5", tf.Epci.Taux.Texte);
        Assert.Equal("oui", tf.Parcours["T4"].Reponse);
    }

    [Fact]
    public void Sans_dialogues_attaches_la_reponse_non_ne_change_rien()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = (ModuleTaxeFonciere)coquille.Modules[2];
        OutilsTaxeFonciere.Remplir(tf);
        tf.Epci.Taux.Texte = "5,5";
        tf.Parcours["T4"].Reponse = "non";
        Assert.Equal("5,5", tf.Epci.Taux.Texte);
    }

    [Fact]
    public void Le_bouton_de_reprise_du_parcours_est_celui_du_module_sans_logique_nouvelle()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var tf = (ModuleTaxeFonciere)coquille.Modules[2];
        Assert.False(tf.PeutReprendreDeLIr);
        Assert.Contains("revenus de 2025", tf.Parcours.TexteReprise, StringComparison.Ordinal);
        coquille.Ir.Formulaire["1AJ"].Texte = "30000";
        coquille.Ir.Formulaire["0DA"].Texte = "1985";
        Assert.True(tf.PeutReprendreDeLIr);
        tf.ReprendreDeLIr();
        Assert.Equal("1", tf.Parcours["S7b"].Reponse);
        Assert.Equal(tf.Situation.Rfr.Texte, tf.Parcours["S7a"].Reponse);
    }
}

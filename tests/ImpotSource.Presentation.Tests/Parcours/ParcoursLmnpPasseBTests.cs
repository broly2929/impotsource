using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Enregistrement;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;
using static ImpotSource.Presentation.Tests.Parcours.TextesRapportLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Passe B de J32 : ce que la vue du parcours « Location meublée » lit (bascule, parties, groupes, sélecteur, complément « Je n'ai pas la durée », confirmation de suppression). Tests écrits et lancés avant le code. Foyers fictifs.</summary>
public class ParcoursLmnpPasseBTests
{
    private static (Coquille Coquille, ModuleLmnp Module, DialoguesScriptes Dialogues) Nouvelle(bool attacher = true)
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        if (attacher)
        {
            coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        }

        return (coquille, (ModuleLmnp)coquille.Modules[1], dialogues);
    }

    // --- Bascule ---------------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_module_s_ouvre_sur_le_parcours_et_le_bouton_de_bascule_change_de_vue_sans_rien_changer_a_la_saisie()
    {
        var (_, m, _) = Nouvelle(attacher: false);
        var vueExperte = ModuleLmnp.LibelleVueExperte;
        var vueParcours = ModuleLmnp.LibelleParcours;
        Assert.Equal("Afficher _toutes les cases", vueExperte);
        Assert.Equal("Revenir aux _questions", vueParcours);
        Assert.True(m.VueParcoursActive);
        Assert.False(m.VueExperteActive);
        Assert.Equal("Afficher _toutes les cases", m.LibelleBascule);
        m.Parcours["A1N"].Reponse = "reel";
        Logement(m.Parcours, "Studio");
        var notifications = new List<string?>();
        m.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);
        m.BasculerVersVueExperte();
        Assert.False(m.VueParcoursActive);
        Assert.True(m.VueExperteActive);
        Assert.Equal("Revenir aux _questions", m.LibelleBascule);
        Assert.Contains("LibelleBascule", notifications);
        Assert.Equal("Studio", m.Biens.Single().Libelle.Texte);
        m.BasculerVersParcours();
        Assert.True(m.VueParcoursActive);
        Assert.Equal("Studio", m.Parcours["B1"].Reponse);
    }

    // --- Complément, modifiable, retrait d'une ligne -----------------------------------------------------------------------------------------------

    [Fact]
    public void Les_questions_de_duree_portent_la_zone_je_n_ai_pas_la_duree_de_leur_immobilisation()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        Assert.Null(p["I6"].Complement);
        p["I5"].Reponse = "72000";
        p["I7"].Reponse = "30000";
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Gros œuvre").DeductionDuree, p["I6"].Complement);
        Assert.Same(p["I6"].Complement, p["I24"].Complement);
        Assert.Same(b.Immobilisations.Single(i => i.Libelle.Texte == "Agencements et équipements").DeductionDuree, p["I8"].Complement);
        Assert.Null(p["B2"].Complement);
    }

    [Fact]
    public void Une_question_en_lecture_seule_n_est_pas_modifiable()
    {
        var (_, vm, p) = Nouveau();
        Assert.True(p["M1N"].EstModifiable);
        vm.Formulaire["5NI"].Texte = "1";
        vm.Formulaire["5NA"].Texte = "2";
        Assert.False(p["M1N"].EstModifiable);
        Assert.True(p["B2"].EstModifiable);
    }

    [Fact]
    public void Une_ligne_se_retire_elle_meme()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p.AutresCharges.Ajouter();
        p.AutresCharges.Lignes[0].Questions[2].Reponse = "50";
        Assert.Equal(Divers["C6.retirer"], p.AutresCharges.Lignes[0].LibelleRetirer);
        Assert.True(p.AutresCharges.Lignes[0].Retirer());
        Assert.Empty(b.Charges);
        p.Differes.Ajouter();
        Assert.True(p.Differes.Lignes[0].Retirer());
        Assert.Empty(b.Differes);
    }

    // --- Ce que la vue lit sur le parcours ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void Le_selecteur_les_groupes_et_le_logement_affiche_suivent_les_reponses()
    {
        var (_, _, p) = Nouveau();
        Assert.False(p.SelecteurVisible);
        p["A1N"].Reponse = "reel";
        Assert.True(p.SelecteurVisible);
        Assert.Equal(string.Empty, p.LibelleLogementAffiche);
        Logement(p, "Studio");
        Assert.Equal("Studio", p.LibelleLogementAffiche);
        Assert.False(p.AutresChargesVisible);
        p["C6"].Reponse = "oui";
        Assert.True(p.AutresChargesVisible);
        Assert.False(p.DifferesVisible);
        p["P0"].Reponse = "oui";
        p["P2"].Reponse = "oui";
        Assert.True(p.DifferesVisible);
        Assert.Equal(["P0"], p.QuestionsCasAvant.Select(q => q.Id).ToArray());
        Assert.Equal(["P1", "P1a", "P2"], p.QuestionsCasLogement.Select(q => q.Id).ToArray());
        Assert.Equal(["P3", .. "abcdefghij".Select(c => "P3" + c)], p.QuestionsCasApres.Select(q => q.Id).ToArray());
    }

    [Fact]
    public void Les_frais_de_l_activite_ont_leur_groupe_dans_la_partie_de_la_personne()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var partie = p.Parties(IdSectionLmnp.Frais)[0];
        Assert.Same(p.FraisActivite("N"), partie.Groupe);
        Assert.False(partie.GroupeVisible);
        p["A5N"].Reponse = "oui";
        Assert.True(partie.GroupeVisible);
        Assert.Null(p.Parties(IdSectionLmnp.Micro)[0].Groupe);
    }

    // --- Confirmation de suppression par les dialogues ------------------------------------------------------------------------------------------------

    [Fact]
    public void La_suppression_d_un_logement_passe_par_les_dialogues_de_la_coquille()
    {
        var (_, m, dialogues) = Nouvelle();
        m.Parcours["A1N"].Reponse = "reel";
        Logement(m.Parcours, "Studio");
        dialogues.ConfirmationsSuppressionLogement.Enqueue(false);
        Assert.False(m.Parcours.SupprimerLogementAffiche());
        dialogues.ConfirmationsSuppressionLogement.Enqueue(true);
        Assert.True(m.Parcours.SupprimerLogementAffiche());
        Assert.Equal(2, dialogues.SuppressionsLogementPresentees.Count);
        Assert.Equal(Divers["sel.confirmation"].Replace("{libellé}", "Studio", StringComparison.Ordinal), dialogues.SuppressionsLogementPresentees[0]);
        Assert.Empty(m.Biens);

        var (_, m2, _) = Nouvelle(attacher: false);
        m2.Parcours["A1N"].Reponse = "reel";
        Logement(m2.Parcours, "Studio");
        Assert.False(m2.Parcours.SupprimerLogementAffiche());
    }

    [Fact]
    public void La_vue_lit_les_sections_les_parties_et_leur_visibilite_par_des_proprietes()
    {
        var (_, _, p) = Nouveau(couple: true);
        Assert.Equal(["Regimes", "Micro", "ReelCalcule", "Location", "Charges", "Bien", "Frais", "CasParticuliers"],
            new[] { p.SectionRegimes, p.SectionMicro, p.SectionReelCalcule, p.SectionLocation, p.SectionCharges, p.SectionBien, p.SectionFrais, p.SectionCasParticuliers }.Select(x => x.Id).ToArray());
        Assert.Equal(Divers["partie.N"], p.PartiesRegimes[0].Titre);
        Assert.Equal(Divers["partie.O"], p.PartiesMicro[1].Titre);
        Assert.Equal(Divers["partie.P"], p.PartiesReelCalcule[2].Titre);
        Assert.Equal(Divers["partie.N"], p.PartiesFrais[0].Titre);
        Assert.False(p.MicroVisible || p.ReelCalculeVisible || p.FraisVisible || p.CasParticuliersVisible);
        p["A1O"].Reponse = "micro";
        Assert.True(p.MicroVisible);
        Assert.False(p.ReelCalculeVisible);
        Assert.True(p.CasParticuliersVisible);
        p["A1P"].Reponse = "reelCalcule";
        Assert.True(p.ReelCalculeVisible);
        p["A1P"].Reponse = "aucun";
        p["A1N"].Reponse = "reel";
        Assert.True(p.FraisVisible);
    }

    [Fact]
    public void Le_bouton_de_la_zone_je_n_ai_pas_la_duree_a_son_libelle_dans_le_module()
    {
        var libelle = DeductionDuree.TexteUtiliser;
        Assert.Equal("Utiliser cette durée", libelle);
    }
}

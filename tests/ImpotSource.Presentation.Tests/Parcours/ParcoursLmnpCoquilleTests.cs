using System.Text.Json;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Branchement du parcours « Location meublée » par la coquille (J32, passe A) : saisie de l'IR, confirmations, résultat de l'IR transmis par un contrat neutre, chargement d'un fichier. Foyers fictifs.</summary>
public class ParcoursLmnpCoquilleTests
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

    [Fact]
    public void La_coquille_fournit_au_module_la_saisie_de_l_IR_son_parcours_et_son_bloc_de_phrases()
    {
        var (coquille, m, _) = Nouvelle(attacher: false);
        Assert.NotNull(m.Phrases);
        Assert.False(m.Parcours["A1O"].Visible);
        coquille.Ir.Formulaire["Situation"].Texte = "M";
        Assert.True(m.Parcours["A1O"].Visible);
        m.Parcours["A1N"].Reponse = "micro";
        m.Parcours["M1N"].Reponse = "123";
        Assert.Equal("123", coquille.Ir.Formulaire["5NI"].Texte);
    }

    [Fact]
    public void La_confirmation_d_effacement_passe_par_les_dialogues_et_sans_document_attache_rien_ne_change()
    {
        var (coquille, m, dialogues) = Nouvelle();
        m.Parcours["A1N"].Reponse = "micro";
        m.Parcours["M1N"].Reponse = "10000";
        dialogues.ConfirmationsEffacementParcours.Enqueue(true);
        m.Parcours["A1N"].Reponse = "reelCalcule";
        Assert.Equal(string.Empty, coquille.Ir.Formulaire["5NI"].Texte);
        var presente = Assert.Single(dialogues.EffacementsParcoursPresentes);
        Assert.Equal([("5NI", "10000", string.Empty)], presente.Select(c => (c.Code, c.Ancienne, c.Nouvelle)).ToArray());

        var (c2, m2, _) = Nouvelle(attacher: false);
        m2.Parcours["A1N"].Reponse = "micro";
        m2.Parcours["M1N"].Reponse = "10000";
        m2.Parcours["A1N"].Reponse = "reelCalcule";
        Assert.Equal("10000", c2.Ir.Formulaire["5NI"].Texte);
    }

    [Fact]
    public void Le_resultat_de_l_IR_est_transmis_au_module_par_un_contrat_neutre_et_suit_les_changements()
    {
        var (coquille, m, _) = Nouvelle(attacher: false);
        Assert.NotNull(m.ResultatIr);
        Assert.Null(m.ResultatIr!.Resultat);
        Assert.False(m.ResultatIr.Refuse);
        coquille.Ir.Formulaire["0DA"].Texte = "1980";
        coquille.Ir.Formulaire["1AJ"].Texte = "30000";
        Assert.NotNull(m.ResultatIr.Resultat is null ? m.ResultatIr : coquille.Ir.Resultat);
        Assert.Same(coquille.Ir.Resultat, m.ResultatIr!.Resultat);
        coquille.Ir.Formulaire["5EY"].Texte = "10";
        Assert.True(m.ResultatIr!.Refuse);
        Assert.Null(m.ResultatIr.Resultat);
        Assert.NotEmpty(m.ResultatIr.Messages);
    }

    [Fact]
    public void Apres_le_chargement_d_un_fichier_les_questions_relisent_le_module()
    {
        var (_, source, _) = Nouvelle(attacher: false);
        var p = source.Parcours;
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["B2"].Reponse = "6000";
        p["C2"].Reponse = "900";
        var section = JsonDocument.Parse(source.EcrireSection()!.ToJsonString()).RootElement;

        var (_, cible, _) = Nouvelle(attacher: false);
        var q = cible.Parcours;
        Assert.Equal("aucun", q["A1N"].Reponse);
        cible.ChargerSection(section);
        Assert.Equal("reel", q["A1N"].Reponse);
        Assert.Equal("Studio", q["B1"].Reponse);
        Assert.Equal("6000", q["B2"].Reponse);
        Assert.Equal("900", q["C2"].Reponse);
        Assert.Equal("Studio", q.Logements.Single().Libelle);
        cible.ChargerSection(null);
        Assert.Equal("aucun", q["A1N"].Reponse);
        Assert.Empty(q.Logements);
        Assert.Null(q.LogementAffiche);
    }

    [Fact]
    public void La_bascule_de_vue_n_existe_pas_encore_et_le_parcours_ne_change_pas_la_vue_experte()
    {
        var (_, m, _) = Nouvelle(attacher: false);
        m.Parcours["A1N"].Reponse = "reel";
        Logement(m.Parcours, "Studio");
        Assert.Single(m.Biens);
        Assert.False(m.EstVide);
    }
}

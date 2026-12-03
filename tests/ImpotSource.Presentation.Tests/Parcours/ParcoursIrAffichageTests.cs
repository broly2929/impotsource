using System.ComponentModel;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Propriétés d'affichage du parcours IR pour la vue (J29, passe B) : genre de contrôle, options, aide dépliable, sections nommées, zone des acomptes. Aucune règle fiscale.</summary>
public class ParcoursIrAffichageTests
{
    [Fact]
    public void Le_genre_de_controle_se_deduit_du_type_de_la_question()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.True(p.Q("F1").EstChoix);
        Assert.False(p.Q("F1").EstOuiNon);
        foreach (var id in new[] { "F4", "F5", "R1", "R2v", "R2c", "R3", "R4", "R4c", "L1", "L1a", "M1", "C1", "D1", "D2", "D3", "D4", "P2" })
        {
            Assert.True(p.Q(id).EstOuiNon, id);
            Assert.False(p.Q(id).EstChoix, id);
            Assert.False(p.Q(id).EstTexte, id);
        }

        foreach (var id in new[] { "F2", "F3", "F4a", "F4b", "R1a", "R2a", "R3b", "R4a", "L1b", "L1f", "C1d", "D1a", "D2b", "D3f", "D4a", "D4f", "P1a", "P2d" })
        {
            Assert.True(p.Q(id).EstTexte, id);
        }
    }

    [Fact]
    public void Les_options_sont_les_choix_de_F1_ou_oui_et_non_pour_une_question_oui_non()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(["C", "M", "O", "D", "V"], p.Q("F1").Options.Select(o => o.Valeur).ToArray());
        Assert.Equal([("oui", "Oui"), ("non", "Non")], p.Q("R1").Options.Select(o => (o.Valeur, o.Libelle)).ToArray());
        Assert.Empty(p.Q("F2").Options);
    }

    [Fact]
    public void L_aide_se_deplie_et_se_replie_par_une_methode_publique_et_notifie()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var q = p.Q("F1");
        var noms = new List<string?>();
        ((INotifyPropertyChanged)q).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.False(q.AideDepliee);
        q.BasculerAide();
        Assert.True(q.AideDepliee);
        Assert.Contains("AideDepliee", noms);
        q.BasculerAide();
        Assert.False(q.AideDepliee);
        Assert.False(p.Q("F2").AideDepliee);
    }

    [Fact]
    public void Les_sections_sont_nommees_et_la_section_du_prelevement_se_scinde_en_retenue_et_acomptes()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(["Famille", "Revenus", "Placements", "LocationVide", "LocationMeublee", "EpargneRetraite", "DonsDepenses", "Pas"], p.Sections.Select(x => x.Id).ToArray());
        Assert.Same(p.Sections[0], p.SectionFamille);
        Assert.Same(p.Sections[1], p.SectionRevenus);
        Assert.Same(p.Sections[2], p.SectionPlacements);
        Assert.Same(p.Sections[3], p.SectionLocationVide);
        Assert.Same(p.Sections[4], p.SectionLocationMeublee);
        Assert.Same(p.Sections[5], p.SectionEpargneRetraite);
        Assert.Same(p.Sections[6], p.SectionDonsDepenses);
        Assert.Same(p.Sections[7], p.SectionPas);
        Assert.Equal(["P1a", "P1b"], p.QuestionsRetenue.Select(q => q.Id).ToArray());
        Assert.Equal(["P2", "P2a", "P2b", "P2c", "P2d"], p.QuestionsAcomptes.Select(q => q.Id).ToArray());
        Assert.Equal(p.SectionPas.Questions.Select(q => q.Id).ToArray(), p.QuestionsRetenue.Concat(p.QuestionsAcomptes).Select(q => q.Id).ToArray());
    }
}

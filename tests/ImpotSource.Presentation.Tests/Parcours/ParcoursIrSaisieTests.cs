using System.Collections;
using System.ComponentModel;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Une seule saisie (D50) : le parcours lit et écrit le texte des champs existants, relaie leurs erreurs, et ne possède aucune donnée propre.</summary>
public class ParcoursIrSaisieTests
{
    [Fact]
    public void Une_reponse_ecrit_le_champ_de_la_vue_experte()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("F1").Reponse = "M";
        p.Q("F2").Reponse = "1985";
        p.Q("F3").Reponse = "1987";
        p.Q("F4a").Reponse = "2";
        p.Q("F4b").Reponse = "1";
        p.Q("R1a").Reponse = "30000";
        p.Q("R1b").Reponse = "20000";
        p.Q("R2a").Reponse = "4000";
        p.Q("R2b").Reponse = "1500";
        p.Q("R3a").Reponse = "12000";
        p.Q("R3b").Reponse = "9000";
        p.Q("P1a").Reponse = "1800";
        p.Q("P1b").Reponse = "700";
        p.Q("P2a").Reponse = "10";
        p.Q("P2b").Reponse = "20";
        p.Q("P2c").Reponse = "30";
        p.Q("P2d").Reponse = "40";
        var f = vm.Formulaire;
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Situation"] = "M", ["0DA"] = "1985", ["0DB"] = "1987", ["0CF"] = "2", ["0CH"] = "1", ["1AJ"] = "30000", ["1BJ"] = "20000", ["1AK"] = "4000", ["1BK"] = "1500",
                ["1AS"] = "12000", ["1BS"] = "9000", ["8HV"] = "1800", ["8IV"] = "700", ["8HW"] = "10", ["8IW"] = "20", ["8HX"] = "30", ["8IX"] = "40",
            },
            f.Champs.Where(c => c.Texte != c.TexteInitial).ToDictionary(c => c.Code, c => c.Texte, StringComparer.Ordinal));
    }

    [Fact]
    public void Une_saisie_experte_est_relue_par_le_parcours()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, ("Situation", "O"), ("0DA", "1980"), ("0DB", "1982"), ("1AJ", "30000"), ("1BS", "5000"));
        Assert.Equal("O", p.Q("F1").Reponse);
        Assert.Equal("1980", p.Q("F2").Reponse);
        Assert.Equal("1982", p.Q("F3").Reponse);
        Assert.Equal("30000", p.Q("R1a").Reponse);
        Assert.Equal("5000", p.Q("R3b").Reponse);
        Assert.Equal("oui", p.Q("R1").Reponse);
        Assert.Equal("oui", p.Q("R3").Reponse);
        Assert.Equal(string.Empty, p.Q("R1b").Reponse);
    }

    [Fact]
    public void La_situation_saisie_en_minuscule_est_normalisee_pour_les_conditions()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        vm.Formulaire["Situation"].Texte = " m ";
        Assert.Equal("M", p.Q("F1").Reponse);
        Assert.True(p.Q("F3").Visible);
    }

    [Fact]
    public void Les_erreurs_du_champ_sont_celles_de_la_question()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var q = p.Q("F2");
        var notifications = new List<string?>();
        ((INotifyDataErrorInfo)q).ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);
        Assert.Equal(vm.Formulaire["0DA"].Erreur, q.Erreur);
        Assert.NotNull(q.Erreur);
        q.Reponse = "abc";
        Assert.NotNull(q.Erreur);
        Assert.Equal(vm.Formulaire["0DA"].Erreur, q.Erreur);
        Assert.True(((INotifyDataErrorInfo)q).HasErrors);
        Assert.Equal([q.Erreur], ((INotifyDataErrorInfo)q).GetErrors("Reponse").Cast<string>().ToArray());
        q.Reponse = "1985";
        Assert.Null(q.Erreur);
        Assert.False(((INotifyDataErrorInfo)q).HasErrors);
        Assert.Empty(((INotifyDataErrorInfo)q).GetErrors("Reponse").Cast<object>());
        Assert.NotEmpty(notifications);
    }

    [Fact]
    public void Une_saisie_experte_notifie_la_reponse_la_visibilite_et_l_erreur_de_la_question()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var noms = new List<string?>();
        ((INotifyPropertyChanged)p.Q("F3")).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        vm.Formulaire["0DB"].Texte = "1990";
        Assert.Contains("Reponse", noms);
        Assert.Contains("Visible", noms);
        Assert.Contains("Erreur", noms);
    }

    [Fact]
    public void Une_reponse_du_parcours_ne_declenche_qu_un_recalcul_du_ViewModel_et_le_parcours_n_en_ajoute_aucun()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var modifications = 0;
        vm.Formulaire.SaisieModifiee += (_, _) => modifications++;
        p.Q("F2").Reponse = "1985";
        Assert.Equal(1, modifications);
    }

    [Fact]
    public void F5_ecrit_une_case_cochee_oui_ou_vide()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var f5 = p.Q("F5");
        Assert.Equal(string.Empty, f5.Reponse);
        f5.Reponse = "oui";
        Assert.Equal("oui", vm.Formulaire["0BT"].Texte);
        Assert.True(vm.Formulaire["0BT"].Coche);
        Assert.Equal("oui", f5.Reponse);
        f5.Reponse = "non";
        Assert.Equal(string.Empty, vm.Formulaire["0BT"].Texte);
        Assert.Equal("non", f5.Reponse);
        vm.Formulaire["0BT"].Texte = "oui";
        Assert.Equal("oui", f5.Reponse);
    }

    [Fact]
    public void Une_porte_a_oui_sans_case_est_un_etat_de_session_qui_n_ecrit_rien()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        var avant = OutilsParcours.Textes(vm.Formulaire);
        foreach (var porte in new[] { "F4", "R1", "R2v", "R2c", "R3", "P2" })
        {
            p.Q(porte).Reponse = "oui";
            Assert.Equal("oui", p.Q(porte).Reponse);
        }

        Assert.Equal(avant, OutilsParcours.Textes(vm.Formulaire));
        Assert.DoesNotContain(p.Questions, q => !q.EstPorte && q.Type != TypeQuestion.OuiNon && q.Reponse.Length > 0 && q.Id != "F1");
    }

    [Fact]
    public void Le_formulaire_est_expose_et_les_reponses_se_lisent_dans_l_ordre_des_questions()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.Same(vm.Formulaire, p.Formulaire);
        Outils.Remplir(vm, ("0DA", "1985"), ("1AJ", "30000"));
        var reponses = p.Reponses();
        Assert.Equal(p.Questions.Select(q => q.Id).ToArray(), reponses.Select(r => r.Key).ToArray());
        Assert.Equal("1985", reponses.Single(r => r.Key == "F2").Value);
        Assert.Equal("oui", reponses.Single(r => r.Key == "R1").Value);
    }

    [Fact]
    public void Une_question_inconnue_est_refusee()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Throws<ArgumentException>(() => p["Z9"]);
    }
}

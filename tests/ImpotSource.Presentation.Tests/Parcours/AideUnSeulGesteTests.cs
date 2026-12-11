using System.ComponentModel;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// J49, étape 1 : un seul geste « ? ». États d'aide dépliée modifiables et notifiés (liaison TwoWay du ToggleButton), « ? » des champs de la vue experte de l'IR (aide de la question du parcours qui écrit cette seule case),
/// bascules libellées par l'action avec nom accessible sans soulignement. Aucun texte fiscal nouveau : les aides sont celles du parcours.
/// </summary>
public class AideUnSeulGesteTests
{
    // --- Aides dépliées : propriété modifiable et notifiée --------------------------------------------------------------------------------------------

    [Fact]
    public void L_aide_d_une_question_se_deplie_par_la_propriete_et_notifie_une_seule_fois_par_changement()
    {
        var m = new ModuleIr(new MainViewModel(Outils.Parametres));
        var q = m.Parcours["R1a"];
        var noms = new List<string?>();
        ((INotifyPropertyChanged)q).PropertyChanged += (_, e) => noms.Add(e.PropertyName);

        q.AideDepliee = true;
        Assert.True(q.AideDepliee);
        Assert.Equal([nameof(Question.AideDepliee)], noms);
        q.AideDepliee = true;
        Assert.Single(noms);

        q.BasculerAide();
        Assert.False(q.AideDepliee);
        Assert.Equal(2, noms.Count);
        q.AideDepliee = false;
        Assert.Equal(2, noms.Count);
    }

    [Fact]
    public void L_aide_de_l_introduction_se_deplie_par_la_propriete_et_notifie_dans_les_parcours_LMNP_et_taxe_fonciere()
    {
        var lmnp = OutilsParcoursLmnp.Nouveau().Parcours;
        var tf = OutilsParcoursTf.Nouveau().Parcours;
        foreach (var (parcours, deplier, basculer, lire) in new (ImpotSource.Presentation.Parcours.ParcoursBase, Action<bool>, Action, Func<bool>)[]
        {
            (lmnp, v => lmnp.AideIntroductionDepliee = v, lmnp.BasculerAideIntroduction, () => lmnp.AideIntroductionDepliee),
            (tf, v => tf.AideIntroductionDepliee = v, tf.BasculerAideIntroduction, () => tf.AideIntroductionDepliee),
        })
        {
            var noms = new List<string?>();
            ((INotifyPropertyChanged)parcours).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
            deplier(true);
            Assert.True(lire());
            Assert.Equal(["AideIntroductionDepliee"], noms);
            deplier(true);
            Assert.Single(noms);
            basculer();
            Assert.False(lire());
            Assert.Equal(2, noms.Count);
        }
    }

    // --- « ? » de la vue experte de l'IR ------------------------------------------------------------------------------------------------------------

    /// <summary>Cases dont la question unique du parcours a une aide qui n'a de sens que dans le parcours (« vue experte », « question », « parcours ») : pas de « ? » dans la vue experte.</summary>
    private static readonly string[] CasesExclues = ["0BT", "0CF", "0CH", "6PS", "6PT", "7DB"];

    [Fact]
    public void Un_champ_de_la_vue_experte_reprend_l_aide_de_la_question_du_parcours_qui_ecrit_cette_seule_case()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var module = new ModuleIr(vm);
        var f = vm.Formulaire;
        Assert.True(f["1AJ"].AAide);
        Assert.Equal(module.Parcours["R1a"].Aide, f["1AJ"].Aide);
        Assert.Equal("Aide : " + f["1AJ"].Libelle, f["1AJ"].NomAide);
        // 1AK : la porte R2v (frais réels, oui ou non) l'écrit aussi, mais seule la question R2a est une saisie directe de cette case.
        Assert.Equal(module.Parcours["R2a"].Aide, f["1AK"].Aide);
        Assert.DoesNotContain("{", f["1AK"].Aide, StringComparison.Ordinal);
    }

    [Fact]
    public void Une_case_sans_question_directe_ou_dont_l_aide_n_a_de_sens_que_dans_le_parcours_n_a_pas_de_point_d_interrogation()
    {
        var f = new FormulaireSaisie(2025);
        foreach (var code in new[] { "0CG", "0CI" })
        {
            Assert.False(f[code].AAide, code);
            Assert.Equal(string.Empty, f[code].Aide);
        }

        Assert.All(f.ChampsVariantes, c => Assert.False(c.AAide, c.Code));
    }

    [Fact]
    public void Aucune_aide_de_champ_ne_garde_de_marqueur_ni_de_renvoi_au_parcours_et_AAide_suit_Aide()
    {
        var f = new FormulaireSaisie(2025);
        var avecAide = f.Champs.Where(c => c.AAide).ToList();
        Assert.True(avecAide.Count >= 40, "Trop peu de champs avec aide : " + avecAide.Count);
        foreach (var c in f.Champs.Concat(f.ChampsVariantes))
        {
            Assert.Equal(c.Aide.Length > 0, c.AAide);
            Assert.Equal("Aide : " + c.Libelle, c.NomAide);
        }

        foreach (var c in avecAide)
        {
            Assert.DoesNotContain("{", c.Aide, StringComparison.Ordinal);
            foreach (var mot in new[] { "vue experte", "question", "parcours" })
            {
                Assert.DoesNotContain(mot, c.Aide, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Les_cases_exclues_faute_d_aide_utilisable_hors_du_parcours_sont_listees()
    {
        Assert.Equal(CasesExclues, AidesChampsIr.CasesExclues(2025).OrderBy(c => c, StringComparer.Ordinal).ToArray());
        var f = new FormulaireSaisie(2025);
        Assert.All(CasesExclues, c => Assert.False(f[c].AAide, c));
    }

    // --- Bascules libellées par l'action ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void Les_libelles_de_bascule_decrivent_l_action_avec_une_touche_d_acces_dans_les_trois_modules()
    {
        foreach (var (vue, parcours) in new[]
        {
            (ModuleIr.LibelleVueExperte, ModuleIr.LibelleParcours),
            (ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp.LibelleVueExperte, ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp.LibelleParcours),
            (ModuleTaxeFonciere.LibelleVueExperte, ModuleTaxeFonciere.LibelleParcours),
        })
        {
            Assert.Equal("Afficher _toutes les cases", vue);
            Assert.Equal("Revenir aux _questions", parcours);
        }
    }

    [Fact]
    public void Le_nom_accessible_et_l_infobulle_de_la_bascule_suivent_la_vue_dans_le_module_IR()
    {
        var m = new ModuleIr(new MainViewModel(Outils.Parametres));
        var noms = new List<string?>();
        ((INotifyPropertyChanged)m).PropertyChanged += (_, e) => noms.Add(e.PropertyName);
        Assert.Equal("Afficher toutes les cases", m.NomBascule);
        Assert.Equal("Vue experte", m.InfobulleBascule);
        m.BasculerVersVueExperte();
        Assert.Equal("Revenir aux questions", m.NomBascule);
        Assert.Equal("Parcours par questions", m.InfobulleBascule);
        Assert.Contains(nameof(ModuleIr.NomBascule), noms);
        Assert.Contains(nameof(ModuleIr.InfobulleBascule), noms);
    }

    [Fact]
    public void Le_nom_accessible_et_l_infobulle_de_la_bascule_suivent_la_vue_dans_les_modules_LMNP_et_taxe_fonciere()
    {
        var lmnp = OutilsParcoursLmnp.Nouveau().Module;
        var tf = OutilsTaxeFonciere.Nouveau();
        Assert.Equal("Afficher toutes les cases", lmnp.NomBascule);
        Assert.Equal("Vue experte", lmnp.InfobulleBascule);
        Assert.Equal("Afficher toutes les cases", tf.NomBascule);
        Assert.Equal("Vue experte", tf.InfobulleBascule);
        var notifies = new List<string?>();
        lmnp.PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        ((INotifyPropertyChanged)tf).PropertyChanged += (_, e) => notifies.Add(e.PropertyName);
        lmnp.BasculerVersVueExperte();
        tf.BasculerVersVueExperte();
        Assert.Equal("Revenir aux questions", lmnp.NomBascule);
        Assert.Equal("Parcours par questions", lmnp.InfobulleBascule);
        Assert.Equal("Revenir aux questions", tf.NomBascule);
        Assert.Equal("Parcours par questions", tf.InfobulleBascule);
        Assert.Equal(2, notifies.Count(n => n == "NomBascule"));
        Assert.Equal(2, notifies.Count(n => n == "InfobulleBascule"));
    }
}

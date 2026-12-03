using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using static ImpotSource.Presentation.Tests.Parcours.OutilsParcoursLmnp;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>Correctifs après le reviewer de J32 : choix vide « Sans réponse », valeur courante toujours proposée, logement affiché stable, porte des autres immobilisations, déficits, régime posé avant l'effacement. Tests écrits et lancés avant le code.</summary>
public class ParcoursLmnpReviewerTests
{
    [Fact]
    public void Le_regime_propose_un_choix_vide_sans_reponse_en_tete_et_une_colonne_mixte_l_affiche()
    {
        var (_, vm, p) = Nouveau();
        Assert.Equal(new OptionChoix(string.Empty, ParcoursLmnp.LibelleSansReponse), p["A1N"].Options[0]);
        vm.Formulaire["5NI"].Texte = "100";
        vm.Formulaire["5NA"].Texte = "200";
        Assert.Equal(string.Empty, p["A1N"].Reponse);
        Assert.Equal(ParcoursLmnp.LibelleSansReponse, p["A1N"].Options.Single(o => o.Valeur == p["A1N"].Reponse).Libelle);
    }

    [Fact]
    public void La_valeur_courante_d_une_colonne_reste_proposee_meme_si_une_autre_colonne_a_le_regime_exclusif()
    {
        var (m, vm, p) = Nouveau(couple: true);
        OutilsLmnp_Bien(m);
        vm.Formulaire["5OA"].Texte = "50";
        Assert.Equal("reel", p["A1N"].Reponse);
        Assert.Equal("reelCalcule", p["A1O"].Reponse);
        Assert.Contains(p["A1O"].Options, o => o.Valeur == "reelCalcule");
        Assert.Contains(p["A1N"].Options, o => o.Valeur == "reel");
    }

    private static void OutilsLmnp_Bien(ImpotSource.Presentation.Modules.Lmnp.ModuleLmnp m) => ImpotSource.Presentation.Tests.Modules.OutilsLmnp.Bien(m, "1000");

    [Fact]
    public void Redemander_le_logement_deja_affiche_ne_remet_pas_a_zero_les_etats_de_session()
    {
        var (_, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        Logement(p, "Studio");
        p["I13"].Reponse = "oui";
        p["B1"].Reponse = "Studio 2";
        p.AfficherLogement(p.IndexLogementAffiche);
        Assert.Equal("oui", p["I13"].Reponse);
    }

    [Fact]
    public void La_porte_des_autres_immobilisations_du_bilan_efface_aussi_durees_et_dates_apres_confirmation()
    {
        var (m, _, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        var b = Logement(p, "Studio");
        p["I1"].Reponse = "oui";
        p["I25"].Reponse = "oui";
        p["I7"].Reponse = "30000";
        p["I8"].Reponse = "20";
        p["I10"].Reponse = "4000";
        p["I11"].Reponse = "10";
        p["I12"].Reponse = "01/03/2025";
        IReadOnlyList<ChangementCaseIr>? vues = null;
        p.Confirmation = c => { vues = c; return true; };
        p["I25"].Reponse = "non";
        Assert.Equal(["01/03/2025", "10", "20", "30000", "4000"], vues!.Select(c => c.Ancienne).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Empty(b.Immobilisations);
        Assert.NotNull(m);
    }

    [Fact]
    public void Un_deficit_saisi_avant_le_logement_ne_revient_pas_apres_son_effacement()
    {
        var (_, vm, p) = Nouveau();
        p["A1N"].Reponse = "reel";
        p["P0"].Reponse = "oui";
        p["P3"].Reponse = "oui";
        p["P3e"].Reponse = "1000";
        Logement(p, "Studio");
        Assert.Equal("1000", p["P3e"].Reponse);
        p["P3e"].Reponse = string.Empty;
        Assert.Equal(string.Empty, p["P3e"].Reponse);
        Assert.Equal(string.Empty, vm.Formulaire["5GE"].Texte);
    }

    [Fact]
    public void Le_changement_de_regime_d_une_case_ecrite_par_le_formulaire_IR_ne_passe_jamais_par_aucun()
    {
        var (_, vm, p) = Nouveau();
        vm.Formulaire["5NI"].Texte = "10000";
        Assert.Equal("micro", p["A1N"].Reponse);
        p.Confirmation = _ => true;
        var vues = new List<string>();
        p["A1N"].PropertyChanged += (_, e) => { if (e.PropertyName == "Reponse") { vues.Add(p["A1N"].Reponse); } };
        p["A1N"].Reponse = "reelCalcule";
        Assert.True(vues.Count > 0, "aucune notification");
        Assert.DoesNotContain("aucun", vues);
        Assert.Equal("reelCalcule", p["A1N"].Reponse);
        Assert.Equal(string.Empty, vm.Formulaire["5NI"].Texte);
    }

    [Fact]
    public void Le_conflit_reel_et_reel_deja_calcule_est_refuse_par_la_question_elle_meme()
    {
        var (_, _, p) = Nouveau(couple: true);
        p["A1N"].Reponse = "reel";
        p["A1O"].Reponse = "reelCalcule";
        Assert.Equal("aucun", p["A1O"].Reponse);
        p["A1N"].Reponse = "aucun";
        p["A1O"].Reponse = "reelCalcule";
        p["A1P"].Reponse = "reel";
        Assert.Equal("aucun", p["A1P"].Reponse);
    }
}

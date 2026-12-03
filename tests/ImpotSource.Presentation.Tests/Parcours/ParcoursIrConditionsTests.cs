using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Tests.Parcours;

/// <summary>
/// Conditions d'affichage (D50) : déclaratives, sur des questions précédentes seulement, jamais un seuil fiscal, un âge ou une année ; une question dont une case est remplie reste
/// affichée (aucune saisie cachée).
/// </summary>
public class ParcoursIrConditionsTests
{
    private static ParcoursIr Avec(params (string Code, string Texte)[] saisie)
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Outils.Remplir(vm, saisie);
        return p;
    }

    private static string[] Visibles(ParcoursIr p) => p.Questions.Where(q => q.Visible).Select(q => q.Id).ToArray();

    [Fact]
    public void Au_demarrage_seules_les_questions_sans_condition_sont_visibles()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.Equal(["F1", "F2", "F4", "R1", "R3", "R4", "L1", "M1", "C1", "D1", "D2", "P2"], Visibles(p));
    }

    [Fact]
    public void Une_question_masquee_est_collapsee_sans_deplacer_les_autres_l_ordre_est_fixe()
    {
        var p = Avec(("Situation", "M"));
        Assert.Equal(["F1", "F2", "F3", "F4", "R1", "R3", "R4", "L1", "M1", "C1", "D1", "D2", "P2"], Visibles(p));
        Assert.Equal(["F1", "F2", "F3", "F4", "F4a", "F4b", "F5", "R1", "R1a", "R1b", "R2v", "R2c", "R2a", "R2b", "R3", "R3a", "R3b", "R4", "R4a", "R4b", "R4c", "R4d", "R4e", "L1", "L1a", "L1b", "L1c", "L1d", "L1e", "L1f", "M1", "C1", "C1a", "C1b", "C1c", "C1d", "D1", "D1a", "D1b", "D1c", "D2", "D2a", "D2b", "D3", "D3a", "D3b", "D3c", "D3d", "D3e", "D3f", "D4", "D4a", "D4b", "D4c", "D4d", "D4e", "D4f", "P1a", "P1b", "P2", "P2a", "P2b", "P2c", "P2d"], p.Questions.Select(q => q.Id).ToArray());
    }

    [Theory]
    [InlineData("C", false)]
    [InlineData("D", false)]
    [InlineData("V", false)]
    [InlineData("M", true)]
    [InlineData("O", true)]
    public void F3_s_affiche_pour_un_couple_marie_ou_pacse(string situation, bool attendu)
    {
        var p = Avec(("Situation", situation));
        Assert.Equal(attendu, p.Q("F3").Visible);
    }

    [Fact]
    public void Les_questions_de_detail_d_une_porte_s_affichent_quand_la_porte_est_a_oui()
    {
        var (_, p) = OutilsParcours.Nouveau();
        Assert.False(p.Q("F4a").Visible);
        Assert.False(p.Q("F4b").Visible);
        Assert.False(p.Q("R1a").Visible);
        Assert.False(p.Q("R3a").Visible);
        Assert.False(p.Q("P2a").Visible);
        p.Q("F4").Reponse = "oui";
        p.Q("R1").Reponse = "oui";
        p.Q("R3").Reponse = "oui";
        p.Q("P2").Reponse = "oui";
        Assert.All(new[] { "F4a", "F4b", "R1a", "R3a", "P2a", "P2c" }, id => Assert.True(p.Q(id).Visible, id));
        Assert.All(new[] { "R1b", "R3b", "P2b", "P2d" }, id => Assert.False(p.Q(id).Visible, id));
    }

    [Fact]
    public void Les_questions_du_conjoint_exigent_aussi_un_couple()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        foreach (var porte in new[] { "R1", "R3", "P2" })
        {
            p.Q(porte).Reponse = "oui";
        }

        Assert.All(new[] { "R1b", "R3b", "P2b", "P2d" }, id => Assert.False(p.Q(id).Visible, id));
        vm.Formulaire["Situation"].Texte = "M";
        Assert.All(new[] { "R1b", "R3b", "P2b", "P2d" }, id => Assert.True(p.Q(id).Visible, id));
        vm.Formulaire["Situation"].Texte = "V";
        Assert.All(new[] { "R1b", "R3b", "P2b", "P2d" }, id => Assert.False(p.Q(id).Visible, id));
    }

    [Theory]
    [InlineData("C", "1", "0", true)]
    [InlineData("D", "0", "2", true)]
    [InlineData("C", "0", "0", false)]
    [InlineData("V", "1", "0", false)]
    [InlineData("M", "1", "0", false)]
    [InlineData("O", "0", "1", false)]
    public void F5_exige_un_celibataire_ou_divorce_et_au_moins_un_enfant(string situation, string f4a, string f4b, bool attendu)
    {
        var p = Avec(("Situation", situation), ("0CF", f4a), ("0CH", f4b));
        Assert.Equal(attendu, p.Q("F5").Visible);
    }

    [Fact]
    public void F5_reste_masquee_sans_enfant_saisi_et_vide()
    {
        var (_, p) = OutilsParcours.Nouveau();
        p.Q("F4").Reponse = "oui";
        Assert.False(p.Q("F5").Visible);
        p.Q("F4a").Reponse = "1";
        Assert.True(p.Q("F5").Visible);
        p.Q("F4a").Reponse = string.Empty;
        Assert.False(p.Q("F5").Visible);
    }

    [Theory]
    [InlineData("30000", true)]
    [InlineData("0", false)]
    [InlineData("", false)]
    public void Les_questions_de_frais_reels_exigent_un_salaire_non_nul(string salaire, bool attendu)
    {
        var (_, p) = OutilsParcours.Nouveau();
        p.Q("R1").Reponse = "oui";
        p.Q("R1a").Reponse = salaire;
        Assert.Equal(attendu, p.Q("R2v").Visible);
    }

    [Fact]
    public void R2c_exige_un_salaire_du_conjoint_non_nul_et_un_couple()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        p.Q("R1").Reponse = "oui";
        p.Q("R1b").Reponse = "20000";
        Assert.False(p.Q("R2c").Visible);
        vm.Formulaire["Situation"].Texte = "M";
        Assert.True(p.Q("R2c").Visible);
        p.Q("R1b").Reponse = "0";
        Assert.False(p.Q("R2c").Visible);
    }

    [Fact]
    public void Les_frais_reels_se_detaillent_quand_la_porte_de_frais_reels_est_a_oui()
    {
        var p = Avec(("1AJ", "30000"));
        Assert.False(p.Q("R2a").Visible);
        p.Q("R2v").Reponse = "oui";
        Assert.True(p.Q("R2a").Visible);
        Assert.False(p.Q("R2b").Visible);
    }

    [Theory]
    [InlineData("1AJ", "30000", "C", true, false)]
    [InlineData("1AS", "12000", "C", true, false)]
    [InlineData("1AJ", "0", "C", false, false)]
    [InlineData("1BJ", "20000", "M", false, true)]
    [InlineData("1BS", "9000", "O", false, true)]
    [InlineData("1BJ", "20000", "C", false, false)]
    public void Le_prelevement_a_la_source_s_affiche_selon_les_salaires_et_pensions_saisis(string code, string montant, string situation, bool p1a, bool p1b)
    {
        var (_, p) = OutilsParcours.Nouveau();
        p.Q("R1").Reponse = "oui";
        p.Q("R3").Reponse = "oui";
        p.Formulaire["Situation"].Texte = situation;
        p.Formulaire[code].Texte = montant;
        Assert.Equal(p1a, p.Q("P1a").Visible);
        Assert.Equal(p1b, p.Q("P1b").Visible);
    }

    [Fact]
    public void Une_question_dont_une_case_est_remplie_est_affichee_meme_si_sa_condition_est_fausse()
    {
        var (vm, p) = OutilsParcours.Nouveau();
        Assert.False(p.Q("F3").Visible);
        vm.Formulaire["0DB"].Texte = "1990";
        Assert.True(p.Q("F3").Visible);
        vm.Formulaire["0DB"].Texte = string.Empty;
        Assert.False(p.Q("F3").Visible);

        Assert.False(p.Q("F5").Visible);
        vm.Formulaire["0BT"].Texte = "oui";
        Assert.True(p.Q("F5").Visible);

        vm.Formulaire["0BT"].Texte = string.Empty;
        Assert.False(p.Q("F4a").Visible);
        vm.Formulaire["0CF"].Texte = "2";
        Assert.True(p.Q("F4a").Visible);
        Assert.Equal("oui", p.Q("F4").Reponse);
        Assert.True(p.Q("F4b").Visible);

        Assert.False(p.Q("R2a").Visible);
        vm.Formulaire["1AK"].Texte = "800";
        Assert.True(p.Q("R2a").Visible);
        Assert.True(p.Q("R2v").Visible);
    }

    [Fact]
    public void Une_saisie_experte_fait_apparaitre_les_questions_et_deduit_les_portes()
    {
        var p = Avec(("1AJ", "30000"), ("8HW", "100"));
        Assert.Equal("oui", p.Q("R1").Reponse);
        Assert.Equal("oui", p.Q("P2").Reponse);
        Assert.True(p.Q("R1a").Visible);
        Assert.True(p.Q("P2a").Visible);
    }

    [Fact]
    public void Chaque_condition_ne_reference_que_des_questions_precedentes()
    {
        var (_, p) = OutilsParcours.Nouveau();
        var ordre = p.Questions.Select(q => q.Id).ToList();
        foreach (var q in p.Questions)
        {
            Assert.All(q.Condition.QuestionsReferencees, id => Assert.True(ordre.IndexOf(id) < ordre.IndexOf(q.Id), $"{q.Id} dépend de {id}"));
        }

        Assert.Contains(p.Questions, q => q.Condition.QuestionsReferencees.Count > 0);
    }

    [Fact]
    public void Les_conditions_sont_declaratives_et_se_combinent()
    {
        var reponses = new ReponsesFictives(new Dictionary<string, string> { ["A"] = "M", ["B"] = "12", ["C"] = string.Empty });
        Assert.True(ConditionParcours.Toujours.Evaluer(reponses));
        Assert.True(ConditionParcours.ReponseDans("A", "M", "O").Evaluer(reponses));
        Assert.False(ConditionParcours.ReponseDans("A", "C", "D").Evaluer(reponses));
        Assert.True(ConditionParcours.NonNul("B").Evaluer(reponses));
        Assert.False(ConditionParcours.NonNul("C").Evaluer(reponses));
        Assert.True(ConditionParcours.Ou(ConditionParcours.NonNul("C"), ConditionParcours.NonNul("B")).Evaluer(reponses));
        Assert.False(ConditionParcours.Et(ConditionParcours.NonNul("C"), ConditionParcours.NonNul("B")).Evaluer(reponses));
        Assert.Equal(["A", "B"], ConditionParcours.Et(ConditionParcours.ReponseDans("A", "M"), ConditionParcours.NonNul("B")).QuestionsReferencees.ToArray());
        Assert.Empty(ConditionParcours.Toujours.QuestionsReferencees);
    }

    private sealed class ReponsesFictives(Dictionary<string, string> reponses) : IReponsesParcours
    {
        public string Reponse(string id) => reponses[id];

        public bool ValeurNonNulle(string id) => reponses[id] is { Length: > 0 } t && decimal.Parse(t, System.Globalization.CultureInfo.InvariantCulture) != 0m;
    }
}

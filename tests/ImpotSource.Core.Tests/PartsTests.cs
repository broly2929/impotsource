using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class PartsTests
{
    private static readonly ParametresQuotientFamilial Qf = ParametresQuotientFamilialTests.Parametres();

    private static ResultatParts Calc(SituationFoyer s) => Parts.Calculer(s, Qf);

    private static SituationFoyer F(
        SituationFamiliale sit, int excl = 0, int ra = 0, int invExcl = 0, int invRa = 0,
        bool t = false, bool l = false,
        ConditionPersonnelle decl = ConditionPersonnelle.Aucune, ConditionPersonnelle conj = ConditionPersonnelle.Aucune)
        => new(sit, excl, ra, invExcl, invRa, t, l, decl, conj);

    // Parts de base et enfants à charge exclusive (CGI art. 194 I ; brochure IR 2026, p. 369).
    [Theory]
    [InlineData(SituationFamiliale.Celibataire, 0, 1.0)]
    [InlineData(SituationFamiliale.Divorce, 0, 1.0)]
    [InlineData(SituationFamiliale.Veuf, 0, 1.0)]
    [InlineData(SituationFamiliale.Marie, 0, 2.0)]
    [InlineData(SituationFamiliale.Marie, 1, 2.5)]
    [InlineData(SituationFamiliale.Marie, 2, 3.0)]
    [InlineData(SituationFamiliale.Marie, 3, 4.0)]
    [InlineData(SituationFamiliale.Marie, 4, 5.0)]
    [InlineData(SituationFamiliale.Celibataire, 1, 1.5)]
    [InlineData(SituationFamiliale.Celibataire, 3, 3.0)]
    // veuf avec enfant : part supplémentaire
    [InlineData(SituationFamiliale.Veuf, 1, 2.5)]
    [InlineData(SituationFamiliale.Veuf, 2, 3.0)]
    [InlineData(SituationFamiliale.Veuf, 3, 4.0)]
    public void Parts_enfants_exclusifs(SituationFamiliale sit, int excl, double attendu)
        => Assert.Equal((decimal)attendu, Calc(F(sit, excl)).NombreParts);

    // Résidence alternée : moitié de la majoration du rang, rang compté après les enfants exclusifs (194 I a, b, c ; B05 p. 81).
    [Theory]
    [InlineData(SituationFamiliale.Marie, 0, 1, 2.25)]
    [InlineData(SituationFamiliale.Marie, 0, 2, 2.5)]
    [InlineData(SituationFamiliale.Marie, 0, 3, 3.0)]
    [InlineData(SituationFamiliale.Marie, 1, 1, 2.75)]
    [InlineData(SituationFamiliale.Marie, 2, 1, 3.5)]
    [InlineData(SituationFamiliale.Marie, 1, 2, 3.25)]
    [InlineData(SituationFamiliale.Veuf, 0, 1, 2.25)]
    public void Parts_residence_alternee_rang_apres_les_exclusifs(SituationFamiliale sit, int excl, int ra, double attendu)
        => Assert.Equal((decimal)attendu, Calc(F(sit, excl, ra)).NombreParts);

    // Enfants invalides (195-2) : +0,5 exclusif, +0,25 en résidence alternée.
    [Fact]
    public void Enfant_invalide_exclusif_ajoute_une_demi_part()
        => Assert.Equal(3.0m, Calc(F(SituationFamiliale.Marie, excl: 1, invExcl: 1)).NombreParts);

    [Fact]
    public void Enfant_invalide_en_residence_alternee_ajoute_un_quart()
        => Assert.Equal(2.5m, Calc(F(SituationFamiliale.Marie, ra: 1, invRa: 1)).NombreParts);

    // Exemples officiels de nombre de parts (brochure IR 2026, p. 82).
    [Fact]
    public void Officiel_couple_2_exclusifs_1_RA_invalide_3_75()
        => Assert.Equal(3.75m, Calc(F(SituationFamiliale.Marie, excl: 2, ra: 1, invRa: 1)).NombreParts);

    [Fact]
    public void Officiel_celibataire_T_3_RA_dont_1_invalide_2_75()
        => Assert.Equal(2.75m, Calc(F(SituationFamiliale.Celibataire, ra: 3, invRa: 1, t: true)).NombreParts);

    [Fact]
    public void Officiel_celibataire_T_1_exclusif_1_RA_2_25()
        => Assert.Equal(2.25m, Calc(F(SituationFamiliale.Celibataire, excl: 1, ra: 1, t: true)).NombreParts);

    // Case T (194 II).
    [Theory]
    [InlineData(1, 0, 2.0)]
    [InlineData(2, 0, 2.5)]
    [InlineData(0, 1, 1.5)]
    [InlineData(0, 2, 2.0)]
    [InlineData(0, 3, 2.5)]
    public void Case_T(int excl, int ra, double attendu)
        => Assert.Equal((decimal)attendu, Calc(F(SituationFamiliale.Divorce, excl, ra, t: true)).NombreParts);

    // Article 195 : une seule demi-part pour un célibataire/divorcé/veuf.
    [Fact]
    public void Case_L_ajoute_une_demi_part()
        => Assert.Equal(1.5m, Calc(F(SituationFamiliale.Celibataire, l: true)).NombreParts);

    [Fact]
    public void Invalidite_du_declarant_celibataire_sans_enfant_ajoute_une_demi_part()
        => Assert.Equal(1.5m, Calc(F(SituationFamiliale.Celibataire, decl: ConditionPersonnelle.Invalidite)).NombreParts);

    [Fact]
    public void Case_L_et_invalidite_ne_donnent_qu_une_demi_part_nature_NON_SOURCEE()
    {
        var r = Calc(F(SituationFamiliale.Celibataire, l: true, decl: ConditionPersonnelle.Invalidite));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.Single(r.Majorations);
    }

    [Fact]
    public void Invalidite_du_declarant_avec_enfants_195_5()
        => Assert.Equal(2.0m, Calc(F(SituationFamiliale.Celibataire, excl: 1, decl: ConditionPersonnelle.Invalidite)).NombreParts);

    private const ConditionPersonnelle Inv = ConditionPersonnelle.Invalidite;
    private const ConditionPersonnelle Ac = ConditionPersonnelle.AncienCombattant;
    private const ConditionPersonnelle Aucune = ConditionPersonnelle.Aucune;

    // Marié : +0,5 par conjoint invalide (195-3, 195-4) ; 195-6 (+0,5, une seule fois) seulement si aucun conjoint n'est invalide.
    [Theory]
    [InlineData(ConditionPersonnelle.Invalidite, ConditionPersonnelle.Aucune, 2.5)]
    [InlineData(ConditionPersonnelle.Aucune, ConditionPersonnelle.Invalidite, 2.5)]
    [InlineData(ConditionPersonnelle.Invalidite, ConditionPersonnelle.Invalidite, 3.0)]
    [InlineData(ConditionPersonnelle.Invalidite, ConditionPersonnelle.AncienCombattant, 2.5)]
    [InlineData(ConditionPersonnelle.AncienCombattant, ConditionPersonnelle.Invalidite, 2.5)]
    [InlineData(ConditionPersonnelle.AncienCombattant, ConditionPersonnelle.AncienCombattant, 2.5)]
    [InlineData(ConditionPersonnelle.AncienCombattant, ConditionPersonnelle.Aucune, 2.5)]
    [InlineData(ConditionPersonnelle.Aucune, ConditionPersonnelle.AncienCombattant, 2.5)]
    [InlineData(ConditionPersonnelle.Aucune, ConditionPersonnelle.Aucune, 2.0)]
    public void Marie_art_195_3_4_6_non_cumul(ConditionPersonnelle decl, ConditionPersonnelle conj, double attendu)
        => Assert.Equal((decimal)attendu, Calc(F(SituationFamiliale.Marie, decl: decl, conj: conj)).NombreParts);

    [Fact]
    public void Marie_ancien_combattant_195_6_est_une_demi_part_unique_meme_pour_les_deux_conjoints()
        => Assert.Single(Calc(F(SituationFamiliale.Marie, decl: Ac, conj: Ac)).Majorations);

    [Fact]
    public void Marie_invalide_et_ancien_combattant_pas_de_195_6()
        => Assert.Single(Calc(F(SituationFamiliale.Marie, decl: Inv, conj: Ac)).Majorations);

    // Célibataire, divorcé, veuf : une seule demi-part (195-1) ; ancien combattant (case W) exclu avec enfant à charge (B05 p. 79).
    [Theory]
    [InlineData(SituationFamiliale.Celibataire, ConditionPersonnelle.Invalidite, 1.5)]
    [InlineData(SituationFamiliale.Divorce, ConditionPersonnelle.AncienCombattant, 1.5)]
    [InlineData(SituationFamiliale.Veuf, ConditionPersonnelle.AncienCombattant, 1.5)]
    public void Seul_sans_enfant_une_demi_part(SituationFamiliale sit, ConditionPersonnelle decl, double attendu)
        => Assert.Equal((decimal)attendu, Calc(F(sit, decl: decl)).NombreParts);

    [Fact]
    public void Seul_case_L_et_ancien_combattant_une_seule_demi_part_nature_invalidite()
    {
        var r = Calc(F(SituationFamiliale.Celibataire, l: true, decl: Ac));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.Equal(NaturePlafond.InvaliditeAncienCombattant, Assert.Single(r.Majorations).Nature);
    }

    [Fact]
    public void Seul_ancien_combattant_avec_enfant_a_1_5_part_sans_majoration_W_et_trace_a_zero()
    {
        // Art. 195-1 f et 195-5 ; brochure IR 2026 SF p. 79 : la demi-part W est exclue avec un enfant à charge, le foyer est accepté (J52, V221).
        var r = Calc(F(SituationFamiliale.Celibataire, excl: 1, decl: Ac));
        Assert.Equal(1.5m, r.NombreParts);
        Assert.DoesNotContain(r.Majorations, m => m.Nature == NaturePlafond.InvaliditeAncienCombattant);
        var ligne = Assert.Single(r.Trace, l => l.Libelle.StartsWith("Ancien combattant (art. 195-1 f) : demi-part non applicable", StringComparison.Ordinal));
        Assert.Equal(0m, ligne.Montant);
        Assert.Contains("V221", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Trace_nombre_de_parts_reference_articles_194_et_195()
    {
        var total = Calc(F(SituationFamiliale.Marie)).Trace[^1];
        Assert.Contains("art. 194", total.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 195", total.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Veuf_avec_enfant_et_invalide_cumule_part_supplementaire_et_demi_part()
        => Assert.Equal(3.0m, Calc(F(SituationFamiliale.Veuf, excl: 1, decl: ConditionPersonnelle.Invalidite)).NombreParts);

    [Fact]
    public void Veuf_sans_enfant_avec_case_L()
        => Assert.Equal(1.5m, Calc(F(SituationFamiliale.Veuf, l: true)).NombreParts);

    // Décomposition : nature de plafond et parts de base.
    [Fact]
    public void Parts_de_base_et_majorations_decomposees()
    {
        var r = Calc(F(SituationFamiliale.Marie, excl: 1, invExcl: 1));
        Assert.Equal(2m, r.PartsBase);
        Assert.Equal(r.NombreParts, r.PartsBase + r.Majorations.Sum(m => m.Parts));
        Assert.Contains(r.Majorations, m => m.Nature == NaturePlafond.Generale && m.Parts == 0.5m);
        Assert.Contains(r.Majorations, m => m.Nature == NaturePlafond.InvaliditeAncienCombattant && m.Parts == 0.5m);
        Assert.All(r.Majorations, m => Assert.False(string.IsNullOrWhiteSpace(m.Reference)));
    }

    [Fact]
    public void Natures_case_T_L_et_veuf()
    {
        var t = Calc(F(SituationFamiliale.Celibataire, excl: 2, t: true));
        Assert.All(t.Majorations, m => Assert.Equal(NaturePlafond.ParentIsole, m.Nature));
        Assert.Equal(1.5m, t.Majorations.Sum(m => m.Parts));

        var l = Calc(F(SituationFamiliale.Celibataire, l: true));
        Assert.Equal(NaturePlafond.CaseL, Assert.Single(l.Majorations).Nature);

        var v = Calc(F(SituationFamiliale.Veuf, excl: 1));
        Assert.Equal(1m, v.PartsBase);
        Assert.Contains(v.Majorations, m => m.Nature == NaturePlafond.Veuf && m.Parts == 1m);
        Assert.Contains(v.Majorations, m => m.Nature == NaturePlafond.Generale && m.Parts == 0.5m);
    }

    [Fact]
    public void Trace_une_ligne_par_element_avec_reference_et_total()
    {
        var r = Calc(F(SituationFamiliale.Marie, excl: 2, ra: 1, invRa: 1));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Libelle) || string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Equal(r.NombreParts, r.Trace[^1].Montant);
        Assert.Equal(r.Majorations.Count + 2, r.Trace.Count);
    }

    [Fact]
    public void Situation_ou_parametres_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => Parts.Calculer(null!, Qf));
        Assert.Throws<ArgumentNullException>(() => Parts.Calculer(F(SituationFamiliale.Marie), null!));
    }
}

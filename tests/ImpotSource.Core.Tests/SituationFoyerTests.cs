using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class SituationFoyerTests
{
    [Fact]
    public void Situations_coherentes_acceptees()
    {
        _ = new SituationFoyer(SituationFamiliale.Celibataire);
        _ = new SituationFoyer(SituationFamiliale.Divorce, enfantsExclusifs: 1, caseT: true);
        _ = new SituationFoyer(SituationFamiliale.Celibataire, enfantsResidenceAlternee: 2, invalidesResidenceAlternee: 1, caseT: true);
        _ = new SituationFoyer(SituationFamiliale.Celibataire, caseL: true);
        _ = new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2, enfantsResidenceAlternee: 1, invalidesResidenceAlternee: 1);
        _ = new SituationFoyer(SituationFamiliale.Marie, conditionDeclarant: ConditionPersonnelle.Invalidite, conditionConjoint: ConditionPersonnelle.Invalidite);
        _ = new SituationFoyer(SituationFamiliale.Veuf, enfantsExclusifs: 1, conditionDeclarant: ConditionPersonnelle.Invalidite);
        _ = new SituationFoyer(SituationFamiliale.Veuf, caseL: true);
    }

    [Theory]
    [InlineData(-1, 0, 0, 0)]
    [InlineData(0, -1, 0, 0)]
    [InlineData(1, 0, -1, 0)]
    [InlineData(0, 1, 0, -1)]
    public void Nombres_negatifs_rejetes(int excl, int ra, int invExcl, int invRa)
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(
            SituationFamiliale.Celibataire, excl, ra, invExcl, invRa));

    [Fact]
    public void Invalides_exclusifs_superieurs_aux_enfants_rejetes()
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(
            SituationFamiliale.Marie, enfantsExclusifs: 1, invalidesExclusifs: 2));

    [Fact]
    public void Invalides_en_residence_alternee_superieurs_aux_enfants_rejetes()
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(
            SituationFamiliale.Marie, enfantsExclusifs: 3, enfantsResidenceAlternee: 1, invalidesResidenceAlternee: 2));

    [Theory]
    [InlineData(SituationFamiliale.Marie)]
    [InlineData(SituationFamiliale.Veuf)]
    public void Case_T_reservee_aux_celibataires_et_divorces(SituationFamiliale situation)
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(situation, enfantsExclusifs: 1, caseT: true));

    [Fact]
    public void Case_T_sans_enfant_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(SituationFamiliale.Celibataire, caseT: true));

    [Fact]
    public void Case_L_pour_un_marie_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(SituationFamiliale.Marie, caseL: true));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void Case_L_avec_enfant_a_charge_rejetee(int excl, int ra)
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(
            SituationFamiliale.Celibataire, excl, ra, caseL: true));

    [Theory]
    [InlineData(SituationFamiliale.Celibataire)]
    [InlineData(SituationFamiliale.Divorce)]
    [InlineData(SituationFamiliale.Veuf)]
    public void Invalidite_du_conjoint_sans_conjoint_rejetee(SituationFamiliale situation)
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer(
            situation, conditionConjoint: ConditionPersonnelle.Invalidite));

    [Theory]
    [InlineData(SituationFamiliale.Celibataire)]
    [InlineData(SituationFamiliale.Divorce)]
    [InlineData(SituationFamiliale.Veuf)]
    public void Ancien_combattant_seul_avec_enfant_a_charge_accepte_sans_effet_sur_la_demi_part(SituationFamiliale situation)
    {
        // J52, reprise de V221 : le foyer est accepté (la demi-part de la case W est seule exclue, CGI art. 195-1 f et 195-5 ; brochure IR 2026 SF p. 79).
        var exclusif = new SituationFoyer(situation, enfantsExclusifs: 1, conditionDeclarant: ConditionPersonnelle.AncienCombattant);
        var alterne = new SituationFoyer(situation, enfantsResidenceAlternee: 1, conditionDeclarant: ConditionPersonnelle.AncienCombattant);
        Assert.Equal(ConditionPersonnelle.AncienCombattant, exclusif.ConditionDeclarant);
        Assert.Equal(ConditionPersonnelle.AncienCombattant, alterne.ConditionDeclarant);
        _ = new SituationFoyer(situation, enfantsExclusifs: 1, conditionDeclarant: ConditionPersonnelle.Invalidite);
    }

    [Fact]
    public void Ancien_combattant_marie_avec_enfant_accepte()
        => _ = new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 1, conditionDeclarant: ConditionPersonnelle.AncienCombattant);

    [Fact]
    public void Situation_inconnue_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new SituationFoyer((SituationFamiliale)99));
}

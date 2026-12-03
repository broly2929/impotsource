using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// D51 (J31) : refus du calcul comme le simulateur officiel 2026 (consulté le 2026-12-03) quand un versement d'épargne retraite est saisi sans plafond (6PS, 6PT)
/// ou que la mise en commun des plafonds (6QR) est demandée sans les deux plafonds. Cas V147A à V147Q, foyers fictifs. Un plafond saisi à 0 est une saisie.
/// </summary>
public class RefusPlafondsEpargneRetraiteTests
{
    private const string M1 = "Le calcul n'est pas fait : vos versements sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez cette limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PS).";
    private const string M2 = "Le calcul n'est pas fait : les versements de votre conjoint ou partenaire sur un plan d'épargne retraite sont saisis sans la limite de leur déduction (plafond de déduction). Indiquez sa limite telle qu'elle est imprimée sur votre déclaration préremplie, dans la rubrique épargne retraite (case 6PT).";
    private const string M3 = "Le calcul n'est pas fait : la mise en commun des limites de déduction du couple est demandée (mutualisation des plafonds, case 6QR) sans les deux limites (plafonds de déduction). Indiquez la vôtre et celle de votre conjoint ou partenaire, telles qu'elles sont imprimées sur votre déclaration préremplie, dans la rubrique épargne retraite (cases 6PS et 6PT).";

    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    private static ResultatRevenuImposable Calc(bool couple, ChargesDeductibles charges)
    {
        var situation = new SituationFoyer(couple ? SituationFamiliale.Marie : SituationFamiliale.Celibataire);
        var foyer = couple
            ? new Foyer(situation, new RevenusPersonne(30_000m), new RevenusPersonne(20_000m), charges: charges)
            : new Foyer(situation, new RevenusPersonne(30_000m), charges: charges);
        return RevenuImposable.Calculer(foyer, Params);
    }

    private static MotifRefusEpargneRetraite[] Refus(bool couple, ChargesDeductibles charges)
        => Assert.Throws<RefusEpargneRetraiteException>(() => Calc(couple, charges)).Motifs.ToArray();

    [Fact]
    public void Les_textes_des_motifs_sont_ceux_du_rapport_du_verificateur()
    {
        Assert.Equal(M1, RefusEpargneRetraiteException.Texte(MotifRefusEpargneRetraite.PlafondDeclarant1Manquant));
        Assert.Equal(M2, RefusEpargneRetraiteException.Texte(MotifRefusEpargneRetraite.PlafondDeclarant2Manquant));
        Assert.Equal(M3, RefusEpargneRetraiteException.Texte(MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds));
    }

    [Fact]
    public void V147A_et_V147H_versement_6NS_sans_6PS_est_refuse_M1()
    {
        var motifs = Refus(false, new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, null)));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant1Manquant], motifs);
    }

    [Fact]
    public void V147C_versement_6NT_sans_6PT_est_refuse_M2()
    {
        var motifs = Refus(true, new ChargesDeductibles(PerDeclarant2: new VersementsPer(2_000m, null)));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant2Manquant], motifs);
    }

    [Fact]
    public void V147F_mise_en_commun_avec_6PS_manquant_est_refusee_M3_qui_prime()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, null), PerDeclarant2: new VersementsPer(0m, 4_000m), Mutualisation: true);
        Assert.Equal([MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds], Refus(true, charges));
    }

    [Fact]
    public void V147G_6NS_sans_6PS_avec_6PT_sans_mise_en_commun_est_refuse_M1()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, null), PerDeclarant2: new VersementsPer(0m, 4_000m));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant1Manquant], Refus(true, charges));
    }

    [Fact]
    public void V147J_mise_en_commun_avec_6PT_manquant_est_refusee_M3()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, 1_000m), Mutualisation: true);
        Assert.Equal([MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds], Refus(true, charges));
    }

    [Fact]
    public void V147N_mise_en_commun_seule_sans_aucun_versement_ni_plafond_est_refusee_M3()
    {
        Assert.Equal([MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds], Refus(true, new ChargesDeductibles(Mutualisation: true)));
    }

    [Fact]
    public void V147P_deux_plafonds_manquants_sans_mise_en_commun_donnent_M1_puis_M2()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, null), PerDeclarant2: new VersementsPer(1_000m, null));
        var e = Assert.Throws<RefusEpargneRetraiteException>(() => Calc(true, charges));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant1Manquant, MotifRefusEpargneRetraite.PlafondDeclarant2Manquant], e.Motifs.ToArray());
        Assert.Equal(M1 + " " + M2, e.Message);
    }

    [Fact]
    public void Le_refus_est_un_ArgumentException_et_le_message_de_M3_est_celui_du_motif()
    {
        var e = Assert.Throws<RefusEpargneRetraiteException>(() => Calc(true, new ChargesDeductibles(Mutualisation: true)));
        Assert.IsAssignableFrom<ArgumentException>(e);
        Assert.Equal(M3, e.Message);
    }

    [Fact]
    public void V147D_V147E_plafond_saisi_a_0_calcule_sans_deduction()
    {
        Assert.Equal(27_000m, Calc(false, new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, 0m))).RevenuImposable);
        Assert.Equal(45_000m, Calc(true, new ChargesDeductibles(PerDeclarant2: new VersementsPer(2_000m, 0m))).RevenuImposable);
    }

    [Fact]
    public void V147L_mise_en_commun_avec_un_plafond_a_0_calcule()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, 1_000m), PerDeclarant2: new VersementsPer(0m, 0m), Mutualisation: true);
        Assert.Equal(44_000m, Calc(true, charges).RevenuImposable);
    }

    [Fact]
    public void V147M_plafond_sans_versement_et_V147O_versement_a_0_sans_plafond_calculent()
    {
        Assert.Equal(27_000m, Calc(false, new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 4_710m))).RevenuImposable);
        Assert.Equal(27_000m, Calc(false, new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, null))).RevenuImposable);
    }

    [Fact]
    public void V147Q_mise_en_commun_avec_les_deux_plafonds_sans_versement_calcule()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(0m, 1_000m), PerDeclarant2: new VersementsPer(0m, 4_000m), Mutualisation: true);
        Assert.Equal(45_000m, Calc(true, charges).RevenuImposable);
    }

    [Fact]
    public void Sans_charges_ni_versement_le_calcul_n_est_pas_refuse()
    {
        Assert.Equal(27_000m, RevenuImposable.Calculer(new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m)), Params).RevenuImposable);
    }

    [Fact]
    public void Le_plafond_non_saisi_est_distinct_de_0_et_vaut_0_dans_le_plafond_disponible()
    {
        Assert.Null(new VersementsPer(0m, null).PlafondAnnee);
        Assert.Equal(0m, new VersementsPer(0m, 0m).PlafondAnnee);
        Assert.Equal(300m, new VersementsPer(0m, null, NonUtilisesN1: 300m).PlafondDisponible);
    }

    [Fact]
    public void Un_versement_de_1_euro_sans_plafond_est_refuse_M1()
    {
        var motifs = Refus(false, new ChargesDeductibles(PerDeclarant1: new VersementsPer(1m, null)));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant1Manquant], motifs);
    }

    [Fact]
    public void Un_versement_6NT_sans_6PT_avec_le_declarant_1_complet_et_sans_6QR_est_refuse_M2_seul()
    {
        var charges = new ChargesDeductibles(PerDeclarant1: new VersementsPer(2_000m, 4_000m), PerDeclarant2: new VersementsPer(1_000m, null));
        Assert.Equal([MotifRefusEpargneRetraite.PlafondDeclarant2Manquant], Refus(true, charges));
    }

    [Fact]
    public void Calculer_appele_directement_avec_mutualisation_et_un_plafond_absent_est_refuse_M3()
    {
        var ex = Assert.Throws<RefusEpargneRetraiteException>(() => EpargneRetraite.Calculer(new VersementsPer(2_000m, null), new VersementsPer(0m, 4_000m), mutualisation: true));
        Assert.Equal([MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds], ex.Motifs.ToArray());
    }
}

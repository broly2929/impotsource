using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Taux individualisés des conjoints (CGI art. 204 M).</summary>
public class TauxIndividualisePasTests
{
    [Fact]
    public void Conjoint_sans_revenu_I3()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(50_000m, 0m));
        Assert.Equal(4.0m, t.Foyer.Taux);
        Assert.Equal(4.0m, t.TauxDeclarant1);
        Assert.Equal(0.0m, t.TauxDeclarant2);
        Assert.Equal(2, t.ConjointRevenusFaibles);
    }

    [Fact]
    public void Revenus_egaux_I5_le_declarant_2_est_le_conjoint_aux_revenus_les_plus_faibles()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(40_000m, 40_000m));
        Assert.Equal(9.8m, t.TauxDeclarant1);
        Assert.Equal(9.8m, t.TauxDeclarant2);
        Assert.Equal(2, t.ConjointRevenusFaibles);
    }

    [Fact]
    public void Decote_de_la_personne_seule_pour_le_conjoint_faible_V80b()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(80_000m, 20_000m));
        Assert.Equal(13.2m, t.Foyer.Taux);
        Assert.Equal(16.4m, t.TauxDeclarant1);
        Assert.Equal(0.6m, t.TauxDeclarant2);
        Assert.Equal(126m, t.ConjointFaible.NumerateurE);
        Assert.Equal(20_000m, t.ConjointFaible.DenominateurF);
    }

    [Fact]
    public void Roles_inverses_quand_le_declarant_1_a_les_revenus_les_plus_faibles_NON_SOURCE()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(20_000m, 80_000m));
        Assert.Equal(0.6m, t.TauxDeclarant1);
        Assert.Equal(16.4m, t.TauxDeclarant2);
        Assert.Equal(1, t.ConjointRevenusFaibles);
    }

    [Fact]
    public void Revenus_communs_au_taux_du_foyer_et_moitie_au_conjoint_faible_I4()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(50_000m, 30_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m)));
        Assert.Equal(11.4m, t.Foyer.Taux);
        Assert.Equal(14.2m, t.TauxDeclarant1);
        Assert.Equal(6.7m, t.TauxDeclarant2);
        Assert.Equal(30_500m, t.ConjointFaible.RevenusPasB);
        Assert.Equal(33_500m, t.ConjointFaible.DenominateurF);
    }

    [Fact]
    public void Moitie_des_parts_pour_le_conjoint_faible_ENF()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(50_000m, 30_000m, enfants: 2));
        Assert.Equal(5.2m, t.Foyer.Taux);
        Assert.Equal(7.1m, t.TauxDeclarant1);
        Assert.Equal(2.1m, t.TauxDeclarant2);
    }

    [Fact]
    public void Impot_du_foyer_non_recouvre_tous_les_taux_a_zero_NON_SOURCE()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(20_000m, 0m));
        Assert.True(t.Foyer.ImpotNonMisEnRecouvrement);
        Assert.Equal(0m, t.TauxDeclarant1);
        Assert.Equal(0m, t.TauxDeclarant2);
    }

    [Fact]
    public void Taux_nuls_toutes_les_lignes_de_trace_ont_un_code_et_detail_conjoint_nul()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(20_000m, 0m));
        Assert.All(t.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Code)));
        Assert.Single(t.Trace, l => l.Code == CodesTrace.PasIndividualiseNuls);
        Assert.Equal(0m, t.ConjointFaible.NumerateurE);
        Assert.Equal(0m, t.ConjointFaible.DenominateurF);
        Assert.Equal(0m, t.ConjointFaible.Taux);
        Assert.Empty(t.ConjointFaible.Trace);
    }

    [Fact]
    public void Lignes_du_conjoint_faible_prefixees_par_la_constante()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(80_000m, 20_000m));
        Assert.Contains(t.Trace, l => l.Code == CodesTrace.ConjointFaibleTaux);
        Assert.Contains(t.Trace, l => l.Code == CodesTrace.ConjointFaibleImpotA);
    }

    [Fact]
    public void Detail_du_conjoint_faible_ne_porte_que_des_codes_connus_du_conjoint_faible()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(80_000m, 20_000m));
        Assert.Equal(7, t.ConjointFaible.Trace.Count);
        Assert.All(t.ConjointFaible.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Code)));
        Assert.All(t.ConjointFaible.Trace, l => Assert.StartsWith("pas.", l.Code, StringComparison.Ordinal));
        var lignes = t.Trace.Where(l => l.Code.StartsWith("pas.conjoint-faible", StringComparison.Ordinal)).ToList();
        Assert.Equal(7, lignes.Count);
        Assert.All(lignes, l => Assert.Contains(l.Code, CodesTrace.CodesConjointFaible));
        Assert.Equal(CodesTrace.CodesConjointFaible.Count, lignes.Select(l => l.Code).Distinct().Count());
        Assert.DoesNotContain(t.Trace, l => l.Code is CodesTrace.PasImpotA or CodesTrace.PasRevenusB or CodesTrace.PasRevenusC or CodesTrace.PasCreditD
            or CodesTrace.PasNumerateurE or CodesTrace.PasDenominateurF or CodesTrace.PasTaux);
    }

    [Fact]
    public void Ligne_du_conjoint_faible_Base_revenus_propres_nets_Montant_numero_du_declarant()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(80_000m, 20_000m));
        var ligne = Assert.Single(t.Trace, l => l.Code == CodesTrace.PasIndividualiseConjointFaible);
        Assert.Equal(2m, ligne.Montant);
        Assert.Equal(18_000m, ligne.Base);
    }

    [Fact]
    public void Taux_nul_204_H_II_tous_les_taux_a_zero_NON_SOURCE()
    {
        var foyer = PasOutils.EnCouple(32_000m, 20_000m, pas: new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true));
        var t = PasOutils.Individualise(foyer);
        Assert.True(t.Foyer.TauxNul204HII);
        Assert.Equal(0m, t.TauxDeclarant1);
        Assert.Equal(0m, t.TauxDeclarant2);
    }

    [Fact]
    public void Trace_avec_codes_et_references()
    {
        var t = PasOutils.Individualise(PasOutils.EnCouple(80_000m, 20_000m));
        Assert.Single(t.Trace, l => l.Code == CodesTrace.PasIndividualiseConjointFaible);
        Assert.Single(t.Trace, l => l.Code == CodesTrace.PasIndividualiseTaux1);
        Assert.Single(t.Trace, l => l.Code == CodesTrace.PasIndividualiseTaux2);
        Assert.All(t.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Personne_seule_ou_parametres_absents_rejetes()
    {
        var seul = PasOutils.Celibataire(40_000m);
        Assert.Throws<ArgumentException>(() => TauxPas.CalculerIndividualise(PasOutils.Impot(seul), seul, PasOutils.Params));
    }
}

using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

public class StructureTests
{
    [Fact]
    public void La_mention_legale_est_celle_de_SPEC_paragraphe_1()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m));
        Assert.Equal("Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.", r.MentionLegale);
    }

    [Fact]
    public void Sans_levier_applicable_la_seule_variante_est_la_situation_saisie()
    {
        var r = Outils.Optimiser(Outils.Celibataire(40_000m));
        var v = Assert.Single(r.Variantes);
        Assert.Equal("SAISIE", v.Identifiant);
        Assert.True(v.EstSituationSaisie);
        Assert.True(v.Calculable);
        Assert.Equal(r.SituationSaisie.Identifiant, v.Identifiant);
        Assert.Equal(0m, v.Ecart);
        // Les dons (7UF) sont toujours simulables ; aucun plafond PER saisi : pas d'effet PER.
        Assert.Equal(new[] { "DONS" }, r.EffetsMarginaux.Select(e => e.Levier));
    }

    [Fact]
    public void Les_sorties_viennent_du_moteur_impot_net_PS_total_RFR_taux_PAS()
    {
        // Foncier micro 10 000 : impôt dû 6 004, prélèvements sociaux 1 204 (cas R5 de la fiche J7, test RegularisationPasTests).
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var v = Outils.Optimiser(foyer).SituationSaisie;
        var moteur = ImpotFoyer.Calculer(foyer, Outils.Params);
        Assert.Equal(6_004m, v.ImpotNet);
        Assert.Equal(1_204m, v.PrelevementsSociauxDus);
        Assert.Equal(7_208m, v.TotalPaye);
        Assert.Equal(moteur.RfrRetenu, v.Rfr);
        Assert.Equal(moteur.PrelevementSource!.TauxFoyer.Taux, v.TauxPasFoyer);
        Assert.Same(foyer, v.Foyer);
    }

    [Fact]
    public void Le_total_paye_exclut_l_avance_8EA_et_le_PAS_deja_verse()
    {
        var foyer = new Foyer(
            Outils.Seul, new RevenusPersonne(Salaires: 40_000m), reductionsCredits: new ReductionsCreditsFoyer(Case8EA: 500m),
            prelevementSource: new PrelevementSourceFoyer(Case8HV: 3_000m));
        var v = Outils.Optimiser(foyer).SituationSaisie;
        Assert.Equal(3_904m, v.TotalPaye);
    }

    [Fact]
    public void Un_impot_negatif_est_une_restitution_dans_le_total()
    {
        var foyer = Outils.Celibataire(19_444m, reductions: new ReductionsCreditsFoyer(Case7DB: 1_000m, Case0DA: 1985));
        var v = Outils.Optimiser(foyer).SituationSaisie;
        Assert.Equal(-454m, v.TotalPaye);
    }

    [Fact]
    public void Les_parametres_sans_PAS_sont_refuses_explicitement()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Optimiseur.Optimiser(new EntreeOptimisation(Outils.Celibataire(40_000m), new AlternativesSaisies(), null), Outils.ParamsSansPas));
        Assert.Contains("PAS", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_arguments_null_sont_refuses()
    {
        Assert.Throws<ArgumentNullException>(() => Optimiseur.Optimiser(null!, Outils.Params));
        Assert.Throws<ArgumentNullException>(() => Optimiseur.Optimiser(new EntreeOptimisation(Outils.Celibataire(1m), new AlternativesSaisies(), null), null!));
    }

    [Fact]
    public void Une_situation_saisie_refusee_par_le_moteur_est_signalee_sans_comparaison()
    {
        var foyer = Outils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 16_000m));
        var exception = Assert.Throws<InvalidOperationException>(() => Outils.Optimiser(foyer));
        Assert.Contains("4BE", exception.Message, StringComparison.Ordinal);
    }
}

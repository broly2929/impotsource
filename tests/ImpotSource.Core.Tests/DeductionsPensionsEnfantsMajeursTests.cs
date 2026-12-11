using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Montant déduit par pension d'enfant majeur exposé par le moteur (J51 passe B) : min(versé ; plafond), plafond doublé si demandé (CGI art. 156 II 2°), dans l'ordre des pensions
/// saisies ; et forfait d'hébergement d'un enfant majeur (BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 220-250 ; brochure IR 2026 p. 228). Foyers fictifs.
/// </summary>
public class DeductionsPensionsEnfantsMajeursTests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    [Fact]
    public void Le_resultat_des_pensions_liste_les_deductions_dans_l_ordre_des_pensions_saisies()
    {
        var pensions = new[] { new PensionEnfantMajeur(8_000m), new PensionEnfantMajeur(4_000m), new PensionEnfantMajeur(13_710m, PlafondDouble: true), new PensionEnfantMajeur(20_000m, PlafondDouble: true) };
        var r = PensionsAlimentaires.Calculer(pensions, 500m, P.RevenuImposable);
        Assert.Equal(new[] { 6_855m, 4_000m, 13_710m, 13_710m }, r.DeductionsPensionsEnfantsMajeurs);
        Assert.Equal(6_855m + 4_000m + 13_710m + 13_710m + 500m, r.Total);
    }

    [Fact]
    public void Sans_pension_la_liste_est_vide()
        => Assert.Empty(PensionsAlimentaires.Calculer([], 500m, P.RevenuImposable).DeductionsPensionsEnfantsMajeurs);

    [Fact]
    public void Le_resultat_du_foyer_expose_les_deductions_par_pension()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m),
            charges: new ChargesDeductibles(PensionsEnfantsMajeurs: [new PensionEnfantMajeur(5_000m), new PensionEnfantMajeur(8_000m)]));
        var r = ImpotFoyer.Calculer(foyer, P);
        Assert.Equal(new[] { 5_000m, 6_855m }, r.RevenuImposable.DeductionsPensionsEnfantsMajeurs);
    }

    [Fact]
    public void Le_resultat_du_foyer_sans_charges_n_expose_aucune_deduction()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m));
        Assert.Empty(ImpotFoyer.Calculer(foyer, P).RevenuImposable.DeductionsPensionsEnfantsMajeurs);
    }

    [Fact]
    public void Forfait_d_hebergement__4075_et_double_pour_un_enfant_marie_ou_pacse_seulement()
    {
        var r = FabriqueParametres.Rattachement(2025);
        Assert.Equal(4_075m, r.ForfaitHebergement(SituationRattache.CelibataireSansEnfant));
        Assert.Equal(8_150m, r.ForfaitHebergement(SituationRattache.MarieOuPacse));
        Assert.Equal(4_075m, r.ForfaitHebergement(SituationRattache.CelibataireChargeDeFamille));
    }
}

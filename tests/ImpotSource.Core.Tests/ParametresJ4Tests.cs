using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Paramètres de test (valeurs de la fiche J4, revenus 2025), construits à la main pour isoler Core de Regles, et validation de leurs invariants.</summary>
public class ParametresJ4Tests
{
    private static SourceFiscale S(string reference) => new("revenus 2025 / imposition 2026", reference, "2026-11-28");

    private static ParametreFiscal P(decimal v, string reference) => new(v, S(reference));

    internal static ParametresRevenuImposable Parametres(
        decimal tauxSalaires = 0.10m, decimal minimumSalaires = 509m, decimal plafondSalaires = 14_555m,
        decimal tauxPensions = 0.10m, decimal minimumPensions = 454m, decimal plafondPensions = 4_439m,
        decimal montant1 = 2_822m, decimal seuil1 = 17_670m, decimal montant2 = 1_411m, decimal seuil2 = 28_430m,
        decimal plafondEnfantMajeur = 6_855m, decimal coefficientEnfant = 2m)
        => new(
            P(tauxSalaires, "CGI art. 83 3° (test taux)"), P(minimumSalaires, "CGI art. 83 3° (test minimum)"), P(plafondSalaires, "CGI art. 83 3° (test plafond)"),
            P(tauxPensions, "CGI art. 158 5 a (test taux)"), P(minimumPensions, "CGI art. 158 5 a (test minimum)"), P(plafondPensions, "CGI art. 158 5 a (test plafond)"),
            P(montant1, "CGI art. 157 bis (test montant 1)"), P(seuil1, "CGI art. 157 bis (test seuil 1)"),
            P(montant2, "CGI art. 157 bis (test montant 2)"), P(seuil2, "CGI art. 157 bis (test seuil 2)"),
            P(plafondEnfantMajeur, "CGI art. 156 II 2° (test plafond enfant)"), P(coefficientEnfant, "CGI art. 156 II 2° (test coefficient)"),
            new ParametreArrondi(S("CGI art. 193 (test)")));

    [Fact]
    public void Parametres_valides_acceptes()
    {
        var p = Parametres();
        Assert.Equal(509m, p.MinimumDeductionSalaires.Valeur);
        Assert.Equal(2m, p.CoefficientPlafondEnfantMarieOuChargeDeFamille.Valeur);
    }

    [Fact]
    public void Parametres_incoherents_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => Parametres(tauxSalaires: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(tauxSalaires: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(tauxPensions: 1.2m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(minimumSalaires: 14_555m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(minimumPensions: 5_000m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(minimumSalaires: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(seuil1: 28_430m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(montant2: 2_822m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(montant2: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(plafondEnfantMajeur: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Parametres(coefficientEnfant: 1m));
    }

    [Fact]
    public void Parametre_nul_rejete()
    {
        var p = Parametres();
        Assert.Throws<ArgumentNullException>(() => new ParametresRevenuImposable(
            null!, p.MinimumDeductionSalaires, p.PlafondDeductionSalaires, p.TauxAbattementPensions, p.MinimumAbattementPensions,
            p.PlafondAbattementPensions, p.AbattementSpecialMontant1, p.AbattementSpecialSeuil1, p.AbattementSpecialMontant2,
            p.AbattementSpecialSeuil2, p.PlafondPensionEnfantMajeur, p.CoefficientPlafondEnfantMarieOuChargeDeFamille, p.Arrondi));
    }
}

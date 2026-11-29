using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Invariants de <see cref="ParametresReductionsCredits"/> construit à la main.</summary>
public class ParametresJ6Tests
{
    private static ParametreFiscal P(decimal v) => new(v, new SourceFiscale("revenus 2025 / imposition 2026", "test J6", "2026-11-28"));

    private static ParametresReductionsCredits Construire(
        decimal taux66 = 0.66m, decimal limite = 0.2m, decimal taux75 = 0.75m, decimal ud = 1_000m, decimal uq = 2_000m, decimal duree = 5m,
        decimal sadTaux = 0.5m, decimal sadBase = 12_000m, decimal sadMaj = 1_500m, decimal sadMajRa = 750m, decimal sadMax = 15_000m,
        decimal sad1 = 15_000m, decimal sad1Max = 18_000m, decimal sadInval = 20_000m, decimal age = 65m,
        decimal gardeTaux = 0.5m, decimal gardePlafond = 3_500m, decimal gardeRa = 1_750m,
        decimal college = 61m, decimal lycee = 153m, decimal sup = 183m, decimal coef = 0.5m,
        decimal syndTaux = 0.66m, decimal syndLimite = 0.01m, decimal plafond = 10_000m, decimal seuil = 61m, int annee = 2025, bool arrondiNul = false)
        => new(
            P(taux66), P(limite), P(taux75), P(ud), P(uq), P(duree), P(sadTaux), P(sadBase), P(sadMaj), P(sadMajRa), P(sadMax), P(sad1), P(sad1Max), P(sadInval), P(age),
            P(gardeTaux), P(gardePlafond), P(gardeRa), P(college), P(lycee), P(sup), P(coef), P(syndTaux), P(syndLimite), P(plafond), P(seuil),
            arrondiNul ? null! : new ParametreArrondi(new SourceFiscale("revenus 2025 / imposition 2026", "arrondi", "2026-11-28")), annee);

    [Fact]
    public void Parametres_valides_acceptes()
    {
        var p = Construire();
        Assert.Equal(0.66m, p.DonsTauxDroitCommun.Valeur);
        Assert.Equal(2025, p.AnneeRevenus);
        Assert.Equal(10_000m, p.PlafondAvantagesFiscaux.Valeur);
    }

    [Fact]
    public void Parametres_incoherents_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => Construire(taux66: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(taux66: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(limite: 1.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(taux75: 0.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(ud: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(uq: 999m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(duree: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(duree: 2.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sadBase: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sadMajRa: 1_500m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sadMax: 11_999m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sad1: 11_999m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sad1Max: 14_999m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(age: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(age: 65.5m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(gardeRa: 3_501m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(college: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(lycee: 60m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(sup: 152m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(coef: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(syndLimite: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(plafond: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(seuil: -1m));
        Assert.ThrowsAny<ArgumentException>(() => Construire(annee: 1999));
    }

    [Fact]
    public void Parametre_nul_rejete()
    {
        Assert.Throws<ArgumentNullException>(() => Construire(arrondiNul: true));
    }

    [Fact]
    public void Parametres_du_foyer_rejettent_null()
    {
        var f = FabriqueParametres.Foyer(2025);
        Assert.Throws<ArgumentNullException>(() => new ParametresFoyer(f.Impot, f.RevenuImposable, f.Cehr, f.Cdhr, f.Categories, null!));
    }
}

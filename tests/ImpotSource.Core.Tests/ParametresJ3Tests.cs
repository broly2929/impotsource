using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Paramètres de test (valeurs de la fiche J3, revenus 2025), construits à la main pour isoler Core de Regles, et validation de leurs invariants.</summary>
public class ParametresJ3Tests
{
    private static SourceFiscale S(string reference) => new("revenus 2025 / imposition 2026", reference, "2026-11-28");

    private static ParametreFiscal P(decimal v, string reference = "CGI (test)") => new(v, S(reference));

    internal static ParametreArrondi Arrondi() => new(S("CGI art. 1657, 1 (test)"));

    internal static ParametresDecote Decote(decimal forfaitSeul = 897m, decimal forfaitCommun = 1_483m, decimal coefficient = 0.4525m)
        => new(P(forfaitSeul, "CGI art. 197 I-4 a (test forfait seul)"), P(forfaitCommun, "CGI art. 197 I-4 a (test forfait commun)"),
            P(coefficient, "CGI art. 197 I-4 a (test coefficient)"), Arrondi());

    internal static ParametresCehr Cehr(decimal coefficientLissage = 1.5m, decimal seuil2Seul = 500_000m, decimal seuil2Commun = 1_000_000m, decimal taux1 = 0.03m)
        => new(P(250_000m, "CGI art. 223 sexies I-1 (test)"), P(seuil2Seul, "CGI art. 223 sexies I-1 (test)"),
            P(500_000m, "CGI art. 223 sexies I-1 (test)"), P(seuil2Commun, "CGI art. 223 sexies I-1 (test)"),
            P(taux1, "CGI art. 223 sexies I-1 (test)"), P(0.04m, "CGI art. 223 sexies I-1 (test)"),
            P(coefficientLissage, "CGI art. 223 sexies II-1 (test)"), Arrondi());

    internal static ParametresCdhr Cdhr(decimal tauxMinimal = 0.20m, decimal plafondSeul = 330_000m, decimal majoration = 1_500m)
        => new(P(250_000m, "CGI art. 224 I (test)"), P(500_000m, "CGI art. 224 I (test)"), P(tauxMinimal, "CGI art. 224 III 1° (test)"),
            P(majoration, "CGI art. 224 III 2° (test)"), P(12_500m, "CGI art. 224 III 2° (test)"),
            P(plafondSeul, "CGI art. 224 V (test)"), P(660_000m, "CGI art. 224 V (test)"), P(0.825m, "CGI art. 224 V (test)"), Arrondi());

    [Fact]
    public void Parametres_valides_acceptes()
    {
        Assert.Equal(897m, Decote().ForfaitPersonneSeule.Valeur);
        Assert.Equal(1.5m, Cehr().CoefficientLissage.Valeur);
        Assert.Equal(0.20m, Cdhr().TauxMinimal.Valeur);
        Assert.Equal(897m, new ParametresImpot(ParametresQuotientFamilialTests.Parametres(), Decote()).Decote.ForfaitPersonneSeule.Valeur);
    }

    [Fact]
    public void Decote_incoherente_rejetee()
    {
        Assert.ThrowsAny<ArgumentException>(() => Decote(forfaitSeul: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Decote(forfaitCommun: -1m));
        Assert.ThrowsAny<ArgumentException>(() => Decote(coefficient: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Decote(coefficient: 1.1m));
    }

    [Fact]
    public void Cehr_incoherente_rejetee()
    {
        Assert.ThrowsAny<ArgumentException>(() => Cehr(coefficientLissage: 0.9m));
        Assert.ThrowsAny<ArgumentException>(() => Cehr(seuil2Seul: 250_000m));
        Assert.ThrowsAny<ArgumentException>(() => Cehr(seuil2Commun: 400_000m));
        Assert.ThrowsAny<ArgumentException>(() => Cehr(taux1: 1.2m));
    }

    [Fact]
    public void Cdhr_incoherente_rejetee()
    {
        Assert.ThrowsAny<ArgumentException>(() => Cdhr(tauxMinimal: 0m));
        Assert.ThrowsAny<ArgumentException>(() => Cdhr(plafondSeul: 250_000m));
        Assert.ThrowsAny<ArgumentException>(() => Cdhr(majoration: -1m));
    }

    [Fact]
    public void Parametres_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => new ParametresDecote(null!, P(1m), P(0.5m), Arrondi()));
        Assert.Throws<ArgumentNullException>(() => new ParametresImpot(null!, Decote()));
        Assert.Throws<ArgumentNullException>(() => new ParametresImpot(ParametresQuotientFamilialTests.Parametres(), null!));
    }
}

using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Seuil de recouvrement du solde (J52, passe 2b) : <c>recouvrement.json</c> des millésimes 2024 et 2025 (CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60).</summary>
public class RecouvrementParametresTests
{
    [Theory]
    [InlineData(2024, "revenus 2024 / imposition 2025")]
    [InlineData(2025, "revenus 2025 / imposition 2026")]
    public void Seuil_de_12_euros_source_pour_chaque_millesime(int millesime, string libelle)
    {
        var p = FabriqueParametres.Recouvrement(millesime).SeuilRecouvrementSolde;
        Assert.Equal(12m, p.Valeur);
        Assert.Equal(libelle, p.Source.Millesime);
        Assert.Equal("2026-12-09", p.Source.DateVerification);
        Assert.Contains("CGI art. 1657, 2", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("BOI-IR-LIQ-20-20-40", p.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_foyer_porte_le_seuil_de_recouvrement_des_deux_millesimes()
    {
        Assert.Equal(12m, FabriqueParametres.Foyer(2024).Recouvrement!.SeuilRecouvrementSolde.Valeur);
        Assert.Equal(12m, FabriqueParametres.Foyer(2025).Recouvrement!.SeuilRecouvrementSolde.Valeur);
    }

    [Fact]
    public void Millesime_sans_parametres_refuse()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Recouvrement(2023));
}

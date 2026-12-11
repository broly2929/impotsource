using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Référence exacte des 6 855 € (J52, étape 0) : fiche du verificateur-fiscal du 2026-12-09, valeur inchangée.</summary>
public class References6855Tests
{
    [Fact]
    public void Plafond_pension_enfant_majeur_cite_la_loi_de_finances_et_son_application_a_2025()
    {
        var p = FabriqueParametres.RevenuImposable(2025).PlafondPensionEnfantMajeur;
        Assert.Equal(6_855m, p.Valeur);
        Assert.Contains("art. 4, I, A", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4, II, A", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("en vigueur depuis le 2026-07-01, consultée le 2026-12-09", p.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Abattement_de_rattachement_cite_196_B_alinea_2_la_loi_de_finances_et_le_bofip_exact()
    {
        var p = FabriqueParametres.Rattachement(2025).AbattementParPersonne;
        Assert.Equal(6_855m, p.Valeur);
        Assert.Contains("CGI art. 196 B, second alinéa, 1re phrase (LEGIARTI000053542632, en vigueur depuis le 2026-02-21)", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4, I, A", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4, II, A", p.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("BOI-IR-LIQ-10-10-10-20-20140502 § 420", p.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("BOI-IR-LIQ-10-10-20-20160229", p.Source.Reference, StringComparison.Ordinal);
    }
}

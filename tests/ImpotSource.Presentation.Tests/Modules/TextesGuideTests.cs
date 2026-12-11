using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Tests;

public class TextesGuideTests
{
    [Theory]
    [InlineData(TextesGuide.LibelleGuide, TextesGuide.NomGuide)]
    [InlineData(TextesGuide.LibelleGlossaire, TextesGuide.NomGlossaire)]
    public void Le_bouton_porte_la_touche_d_acces_G_et_le_nom_accessible_est_le_meme_sans_soulignement(string bouton, string nom)
    {
        Assert.Equal(1, bouton.Count(c => c == '_'));
        Assert.Equal("g", bouton[(bouton.IndexOf('_', StringComparison.Ordinal) + 1)..][..1]);
        Assert.Equal(bouton.Replace("_", string.Empty, StringComparison.Ordinal), nom);
    }
}

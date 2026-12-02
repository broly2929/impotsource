using System.Text;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// J23a (diagnostic des échecs Windows, 0.22.0 ; correctif 0.22.1) — non-régression.
/// L'empreinte de la licence de PdfPig était calculée sur les octets bruts d'un fichier texte : dans un checkout CRLF, elle changeait sans que la licence change
/// (reproduit le 2026-12-02 dans un clone converti en CRLF). Elle est désormais calculée après normalisation des fins de ligne en LF
/// (<c>LicencesTiersTests.EmpreinteNormalisee</c>), ce qui garde valable l'empreinte calculée sous LF.
/// </summary>
public class FinsDeLigneLicencesTiersTests
{
    [Fact]
    public void L_empreinte_de_la_licence_de_PdfPig_ne_depend_pas_des_fins_de_ligne_du_checkout()
    {
        var octetsLf = File.ReadAllBytes(Path.Combine(SourcesAppTests.RacineDuDepot(), "tools", "licences-tiers", "PdfPig-0.1.16-LICENSE.txt"));
        var texte = Encoding.UTF8.GetString(octetsLf).ReplaceLineEndings("\n");
        var octetsCheckoutCrlf = Encoding.UTF8.GetBytes(texte.Replace("\n", "\r\n", StringComparison.Ordinal));

        Assert.Equal(LicencesTiersTests.EmpreinteAttendue, LicencesTiersTests.EmpreinteNormalisee(octetsCheckoutCrlf));
        Assert.Equal(LicencesTiersTests.EmpreinteAttendue, LicencesTiersTests.EmpreinteNormalisee(octetsLf));
    }
}

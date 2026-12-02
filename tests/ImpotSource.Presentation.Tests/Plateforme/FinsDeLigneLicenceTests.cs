using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests.Plateforme;

/// <summary>
/// J23a (diagnostic des échecs Windows, 0.22.0 ; correctif 0.22.1) — non-régression.
/// <c>InformationsApplication.TexteLicenceMit</c> est issu d'une chaîne brute multi-ligne (<c>"""</c>) : le compilateur C# y recopie les fins de ligne du fichier source.
/// Dans un checkout CRLF de <c>InformationsApplication.cs</c>, la constante contenait donc « \r\n » (reproduit le 2026-12-02 dans un clone converti en CRLF).
/// Le texte est désormais normalisé en « \n », quelles que soient les fins de ligne du source ; la normalisation est testée directement sur une entrée CRLF.
/// </summary>
public class FinsDeLigneLicenceTests
{
    [Fact]
    public void La_normalisation_des_fins_de_ligne_du_texte_MIT_remplace_CRLF_et_CR_par_LF()
    {
        Assert.Equal("a\nb\nc\n", InformationsApplication.NormaliserFinsDeLigne("a\r\nb\rc\n"));
    }

    // Garde du câblage : n'agit que sur un source compilé en CRLF (checkout Windows) ; sous Linux (source LF), il passerait même sans normalisation.
    [Fact]
    public void Le_texte_MIT_ne_contient_que_des_fins_de_ligne_LF()
    {
        Assert.DoesNotContain('\r', InformationsApplication.TexteLicenceMit);
        Assert.Contains('\n', InformationsApplication.TexteLicenceMit);
    }
}

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C5 — bouton inactif ⇒ raison visible : infobulle liée, visible aussi bouton inactif.</summary>
public class CharteC5Tests
{
    [Fact]
    public void C5_tout_bouton_a_IsEnabled_lie_porte_une_infobulle_liee_visible_inactif()
    {
        var lies = CharteXaml.Elements().Where(x => x.E.Nom() is "Button" or "ToggleButton" or "MenuItem" && CharteXaml.EstLie(x.E.Attr("IsEnabled"))).ToList();
        var ecarts = lies
            .Where(x => !CharteXaml.EstLie(x.E.Attr("ToolTip")) || x.E.Attr("ToolTipService.ShowOnDisabled") != "True")
            .Select(x => x.E.VersEcart(CharteXaml.Normaliser(x.E.Attr("IsEnabled")!), "Content " + x.E.Attr("Content")));
        CharteXaml.Verifier("C5", ecarts, lies.Count);
    }
}

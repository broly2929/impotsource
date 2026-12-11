using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C11 — lecteur d'écran : nom accessible sur tout contrôle, niveau de titre sur chaque titre de section.</summary>
public class CharteC11Tests
{
    private static readonly string[] Controles = { "TextBox", "ComboBox", "PasswordBox", "ListBox", "DataGrid", "TabControl", "Expander" };
    private static readonly string[] Boutons = { "Button", "CheckBox", "RadioButton" };

    private static bool PorteUnNom(XElement e) =>
        e.Attr("AutomationProperties.Name") is not null || e.Attr("AutomationProperties.LabeledBy") is not null || (e.Nom() == "Expander" && e.Attr("Header") is not null);

    private static bool ContenuLitteral(XElement e)
    {
        var c = e.Attr("Content");
        return c is not null && (!c.StartsWith('{') || c.StartsWith("{x:Static", StringComparison.Ordinal));
    }

    [Fact]
    public void C11a_tout_controle_a_un_nom_accessible()
    {
        var controles = CharteXaml.Elements().Where(x => Controles.Contains(x.E.Nom()) || (Boutons.Contains(x.E.Nom()) && !ContenuLitteral(x.E))).ToList();
        var ecarts = controles.Where(x => !PorteUnNom(x.E)).Select(x => x.E.VersEcart(detail: "ni AutomationProperties.Name ni LabeledBy"));
        CharteXaml.Verifier("C11a", ecarts, controles.Count);
    }

    private static bool StyleANiveau(XElement? style) =>
        style is not null && style.Elements().Any(s => s.Nom() == "Setter" && s.Attr("Property") == "AutomationProperties.HeadingLevel");

    [Fact]
    public void C11b_chaque_titre_de_section_a_un_niveau_de_titre()
    {
        var ecarts = new List<Ecart>();
        // Un style de titre sans niveau est UN écart (il couvre tous les titres qui l'emploient) ; un titre qui emploie un style inconnu ou sans niveau, sans niveau local, ne compte pas en plus.
        var styles = CharteXaml.Elements().Where(x => x.E.Nom() == "Style" && x.E.Attr("Key") is "TitreSection" or "SousTitre").ToList();
        var titres = CharteXaml.Elements().Where(x => x.E.Nom() == "TextBlock" && x.E.Attr("Style") is "{StaticResource TitreSection}" or "{StaticResource SousTitre}").ToList();
        foreach (var (_, style) in styles)
        {
            if (!StyleANiveau(style))
            {
                ecarts.Add(style.VersEcart(style.Attr("Key"), "style sans setter AutomationProperties.HeadingLevel"));
            }
        }

        foreach (var (_, t) in titres)
        {
            var cle = t.Attr("Style")!.Replace("{StaticResource ", "", StringComparison.Ordinal).TrimEnd('}');
            if (t.Attr("AutomationProperties.HeadingLevel") is null && CharteXaml.StyleDe(t, cle) is null)
            {
                ecarts.Add(t.VersEcart(cle, "style introuvable"));
            }
        }

        CharteXaml.Verifier("C11b", ecarts, styles.Count + titres.Count);
    }
}

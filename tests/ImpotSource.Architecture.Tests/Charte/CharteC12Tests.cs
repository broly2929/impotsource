using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C12 (heuristiques : un geste d'aide se reconnaît à Content="?" ou à un style dont la clé contient « Aide » ; C12d (J49) exige dans chaque vue cadre un bouton Click="SurOuvrirGuide" dont le Content porte une touche d'accès « _ » et dont le nom accessible n'en porte pas) — aide : un seul geste « ? » (ToggleButton de style BoutonAideChamp, défini une seule fois dans App.xaml), présent dans le gabarit de champ ; guide ouvrable depuis chaque vue cadre.</summary>
public class CharteC12Tests
{
    private const string StyleAide = "{StaticResource BoutonAideChamp}";

    private static bool EstGesteAide(XElement e) =>
        e.Nom() is "Button" or "ToggleButton" && (e.Attr("Content") == "?" || e.Attr("Style")?.Contains("Aide", StringComparison.Ordinal) == true);

    [Fact]
    public void C12a_un_seul_style_d_aide_dans_App()
    {
        var ecarts = new List<Ecart>();
        var style = CharteXaml.Documents["App.xaml"].Descendants().FirstOrDefault(s => s.Nom() == "Style" && s.Attr("Key") == "BoutonAideChamp" && s.Attr("TargetType") == "ToggleButton");
        if (style is null)
        {
            ecarts.Add(new Ecart("App.xaml", "Style", "BoutonAideChamp", 0, "style absent"));
        }

        ecarts.AddRange(CharteXaml.Elements()
            .Where(x => x.Fichier != "App.xaml" && x.E.Nom() == "Style" && x.E.Attr("Key")?.Contains("Aide", StringComparison.Ordinal) == true && x.E.Attr("TargetType") is "Button" or "ToggleButton")
            .Select(x => x.E.VersEcart(x.E.Attr("Key"), "style d'aide local (TargetType " + x.E.Attr("TargetType") + ")")));
        CharteXaml.Verifier("C12a", ecarts, 1 + CharteXaml.Elements().Count(x => x.Fichier != "App.xaml" && x.E.Nom() == "Style"));
    }

    [Fact]
    public void C12b_tout_geste_d_aide_est_un_ToggleButton_du_style_commun_sans_Click()
    {
        var gestes = CharteXaml.Elements().Where(x => EstGesteAide(x.E)).ToList();
        var ecarts = gestes
            .Where(x => (x.E.Nom() != "ToggleButton" || x.E.Attr("Style") != StyleAide || x.E.Attr("Click") is not null))
            .Select(x => x.E.VersEcart("?" + (x.E.Attr("AutomationProperties.Name") is { } n ? " " + CharteXaml.Normaliser(n) : ""), "style " + x.E.Attr("Style") + ", Click " + x.E.Attr("Click")));
        CharteXaml.Verifier("C12b", ecarts, gestes.Count);
    }

    [Fact]
    public void C12c_le_gabarit_de_champ_contient_le_geste_d_aide()
    {
        var gabarit = CharteXaml.Documents["App.xaml"].Descendants().First(d => d.Nom() == "DataTemplate" && d.Attr("Key") == "ChampSaisieGabarit");
        var ecarts = new List<Ecart>();
        if (!gabarit.Descendants().Any(t => t.Nom() == "ToggleButton" && t.Attr("Style") == StyleAide))
        {
            ecarts.Add(gabarit.VersEcart("ChampSaisieGabarit", "aucun ToggleButton d'aide"));
        }

        CharteXaml.Verifier("C12c", ecarts, 1);
    }

    /// <summary>Valeur d'un attribut littéral ou d'une constante de <c>TextesGuide</c> citée par <c>{x:Static mo:TextesGuide.Nom}</c> ; null sinon.</summary>
    private static string? Constante(string? attribut)
    {
        const string debut = "{x:Static mo:TextesGuide.";
        if (attribut is null || !attribut.StartsWith(debut, StringComparison.Ordinal))
        {
            return attribut;
        }

        return (string?)typeof(ImpotSource.Presentation.Modules.TextesGuide).GetField(attribut[debut.Length..^1])?.GetRawConstantValue();
    }

    [Fact]
    public void C12d_chaque_vue_cadre_ouvre_le_guide_du_module()
    {
        var cadres = CharteXaml.Fichiers().Where(f => f.Fichier.StartsWith("VueCadre", StringComparison.Ordinal)).ToList();
        var ecarts = cadres
            .Where(f => !f.Doc.Descendants().Any(b => b.Nom() == "Button" && b.Attr("Click") == "SurOuvrirGuide"
                && Constante(b.Attr("Content")) is { } c && c.Contains('_', StringComparison.Ordinal)
                && Constante(b.Attr("AutomationProperties.Name")) is { Length: > 0 } nom && !nom.Contains('_', StringComparison.Ordinal)))
            .Select(f => f.Doc.Root!.VersEcart("guide", "aucun bouton SurOuvrirGuide avec touche d'accès et nom accessible sans soulignement"));
        CharteXaml.Verifier("C12d", ecarts, cadres.Count);
    }
}

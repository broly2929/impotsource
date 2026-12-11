using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C7 — phrases de blocage ou d'état annoncées au lecteur d'écran (AutomationProperties.LiveSetting).</summary>
public class CharteC7Tests
{
    private static readonly Regex Chemin = new(@"^\{Binding (?:[\w.]*\.)?(PhraseBlocage|PhraseACompleter|Motif|Erreur|Message\w*)\}$", RegexOptions.CultureInvariant);

    private static bool UtiliseTexteErreur(XElement t) =>
        t.Attr("Style") == "{StaticResource TexteErreur}"
        || t.Elements().Where(p => p.Nom() == "TextBlock.Style").SelectMany(p => p.Elements()).Any(s => s.Attr("BasedOn") == "{StaticResource TexteErreur}");

    /// <summary>Le style TexteErreur d'App.xaml porte le setter LiveSetting (Polite) : un élément qui l'utilise (ou en dérive) est couvert sans attribut local.</summary>
    private static bool StyleTexteErreurPorteLiveSetting() =>
        CharteXaml.Documents["App.xaml"].Root!.Descendants().Where(s => s.Nom() == "Style" && s.Attr("Key") == "TexteErreur")
            .Any(s => s.Elements().Any(p => p.Nom() == "Setter" && p.Attr("Property") == "AutomationProperties.LiveSetting" && p.Attr("Value") is "Polite" or "Assertive"));

    [Fact]
    public void C7_le_style_TexteErreur_porte_un_LiveSetting()
    {
        Assert.True(StyleTexteErreurPorteLiveSetting());
    }

    [Fact]
    public void C7_Assertive_seulement_pour_les_fenetres_de_mot_de_passe_et_de_protection_qui_l_utilisent()
    {
        var assertives = CharteXaml.Elements().Where(x => x.E.Attr("AutomationProperties.LiveSetting") == "Assertive").Select(x => x.Fichier).Distinct().Order().ToArray();
        Assert.Equal(new[] { "FenetreMotDePasse.xaml", "FenetreProtection.xaml" }, assertives);
    }

    [Fact]
    public void C7_toute_phrase_de_blocage_ou_d_etat_porte_un_LiveSetting()
    {
        var textes = CharteXaml.Elements().Where(x => x.E.Nom() == "TextBlock" && x.E.Attr("Style") != "{StaticResource Note}").ToList();
        var ecarts = textes
            .Where(x => (x.E.Attr("Text") is { } t && Chemin.IsMatch(CharteXaml.Normaliser(t))) || UtiliseTexteErreur(x.E))
            .Where(x => x.E.Attr("AutomationProperties.LiveSetting") is not ("Polite" or "Assertive"))
            .Where(x => !(UtiliseTexteErreur(x.E) && StyleTexteErreurPorteLiveSetting()))
            .Select(x => x.E.VersEcart(x.E.Attr("Text") is null ? "TexteErreur" : null));
        CharteXaml.Verifier("C7", ecarts, textes.Count);
    }
}

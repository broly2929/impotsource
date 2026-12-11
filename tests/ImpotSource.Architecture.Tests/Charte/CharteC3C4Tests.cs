using System.Globalization;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C3 — une action principale par écran (style ActionPrincipale) ; C4 — au plus 4 boutons visibles par zone.</summary>
public class CharteC3C4Tests
{
    private static readonly string[] ParEcranExactement =
    {
        "VueCadreIr.xaml", "VueCadreLmnp.xaml", "VueCadreTaxeFonciere.xaml", "FenetreRelectureImport.xaml", "FenetreRevueImport.xaml", "FenetreExemples.xaml", "FenetreMotDePasse.xaml", "FenetreProtection.xaml", "VueAccueil.xaml",
    };

    [Fact]
    public void C3_une_seule_action_principale_de_style_ActionPrincipale_par_ecran()
    {
        var ecarts = new List<Ecart>();
        var style = CharteXaml.Documents["App.xaml"].Descendants().FirstOrDefault(x => x.Nom() == "Style" && x.Attr("Key") == "ActionPrincipale" && x.Attr("TargetType") == "Button");
        if (style is null)
        {
            ecarts.Add(new Ecart("App.xaml", "Style", "ActionPrincipale", 0, "style absent"));
        }

        foreach (var (fichier, doc) in CharteXaml.Fichiers())
        {
            var n = doc.Descendants().Count(x => x.Nom() == "Button" && x.Attr("Style") == "{StaticResource ActionPrincipale}");
            var exact = ParEcranExactement.Contains(fichier);
            if ((exact && n != 1) || n > 1)
            {
                ecarts.Add(new Ecart(fichier, "Button", "ActionPrincipale", doc.Root!.Ligne(), n.ToString(CultureInfo.InvariantCulture) + " bouton(s) de ce style"));
            }
        }

        CharteXaml.Verifier("C3", ecarts, CharteXaml.Documents.Count);
    }

    [Fact]
    public void C4_au_plus_4_boutons_par_zone()
    {
        var zones = CharteXaml.Elements().Where(x => x.E.Nom() is "StackPanel" or "DockPanel" or "WrapPanel" or "Grid").ToList();
        var ecarts = zones
            .Where(x => x.E.Elements().Count(b => b.Nom() == "Button" && b.Attr("Content") != "?") > 4)
            .Select(x => x.E.VersEcart(detail: "plus de 4 boutons"));
        CharteXaml.Verifier("C4", ecarts, zones.Count);
    }
}

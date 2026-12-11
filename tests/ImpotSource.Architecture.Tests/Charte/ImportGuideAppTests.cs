using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>
/// J46 — import guidé : le bouton d'import d'un document est dans la barre du haut de chacune des trois vues cadre (après la bascule, jamais masqué), il appelle la commande du module, et aucune page de module
/// (vue experte, parcours par questions) n'en porte un deuxième. Libellés de la forme « Importer un/une … (PDF)… ». Lecture des XAML comme documents XML (sans rendu WPF).
/// </summary>
public class ImportGuideAppTests
{
    private static readonly (string Cadre, string Commande, string Libelle)[] Cadres =
    [
        ("VueCadreIr", "ImporterAvis", "TextesImportAvisImpotRevenu.LibelleImporterAvis"),
        ("VueCadreLmnp", "ImporterLiasse", "TextesImportLmnp.LibelleImporterLiasse"),
        ("VueCadreTaxeFonciere", "ImporterAvis", "TextesImportTaxeFonciere.LibelleImporterAvis"),
    ];

    private static List<XElement> BoutonsDeLaBarre(string cadre)
    {
        var racine = CharteXaml.Documents[cadre + ".xaml"].Root!;
        var barre = racine.Descendants().Where(e => e.Nom() == "Border" && e.Attr("DockPanel.Dock") == "Top").ToList();
        Assert.Single(barre);
        return barre[0].Descendants().Where(e => e.Nom() == "Button").ToList();
    }

    [Fact]
    public void Chaque_vue_cadre_a_exactement_un_bouton_d_import_dans_sa_barre_apres_la_bascule_et_sans_Visibility()
    {
        foreach (var (cadre, commande, libelle) in Cadres)
        {
            var boutons = BoutonsDeLaBarre(cadre);
            Assert.Equal(3, boutons.Count); // bascule, import, guide (J49)
            Assert.Equal("SurOuvrirGuide", boutons[2].Attr("Click"));
            Assert.Equal("SurBasculer", boutons[0].Attr("Click"));
            var import = boutons[1];
            Assert.Equal("SurImporter" + (commande == "ImporterLiasse" ? "Liasse" : "Avis"), import.Attr("Click"));
            Assert.Null(import.Attr("Visibility"));
            // J47 : le Content porte la constante dérivée « Bouton… » (touche d'accès) ; le nom accessible garde « Libelle… ».
            Assert.EndsWith(libelle.Replace(".Libelle", ".Bouton", StringComparison.Ordinal) + "}", import.Attr("Content"), StringComparison.Ordinal);
            Assert.Equal("{Binding PeutImporter" + (commande == "ImporterLiasse" ? "Liasse" : "Avis") + "}", import.Attr("IsEnabled"));
            Assert.Equal("{Binding Infobulle" + commande + "}", import.Attr("ToolTip"));
            Assert.Equal("True", import.Attr("ToolTipService.ShowOnDisabled"));
            Assert.NotNull(import.Attr("AutomationProperties.Name"));

            var cs = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", cadre + ".xaml.cs"));
            Assert.Matches(@"async\s+void\s+SurImporter\w+\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
            Assert.Contains("await module." + commande + "Async();", cs, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Aucune_page_de_module_ne_porte_de_bouton_d_import()
    {
        var racine = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");
        var pages = Directory.EnumerateFiles(racine, "*.xaml*", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetFileName(f).StartsWith("VueModule", StringComparison.Ordinal) || Path.GetFileName(f).StartsWith("VueParcours", StringComparison.Ordinal))
            .ToList();
        Assert.True(pages.Count >= 12, "pages lues : " + pages.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var page in pages)
        {
            Assert.DoesNotContain("SurImporter", File.ReadAllText(page), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_libelles_des_trois_boutons_suivent_le_motif_Importer_un_ou_une_document_PDF()
    {
        var libelles = new[]
        {
            ImpotSource.Presentation.Modules.Ir.TextesImportAvisImpotRevenu.LibelleImporterAvis,
            ImpotSource.Presentation.Modules.Lmnp.TextesImportLmnp.LibelleImporterLiasse,
            ImpotSource.Presentation.Modules.TaxeFonciere.TextesImportTaxeFonciere.LibelleImporterAvis,
        };
        foreach (var l in libelles)
        {
            Assert.Matches(@"^Importer (un|une) .+ \(PDF\)…$", l);
        }
    }
}

using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>
/// J45 (C13, C2a) — les chiffres clés sont un bloc compact, de hauteur bornée, HORS de tout défilement, en tête (rangée Auto) de la colonne de droite de chacune des six vues ; la colonne n'a ensuite
/// qu'un seul ScrollViewer. Les blocs sont des UserControl partagés (un par module) : leur contenu est lu dans leur fichier.
/// </summary>
public class CharteJ45Tests
{
    private static readonly string[] Blocs = ["ChiffresClesIr", "ChiffresClesLmnp", "ChiffresClesTaxeFonciere"];

    private static readonly string[] Fichiers = ["PanneauResultatIr", "ChiffresClesIr", "ChiffresClesLmnp", "ChiffresClesTaxeFonciere"];

    /// <summary>Colonne de droite de chaque vue : le Grid à deux rangées qui porte le bloc (parcours : Grid ancré à droite, 320 de large).</summary>
    private static XElement Colonne(string vue) => vue switch
    {
        "VueParcoursIr.xaml" or "VueParcoursLmnp.xaml" or "VueParcoursTaxeFonciere.xaml" =>
            CharteXaml.Documents[vue].Root!.Descendants().Single(e => e.Nom() == "Grid" && e.Attr("DockPanel.Dock") == "Right" && e.Attr("Width") == "320"),
        "VueModuleIr.xaml" => CharteXaml.Documents[vue].Root!.Descendants().Single(e => e.Nom() == "Grid" && e.Attr("DockPanel.Dock") == "Right" && e.Attr("Width") == "320"),
        "VueModuleLmnp.xaml" => CharteXaml.Documents[vue].Root!.Descendants().Single(e => e.Nom() == "Border" && e.Attr("DockPanel.Dock") == "Right" && e.Attr("Width") == "320").Elements().Single(e => e.Nom() == "Grid"),
        "VueModuleTaxeFonciere.xaml" => CharteXaml.Documents[vue].Root!.Descendants().Single(e => e.Nom() == "Grid" && e.Attr("Grid.Column") == "2"),
        _ => throw new ArgumentOutOfRangeException(nameof(vue)),
    };

    public static TheoryData<string, string> Vues => new()
    {
        { "VueParcoursIr.xaml", "ChiffresClesIr" },
        { "VueModuleIr.xaml", "ChiffresClesIr" },
        { "VueParcoursLmnp.xaml", "ChiffresClesLmnp" },
        { "VueModuleLmnp.xaml", "ChiffresClesLmnp" },
        { "VueParcoursTaxeFonciere.xaml", "ChiffresClesTaxeFonciere" },
        { "VueModuleTaxeFonciere.xaml", "ChiffresClesTaxeFonciere" },
    };

    /// <summary>Descendants de la colonne, en suivant les UserControl partagés (un fichier par nom de type).</summary>
    private static IEnumerable<XElement> Developpes(XElement racine)
    {
        foreach (var e in racine.DescendantsAndSelf())
        {
            yield return e;
            if (Fichiers.Contains(e.Nom()) && CharteXaml.Documents.TryGetValue(e.Nom() + ".xaml", out var doc) && !ReferenceEquals(doc, e.Document))
            {
                foreach (var d in Developpes(doc.Root!))
                {
                    yield return d;
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Vues))]
    public void Le_bloc_des_chiffres_cles_est_en_tete_de_la_colonne_de_droite_dans_une_rangee_Auto(string vue, string bloc)
    {
        var colonne = Colonne(vue);
        var rangees = colonne.Element(CharteXaml.Wpf + "Grid.RowDefinitions")!.Elements().Select(r => r.Attr("Height")).ToList();
        Assert.Equal(["Auto", "*"], rangees);
        var premier = colonne.Elements().First(e => !e.Nom().Contains('.', StringComparison.Ordinal));
        Assert.Equal(bloc, premier.Nom());
        Assert.True(string.IsNullOrEmpty(premier.Attr("Grid.Row")) || premier.Attr("Grid.Row") == "0");
        Assert.Single(colonne.Elements(), e => e.Nom() == bloc);
    }

    [Theory]
    [MemberData(nameof(Vues))]
    public void Le_bloc_est_hors_de_tout_defilement(string vue, string bloc)
    {
        var colonne = Colonne(vue);
        var element = colonne.Elements().Single(e => e.Nom() == bloc);
        Assert.False(element.EstDans("ScrollViewer"), vue);
        Assert.DoesNotContain(Developpes(element), e => e.Nom() == "ScrollViewer");
    }

    [Theory]
    [MemberData(nameof(Vues))]
    public void La_colonne_n_a_qu_un_seul_ScrollViewer_en_rangee_1(string vue, string bloc)
    {
        var colonne = Colonne(vue);
        var defilements = Developpes(colonne).Where(e => e.Nom() == "ScrollViewer").ToList();
        Assert.Single(defilements);
        var porteur = colonne.Elements().Where(e => !e.Nom().Contains('.', StringComparison.Ordinal) && e.Nom() != bloc).ToList();
        Assert.Contains(porteur, p => p.Attr("Grid.Row") == "1" && Developpes(p).Any(e => e.Nom() == "ScrollViewer"));
        Assert.False(defilements[0].Attributes().Any(a => a.Name.LocalName == "MaxHeight"), "Aucun MaxHeight sur le défilement.");
    }

    [Theory]
    [InlineData("ChiffresClesIr")]
    [InlineData("ChiffresClesLmnp")]
    [InlineData("ChiffresClesTaxeFonciere")]
    public void Le_bloc_est_de_hauteur_bornee_sans_liste_variable(string bloc)
    {
        var racine = CharteXaml.Documents[bloc + ".xaml"].Root!;
        Assert.Equal("UserControl", racine.Nom());
        Assert.Equal("ImpotSource.App." + bloc, racine.Attributes().Single(a => a.Name.LocalName == "Class").Value);
        var tout = racine.Descendants().ToList();
        Assert.DoesNotContain(tout, e => e.Nom() is "ScrollViewer" or "DataGrid" or "ListBox" or "ListView" or "Expander");
        Assert.DoesNotContain(tout, e => e.Attributes().Any(a => a.Name.LocalName == "MaxHeight"));
        foreach (var items in tout.Where(e => e.Attr("ItemsSource") is not null))
        {
            var liaison = items.Attr("ItemsSource")!;
            Assert.True(liaison is "{Binding LignesEnTete}" or "{Binding ChiffresCles}", bloc + " : " + liaison);
            foreach (var interdit in new[] { "Erreurs", "Phrases", "Trace" })
            {
                Assert.DoesNotContain(interdit, liaison, StringComparison.Ordinal);
            }
        }

        Assert.True(tout.Count(e => e.Nom() == "ItemsControl") <= 1);
        Assert.Contains(tout, e => e.Nom() == "TextBlock" && e.Attr("Style") == "{StaticResource TitreSection}");
    }

    [Fact]
    public void Le_bloc_IR_lie_le_nom_automation_au_message_et_le_bloc_taxe_fonciere_montre_la_mention_non_mis_en_recouvrement()
    {
        var ir = CharteXaml.Documents["ChiffresClesIr.xaml"].Root!.Descendants().Single(e => e.Attr("AutomationProperties.LiveSetting") == "Polite");
        Assert.Equal("{Binding MessageEtat}", ir.Attr("AutomationProperties.Name"));
        var tf = CharteXaml.Documents["ChiffresClesTaxeFonciere.xaml"].Root!.Descendants().Where(e => e.Nom() == "TextBlock" && e.Attr("Text") == "{Binding MessageNonMisEnRecouvrement}").ToList();
        Assert.Single(tf);
        Assert.Contains(tf[0].Descendants(), e => e.Nom() == "DataTrigger" && e.Attr("Value") == "");
    }

    [Fact]
    public void L_exception_C2a_du_parcours_IR_est_levee_et_le_MaxHeight_des_phrases_a_disparu()
    {
        Assert.DoesNotContain(ExceptionsCharte.Toutes, e => e.Jalon == "J45");
        Assert.DoesNotContain(CharteXaml.Documents["VueParcoursIr.xaml"].Root!.Descendants(), e => e.Nom() == "ScrollViewer" && e.Attr("MaxHeight") is not null);
    }
}

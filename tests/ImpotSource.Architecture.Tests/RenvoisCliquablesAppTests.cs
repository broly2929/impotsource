using System.Text.RegularExpressions;
using System.Xml.Linq;
using ImpotSource.Architecture.Tests.Charte;
using ImpotSource.Presentation;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// J50 : renvois cliquables entre écrans. Chaque Hyperlink de l'application a son gestionnaire Click (méthode du code-behind) et un nom accessible, sans Foreground ni style propre (couleur et souligné du système) ;
/// les onglets visés existent ; le TabControl de la location meublée est lié à OngletActif (plus de SelectedIndex figé). Sources d'App lues depuis la racine du dépôt.
/// </summary>
public class RenvoisCliquablesAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static readonly string[] Vues = ["VueParcoursIr", "VueParcoursLmnp", "VueModuleLmnp", "VueParcoursTaxeFonciere"];

    [Fact]
    public void Chaque_Hyperlink_a_un_gestionnaire_existant_un_nom_accessible_et_aucune_couleur_ni_style()
    {
        var total = 0;
        foreach (var vue in Vues)
        {
            var doc = XDocument.Parse(Source(vue + ".xaml"));
            var cs = Source(vue + ".xaml.cs");
            foreach (var lien in doc.Descendants().Where(e => e.Name.LocalName == "Hyperlink"))
            {
                total++;
                var clic = lien.Attribute("Click")?.Value;
                Assert.False(string.IsNullOrEmpty(clic), vue + " : Hyperlink sans Click");
                Assert.Matches(@"void\s+" + clic + @"\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
                var nom = lien.Attributes().SingleOrDefault(a => a.Name.LocalName == "AutomationProperties.Name")?.Value;
                Assert.False(string.IsNullOrWhiteSpace(nom), vue + " : Hyperlink sans nom accessible");
                Assert.StartsWith("{", nom, StringComparison.Ordinal);
                Assert.Null(lien.Attribute("Foreground"));
                Assert.Null(lien.Attribute("Style"));
                Assert.Null(lien.Attribute("TextDecorations"));
                Assert.DoesNotContain(lien.Elements(), e => e.Name.LocalName.StartsWith("Hyperlink.", StringComparison.Ordinal));
            }
        }

        // Parcours IR : renvoi des cases non demandées et deux liens de la location meublée ; parcours LMNP : renvoi et reprise ; vue LMNP : reprise ; parcours taxe foncière : renvoi.
        Assert.Equal(7, total);
    }

    [Fact]
    public void Les_noms_accessibles_des_liens_d_une_meme_vue_sont_distincts()
    {
        foreach (var vue in Vues)
        {
            var noms = XDocument.Parse(Source(vue + ".xaml")).Descendants().Where(e => e.Name.LocalName == "Hyperlink")
                .Select(e => e.Attributes().Single(a => a.Name.LocalName == "AutomationProperties.Name").Value).ToList();
            Assert.Equal(noms.Count, noms.Distinct(StringComparer.Ordinal).Count());
        }
    }

    [Fact]
    public void Les_onglets_vises_par_les_renvois_de_l_IR_existent_comme_en_tetes_de_la_vue_experte()
    {
        var entetes = Regex.Matches(Source("VueModuleIr.xaml"), "<TabItem Header=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        var parcours = ((ModuleIr)new Coquille().Modules[0]).Parcours;
        Assert.NotEmpty(parcours.Renvois);
        foreach (var renvoi in parcours.Renvois)
        {
            Assert.Contains(renvoi.Onglet, entetes);
            Assert.Contains(renvoi.Onglet, MainViewModel.OngletsExperts);
        }

        Assert.Contains(parcours.DestinationOngletLocationMeublee.Onglet!, entetes);
        foreach (var onglet in MainViewModel.OngletsExperts)
        {
            Assert.Contains(onglet, entetes);
        }
    }

    [Fact]
    public void Le_TabControl_de_la_location_meublee_est_lie_a_OngletActif_et_Logements_est_un_onglet_du_module()
    {
        var xaml = Source("VueModuleLmnp.xaml");
        var balise = Regex.Match(xaml, "<TabControl\\b[^>]*AutomationProperties.Name=\"Onglets de la location meublée\"[^>]*>").Value;
        Assert.NotEqual(string.Empty, balise);
        Assert.Contains("SelectedValuePath=\"Header\"", balise, StringComparison.Ordinal);
        Assert.Contains("SelectedValue=\"{Binding OngletActif}\"", balise, StringComparison.Ordinal);
        Assert.DoesNotContain("SelectedIndex", balise, StringComparison.Ordinal);
        Assert.Contains("Logements", OngletsLmnp.Groupes.SelectMany(g => g.Onglets));
    }

    [Fact]
    public void Les_gestionnaires_de_renvoi_relaient_sans_logique_a_la_commande_unique_du_parcours_ou_du_module()
    {
        foreach (var vue in Vues)
        {
            var cs = Source(vue + ".xaml.cs");
            Assert.Matches(@"\.(Naviguer|AllerAuModuleIr)\(", cs);
        }

        Assert.DoesNotContain("ModuleActif", Source("VueParcoursIr.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Aucune_couleur_ni_ressource_de_lien_n_est_ajoutee_a_App()
    {
        var app = Source("App.xaml");
        Assert.DoesNotContain("Hyperlink", app, StringComparison.Ordinal);
    }
}

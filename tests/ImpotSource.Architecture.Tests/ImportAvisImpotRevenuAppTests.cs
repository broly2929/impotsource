using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Liaisons et architecture de l'import de l'avis d'impôt sur le revenu (J39, passe B ; D58, D40) : le bouton « Importer une déclaration ou un avis d'impôt (PDF)… » est dans la vue cadre du module IR (barre toujours visible, au-dessus de la vue
/// experte et du parcours par questions : un seul bouton, deux vues) ; la cible d'import de l'avis vit hors des espaces des modules ; la fenêtre de relecture de J37b reste générique. App n'est pas exécutable sous Linux : ses
/// fichiers sont lus depuis la racine du dépôt (le rendu réel reste à vérifier sous Windows).
/// </summary>
public class ImportAvisImpotRevenuAppTests
{
    private const string Racine = "ImpotSource.Presentation.Modules";

    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private const string Bouton =
        @"<Button\b(?=[^>]*Content=""\{x:Static mi:TextesImportAvisImpotRevenu\.BoutonImporterAvis\}"")(?=[^>]*Click=""SurImporterAvis"")(?=[^>]*IsEnabled=""\{Binding PeutImporterAvis\}"")(?=[^>]*ToolTip=""\{Binding InfobulleImporterAvis\}"")(?=[^>]*ToolTipService\.ShowOnDisabled=""True"")(?=[^>]*AutomationProperties\.Name=""\{x:Static mi:TextesImportAvisImpotRevenu\.LibelleImporterAvis\}"")[^>]*/>";

    [Fact]
    public void Le_bouton_d_import_est_dans_la_barre_toujours_visible_de_la_vue_cadre_avant_les_deux_vues()
    {
        var xaml = Source("VueCadreIr.xaml");

        var bouton = Regex.Match(xaml, Bouton);
        Assert.True(bouton.Success, "Bouton d'import introuvable dans VueCadreIr.xaml.");
        Assert.Contains("xmlns:mi=\"clr-namespace:ImpotSource.Presentation.Modules.Ir;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        // Au-dessus des deux vues (donc visible en vue experte comme en parcours par questions), et jamais masqué par la vue active.
        Assert.True(bouton.Index < xaml.IndexOf("<v:VueParcoursIr", StringComparison.Ordinal));
        Assert.True(bouton.Index < xaml.IndexOf("<v:VueModuleIr", StringComparison.Ordinal));
        Assert.DoesNotContain("Visibility", bouton.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_code_behind_du_cadre_relaye_le_clic_a_la_commande_du_module()
    {
        var cs = Source("VueCadreIr.xaml.cs");

        Assert.Matches(@"async\s+void\s+SurImporterAvis\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
        Assert.Contains("await module.ImporterAvisAsync();", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_libelle_du_bouton_vient_de_Presentation_et_la_vue_experte_et_le_parcours_n_ont_pas_de_second_bouton()
    {
        var type = typeof(ImpotSource.Presentation.Modules.Ir.TextesImportAvisImpotRevenu);

        Assert.Equal("Importer une déclaration ou un avis d'impôt (PDF)…", (string)type.GetField("LibelleImporterAvis")!.GetRawConstantValue()!);
        Assert.Contains("TextesImportAvisImpotRevenu", Source("VueCadreIr.xaml"), StringComparison.Ordinal);
        foreach (var fichier in new[] { "VueParcoursIr.xaml", "VueModuleIr.xaml", "MainWindow.xaml", "MainWindow.xaml.cs", "App.xaml", "App.xaml.cs" })
        {
            var texte = Source(fichier);
            Assert.DoesNotContain("TextesImportAvisImpotRevenu", texte, StringComparison.Ordinal);
            Assert.DoesNotContain("SurImporterAvis", texte, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_cible_d_import_de_l_avis_vit_dans_l_espace_Modules_et_ni_dans_celui_du_module_IR_ni_dans_un_autre_module()
    {
        const string nom = "CibleImportAvisImpotRevenu";
        var trouves = Types.InAssembly(Assemblies.Presentation).That().HaveName(nom).GetTypes().ToList();

        var type = Assert.Single(trouves);
        Assert.Equal(Racine, type.Namespace);
        foreach (var module in new[] { "Ir", "Lmnp", "TaxeFonciere" })
        {
            Assert.Empty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace($"{Racine}.{module}").And().HaveName(nom).GetTypes());
        }
    }

    // Termes propres à l'avis d'impôt sur le revenu, interdits dans la fenêtre de relecture de J37b (comparaison sans casse ni accents).
    private static readonly string[] TermesPropresAvisImpotRevenu = ["AvisImpotRevenu", "ImpotRevenu", "avis d'impot", "deficit", "plafond", "6PS", "6PT", "5GA", "revenu fiscal"];

    private static string SansAccents(string texte) =>
        new string(texte.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC);

    [Fact]
    public void La_fenetre_de_relecture_de_J37b_ne_contient_aucun_terme_propre_a_l_avis_d_impot_sur_le_revenu()
    {
        foreach (var fichier in new[] { "FenetreRelectureImport.xaml", "FenetreRelectureImport.xaml.cs" })
        {
            var texte = Source(fichier);
            Assert.True(texte.Length > 300, $"{fichier} est vide ou trop court.");
            Assert.Contains("FenetreRelectureImport", texte, StringComparison.Ordinal);

            var normalise = SansAccents(texte);
            foreach (var terme in TermesPropresAvisImpotRevenu)
            {
                Assert.False(normalise.Contains(SansAccents(terme), StringComparison.OrdinalIgnoreCase), $"{fichier} contient le terme propre à l'avis d'impôt « {terme} » : la fenêtre de relecture doit rester générique (J37b).");
            }
        }
    }
}

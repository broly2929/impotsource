using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Liaisons et architecture de l'import de l'avis de taxe foncière (J38, étape 2, D57) : le bouton est dans le module Taxe foncière (vue experte et parcours par questions), jamais côté IR ; la marque « importé, à vérifier »
/// est visible dans les deux vues ; la cible d'import vit hors de l'espace du module (D40) ; la fenêtre de relecture est celle de J37b, sans élément propre à ce module. App n'est pas exécutable sous Linux : ses fichiers
/// sont lus depuis la racine du dépôt (le rendu réel reste à vérifier sous Windows).
/// </summary>
public class ImportAvisTaxeFonciereAppTests
{
    private const string Racine = "ImpotSource.Presentation.Modules";

    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private const string Bouton =
        @"<Button\b(?=[^>]*Content=""\{x:Static mt:TextesImportTaxeFonciere\.BoutonImporterAvis\}"")(?=[^>]*Click=""SurImporterAvis"")(?=[^>]*IsEnabled=""\{Binding PeutImporterAvis\}"")(?=[^>]*ToolTip=""\{Binding InfobulleImporterAvis\}"")(?=[^>]*ToolTipService\.ShowOnDisabled=""True"")[^>]*/>";

    private const string Marque =
        @"<TextBlock\b(?=[^>]*Text=""\{Binding LibelleAVerifier\}"")(?=[^>]*Visibility=""\{Binding AVerifier, Converter=\{StaticResource BooleenVersVisibilite\}\}"")(?=[^>]*Background=""\{StaticResource FondAVerifier\}"")[^>]*/>";

    [Fact]
    public void Le_bouton_d_import_est_dans_la_vue_experte_du_module_Taxe_fonciere_et_appelle_la_commande_du_module()
    {
        var xaml = Source("VueCadreTaxeFonciere.xaml");
        var cs = Source("VueCadreTaxeFonciere.xaml.cs");

        Assert.Matches(Bouton, xaml);
        Assert.Contains("xmlns:mt=\"clr-namespace:ImpotSource.Presentation.Modules.TaxeFonciere;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.Matches(@"async\s+void\s+SurImporterAvis\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
        Assert.Contains("await module.ImporterAvisAsync();", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bouton_d_import_est_aussi_dans_le_parcours_par_questions_avec_la_meme_commande()
    {
        var xaml = Source("VueCadreTaxeFonciere.xaml");
        var cs = Source("VueCadreTaxeFonciere.xaml.cs");

        Assert.Matches(Bouton, xaml);
        Assert.Contains("xmlns:mt=\"clr-namespace:ImpotSource.Presentation.Modules.TaxeFonciere;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.Matches(@"async\s+void\s+SurImporterAvis\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
        Assert.Contains("await module.ImporterAvisAsync();", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_libelle_du_bouton_vient_de_Presentation_et_aucune_entree_d_import_d_avis_cote_IR_ni_dans_le_menu()
    {
        var type = typeof(ImpotSource.Presentation.Modules.TaxeFonciere.TextesImportTaxeFonciere);

        Assert.Equal("Importer un avis de taxe foncière (PDF)…", (string)type.GetField("LibelleImporterAvis")!.GetRawConstantValue()!);
        foreach (var fichier in new[] { "MainWindow.xaml", "MainWindow.xaml.cs", "App.xaml", "App.xaml.cs", "VueParcoursIr.xaml", "VueModuleIr.xaml", "VueModuleLmnp.xaml", "VueParcoursLmnp.xaml" })
        {
            if (File.Exists(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", fichier)))
            {
                var texte = Source(fichier);
                Assert.DoesNotContain("ImporterAvis", texte, StringComparison.Ordinal);
                Assert.DoesNotContain("TextesImportTaxeFonciere", texte, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void La_marque_importe_a_verifier_est_visible_dans_la_vue_experte_et_dans_le_parcours_Taxe_fonciere()
    {
        var expert = Source("VueModuleTaxeFonciere.xaml");
        var parcours = Source("VueParcoursTaxeFonciere.xaml");

        Assert.Matches(Marque, expert);
        Assert.Matches(Marque, parcours);
        // Dans le gabarit d'un champ de la vue experte (une seule marque, partagée par tous les champs) et dans le gabarit d'une question du parcours.
        Assert.Single(Regex.Matches(expert, Marque));
        Assert.Single(Regex.Matches(parcours, Marque));
        Assert.Matches(@"(?s)<DataTemplate x:Key=""GabaritChamp"">.*?LibelleAVerifier.*?</DataTemplate>", expert);
        Assert.Matches(@"(?s)<DataTemplate x:Key=""QuestionGabarit"">.*?LibelleAVerifier.*?</DataTemplate>", parcours);
    }

    [Fact]
    public void La_cible_d_import_de_l_avis_vit_dans_l_espace_Modules_et_non_dans_celui_du_module_Taxe_fonciere()
    {
        const string nom = "CibleImportTaxeFonciere";
        var trouves = Types.InAssembly(Assemblies.Presentation).That().HaveName(nom).GetTypes().ToList();

        // Contrôle positif : le type existe, une seule fois (sinon le test serait vacueusement vert).
        var type = Assert.Single(trouves);
        Assert.Equal(Racine, type.Namespace);
        Assert.Equal($"{Racine}.{nom}", type.FullName);
        // D40 : aucun type de ce nom dans l'espace du module (un module ne connaît pas l'import).
        Assert.Empty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace($"{Racine}.TaxeFonciere").And().HaveName(nom).GetTypes());
    }

    // Termes propres à la taxe foncière, interdits dans la fenêtre de relecture de J37b (comparaison sans casse ni accents) : le nom du module et de ses types
    // (« TaxeFonciere » couvre ModuleTaxeFonciere, ChampTaxeFonciere, TextesImportTaxeFonciere et l'espace de noms), le libellé affiché (« taxe fonciere »), la racine « foncier »,
    // et les sigles et libellés des colonnes de l'avis (TEOM, GEMAPI, syndicat, EPCI, ordures). « TSE » est exclu : trop court, faux positifs (« offset »).
    private static readonly string[] TermesPropresTaxeFonciere =
        ["TaxeFonciere", "taxe fonciere", "foncier", "TEOM", "Teom", "GEMAPI", "syndicat", "EPCI", "ordures"];

    private static string SansAccents(string texte) =>
        new string(texte.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC);

    [Fact]
    public void La_fenetre_de_relecture_de_J37b_ne_contient_aucun_terme_propre_a_la_taxe_fonciere()
    {
        foreach (var fichier in new[] { "FenetreRelectureImport.xaml", "FenetreRelectureImport.xaml.cs" })
        {
            var texte = Source(fichier);
            // Contrôle positif : le fichier est lu, non vide, et c'est bien la fenêtre de relecture (sinon le test serait vacueusement vert).
            Assert.True(texte.Length > 300, $"{fichier} est vide ou trop court.");
            Assert.Contains("FenetreRelectureImport", texte, StringComparison.Ordinal);

            var normalise = SansAccents(texte);
            foreach (var terme in TermesPropresTaxeFonciere)
            {
                Assert.False(normalise.Contains(SansAccents(terme), StringComparison.OrdinalIgnoreCase), $"{fichier} contient le terme propre à la taxe foncière « {terme} » : la fenêtre de relecture doit rester générique (J37b).");
            }
        }
    }
}

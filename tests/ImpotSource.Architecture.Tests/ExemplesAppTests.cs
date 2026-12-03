using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour les foyers types fictifs (J33, D50) : bouton en haut du parcours de l'impôt sur le revenu, entrée du menu Fichier, fenêtre qui présente les exemples, bandeau permanent « Exemple fictif » tant que le document
/// en est un. Aucun texte en dur : tout vient des constantes de Presentation (<c>x:Static</c>), comme les vues de parcours. App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class ExemplesAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private const string EspaceExemples = "xmlns:ex=\"clr-namespace:ImpotSource.Presentation.Exemples;assembly=ImpotSource.Presentation\"";

    /// <summary>Attribut d'affichage portant un texte écrit en dur (la valeur ne commence pas par une accolade).</summary>
    private static readonly Regex TexteEnDur = new(@"\b(Text|Content|Header|Title|ToolTip|AutomationProperties\.Name|AutomationProperties\.HelpText)=""(?!\{)[^""]+""", RegexOptions.CultureInvariant);

    [Fact]
    public void La_fenetre_des_exemples_existe_avec_son_code_behind_reduit()
    {
        var xaml = Source("FenetreExemples.xaml");
        Assert.Contains("x:Class=\"ImpotSource.App.FenetreExemples\"", xaml, StringComparison.Ordinal);
        Assert.Contains(EspaceExemples, xaml, StringComparison.Ordinal);
        var code = Source("FenetreExemples.xaml.cs");
        Assert.Contains("partial class FenetreExemples : Window", code, StringComparison.Ordinal);
        Assert.Contains("InitializeComponent()", code, StringComparison.Ordinal);
        foreach (var interdit in new[] { "decimal", "double", "float", "Math.", "DateTime", "CultureInfo", "ImpotSource.Core", "ImpotSource.Regles", "ImpotSource.Optimiseur" })
        {
            Assert.DoesNotContain(interdit, code, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_fenetre_des_exemples_presente_le_titre_et_la_phrase_de_chaque_exemple_par_des_constantes_et_des_liaisons()
    {
        var xaml = Source("FenetreExemples.xaml");
        Assert.Contains("Title=\"{x:Static ex:TextesExemples.TitreFenetre}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("{x:Static ex:TextesExemples.Introduction}", xaml, StringComparison.Ordinal);
        Assert.Contains("Content=\"{x:Static ex:TextesExemples.LibelleOuvrir}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Content=\"{x:Static ex:TextesExemples.LibelleAnnuler}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding Titre}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding Phrase}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("<ListBox", xaml, StringComparison.Ordinal);
        Assert.Empty(TexteEnDur.Matches(xaml).Select(m => m.Value));
    }

    [Fact]
    public void Le_code_behind_de_la_fenetre_expose_l_exemple_choisi_sans_logique()
    {
        var code = Source("FenetreExemples.xaml.cs");
        Assert.Contains("ExempleFictif? Choix", code, StringComparison.Ordinal);
        Assert.Contains("CatalogueExemples.Exemples", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_menu_Fichier_porte_l_entree_Ouvrir_un_exemple_par_une_constante()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Contains(EspaceExemples, xaml, StringComparison.Ordinal);
        Assert.Matches(@"<MenuItem\b(?=[^>]*Header=""\{x:Static ex:TextesExemples\.LibelleMenu\}"")(?=[^>]*Click=""SurOuvrirExemple"")[^>]*/>", xaml);
        // Dans le menu Fichier, juste après « Ouvrir… » et avant « Enregistrer ».
        Assert.Matches(@"Command=""ApplicationCommands\.Open""[^>]*/>\s*<MenuItem\b[^>]*LibelleMenu[^>]*/>\s*<MenuItem\b[^>]*ApplicationCommands\.Save""", xaml);
    }

    [Fact]
    public void Le_bandeau_Exemple_fictif_est_permanent_tant_que_le_document_est_un_exemple()
    {
        var xaml = Source("MainWindow.xaml");
        var bandeau = Regex.Match(xaml, @"<Border\b(?=[^>]*Visibility=""\{Binding Document\.EstExemple, Converter=\{StaticResource BooleenVersVisibilite\}\}"")[^>]*>\s*<TextBlock\b[^>]*Text=""\{x:Static ex:TextesExemples\.Bandeau\}""[^>]*/>\s*</Border>");
        Assert.True(bandeau.Success);
        Assert.Contains("DockPanel.Dock=\"Top\"", bandeau.Value, StringComparison.Ordinal);
        // Avant la barre latérale et le module actif, après la mention légale qui reste visible.
        Assert.True(xaml.IndexOf("MentionLegale", StringComparison.Ordinal) < bandeau.Index);
        Assert.True(bandeau.Index < xaml.IndexOf("<ListBox", StringComparison.Ordinal));
        Assert.Empty(TexteEnDur.Matches(bandeau.Value).Select(m => m.Value));
    }

    [Fact]
    public void Le_code_behind_de_la_fenetre_principale_ouvre_les_exemples_par_la_coquille()
    {
        var code = Source("MainWindow.xaml.cs");
        Assert.Contains("void SurOuvrirExemple", code, StringComparison.Ordinal);
        Assert.Contains("internal void ProposerExemples()", code, StringComparison.Ordinal);
        Assert.Contains("new FenetreExemples", code, StringComparison.Ordinal);
        Assert.Contains(".OuvrirExemple(", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_parcours_de_l_IR_porte_en_haut_un_bouton_Ouvrir_un_exemple_par_une_constante()
    {
        var xaml = Source("VueParcoursIr.xaml");
        Assert.Contains(EspaceExemples, xaml, StringComparison.Ordinal);
        var bouton = Regex.Match(xaml, @"<Button\b(?=[^>]*Content=""\{x:Static ex:TextesExemples\.LibelleBouton\}"")(?=[^>]*Click=""SurOuvrirExemple"")(?=[^>]*AutomationProperties\.Name=""\{x:Static ex:TextesExemples\.LibelleBouton\}"")[^>]*/>");
        Assert.True(bouton.Success);
        // En haut de la page : avant la première section du parcours.
        Assert.True(bouton.Index < xaml.IndexOf("SectionFamille.Titre", StringComparison.Ordinal));
        Assert.Empty(TexteEnDur.Matches(bouton.Value).Select(m => m.Value));
        var code = Source("VueParcoursIr.xaml.cs");
        Assert.Contains("void SurOuvrirExemple", code, StringComparison.Ordinal);
        Assert.Contains("ProposerExemples()", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_detecteur_de_texte_en_dur_voit_un_texte_et_laisse_passer_une_constante()
    {
        Assert.Single(TexteEnDur.Matches("<Button Content=\"Ouvrir un exemple\" />"));
        Assert.Single(TexteEnDur.Matches("<Window Title=\"Exemples\" />"));
        Assert.Empty(TexteEnDur.Matches("<Button Content=\"{x:Static ex:TextesExemples.LibelleBouton}\" />"));
        Assert.Empty(TexteEnDur.Matches("<TextBlock Text=\"{Binding Titre}\" />"));
    }
}

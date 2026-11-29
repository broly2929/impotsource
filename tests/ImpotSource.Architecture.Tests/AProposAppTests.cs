using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>Contrôle des sources d'App pour la fenêtre « À propos » (D30) : App n'est pas exécutable sous Linux, ses fichiers sont lus depuis la racine du dépôt.</summary>
public class AProposAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void Le_menu_Aide_ouvre_la_fenetre_A_propos()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<MenuItem\b[^>]*Header=""_Aide""", xaml);
        Assert.Matches(@"<MenuItem\b[^>]*Header=""À _propos d'ImpotSource…""[^>]*Click=""SurAPropos""", xaml);
        var code = Source("MainWindow.xaml.cs");
        Assert.Contains("void SurAPropos(", code, StringComparison.Ordinal);
        Assert.Contains("new FenetreAPropos", code, StringComparison.Ordinal);
        Assert.Contains("ShowDialog()", code, StringComparison.Ordinal);
        Assert.Contains("Owner = this", code, StringComparison.Ordinal);
    }

    [Fact]
    public void La_fenetre_A_propos_est_en_lecture_seule_defilante_avec_Fermer_et_Echap()
    {
        var xaml = Source("FenetreAPropos.xaml");
        Assert.Contains("x:Class=\"ImpotSource.App.FenetreAPropos\"", xaml, StringComparison.Ordinal);
        var zone = Regex.Match(xaml, @"<TextBox\b[^>]*>", RegexOptions.CultureInvariant);
        Assert.True(zone.Success);
        Assert.Contains("IsReadOnly=\"True\"", zone.Value, StringComparison.Ordinal);
        Assert.Contains("VerticalScrollBarVisibility=\"Auto\"", zone.Value, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding TexteComplet, Mode=OneWay}\"", zone.Value, StringComparison.Ordinal);
        // IsCancel : Échap ferme la fenêtre ; IsDefault : Entrée aussi.
        Assert.Matches(@"<Button\b[^>]*Content=""Fermer""[^>]*IsCancel=""True""|<Button\b[^>]*IsCancel=""True""[^>]*Content=""Fermer""", xaml);
        Assert.Matches(@"WindowStartupLocation=""CenterOwner""", xaml);
    }

    [Fact]
    public void Le_code_behind_de_la_fenetre_A_propos_est_reduit()
    {
        var code = Source("FenetreAPropos.xaml.cs");
        Assert.Contains("InitializeComponent();", code, StringComparison.Ordinal);
        Assert.DoesNotContain("async", code, StringComparison.Ordinal);
    }
}

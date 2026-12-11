using System.Globalization;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Structure de la fenêtre « Revue de l'import » de la déclaration (J13, retouche J39 étape 2), sur le modèle de la fenêtre de relecture de J37b : le XAML est lu comme un document XML. Le rendu réel WPF
/// n'est PAS exécutable sous Linux : ces tests contrôlent la structure (zone défilante unique contenant l'en-tête et les lignes, barre du bas fixe hors défilement, taille, liaisons inchangées, aucun texte
/// en dur ajouté), pas l'aspect à l'écran ; la vérification visuelle reste à faire sous Windows.
/// </summary>
public class FenetreRevueImportStructureTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XDocument Document = XDocument.Load(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", "FenetreRevueImport.xaml"));

    private static XElement Racine() => Document.Root!;

    private static XElement Defilant() => Assert.Single(Racine().Descendants(Wpf + "ScrollViewer"));

    private static bool EstDans(XElement parent, XElement e) => e.Ancestors().Any(a => ReferenceEquals(a, parent));

    private static XElement Texte(string liaison) => Assert.Single(Racine().Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == liaison);

    private static XElement Liste() => Assert.Single(Racine().Descendants(Wpf + "ListBox"), i => (string?)i.Attribute("ItemsSource") == "{Binding Lignes}");

    private static readonly string CodeBehind = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", "FenetreRevueImport.xaml.cs"));

    [Fact]
    public void La_fenetre_tient_dans_un_ecran_de_1366_par_768_et_reste_redimensionnable()
    {
        var f = Racine();

        Assert.True(double.Parse((string)f.Attribute("Width")!, CultureInfo.InvariantCulture) <= 1060);
        Assert.True(double.Parse((string)f.Attribute("Height")!, CultureInfo.InvariantCulture) <= 620);
        Assert.True(double.Parse((string)f.Attribute("MinHeight")!, CultureInfo.InvariantCulture) <= 380);
        Assert.NotEqual("NoResize", (string?)f.Attribute("ResizeMode"));
    }

    [Fact]
    public void Une_seule_zone_defilante_verticale_automatique_sans_defilement_horizontal()
    {
        var s = Defilant();

        Assert.Equal("Auto", (string?)s.Attribute("VerticalScrollBarVisibility"));
        Assert.Equal("Disabled", (string?)s.Attribute("HorizontalScrollBarVisibility"));
    }

    [Fact]
    public void Aucun_DataGrid_ni_ListView_un_seul_ListBox_dans_la_zone_defilante_sans_defilement_interne()
    {
        Assert.Empty(Racine().Descendants(Wpf + "DataGrid"));
        Assert.Empty(Racine().Descendants(Wpf + "ListView"));
        Assert.Empty(Racine().Descendants(Wpf + "ItemsControl"));
        var liste = Assert.Single(Racine().Descendants(Wpf + "ListBox"));

        Assert.True(EstDans(Defilant(), liste));
        Assert.Equal("Extended", (string?)liste.Attribute("SelectionMode"));
        Assert.Equal("Disabled", (string?)liste.Attribute("ScrollViewer.VerticalScrollBarVisibility"));
        Assert.Equal("Disabled", (string?)liste.Attribute("ScrollViewer.HorizontalScrollBarVisibility"));
        Assert.Equal("False", (string?)liste.Attribute("VirtualizingPanel.IsVirtualizing"));
        Assert.Equal("Once", (string?)liste.Attribute("KeyboardNavigation.TabNavigation"));
        Assert.NotNull(liste.Attribute("PreviewMouseWheel"));
        Assert.False(string.IsNullOrWhiteSpace((string?)liste.Attribute("AutomationProperties.Name")));
    }

    [Fact]
    public void La_zone_defilante_exterieure_est_nommee_et_non_focalisable_pour_que_Tab_aille_a_la_liste()
    {
        var s = Defilant();

        Assert.Equal("False", (string?)s.Attribute("Focusable"));
        Assert.False(string.IsNullOrWhiteSpace((string?)s.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Name")));
    }

    [Fact]
    public void Les_elements_de_la_liste_s_etirent_pour_que_les_colonnes_proportionnelles_et_partagees_fonctionnent()
    {
        var liste = Liste();
        var style = Assert.Single(liste.Descendants(Wpf + "Style"), st => (string?)st.Attribute("TargetType") == "ListBoxItem");

        Assert.Contains(style.Descendants(Wpf + "Setter"), x => (string?)x.Attribute("Property") == "HorizontalContentAlignment" && (string?)x.Attribute("Value") == "Stretch");
    }

    [Fact]
    public void Un_menu_contextuel_propose_Copier_et_Tout_selectionner_par_commandes()
    {
        var menu = Assert.Single(Racine().Descendants(Wpf + "ContextMenu"));
        var elements = menu.Descendants(Wpf + "MenuItem").ToList();

        Assert.True(EstDans(Liste(), menu));
        Assert.Contains(elements, m => (string?)m.Attribute("Header") == "Copier" && (string?)m.Attribute("Command") == "ApplicationCommands.Copy");
        Assert.Contains(elements, m => (string?)m.Attribute("Header") == "Tout sélectionner" && (string?)m.Attribute("Command") == "ApplicationCommands.SelectAll");
    }

    [Fact]
    public void Le_code_behind_lie_Copier_et_Tout_selectionner_regle_la_molette_et_appelle_la_fonction_pure()
    {
        var xaml = Liste();

        Assert.Equal("SurMolette", (string?)xaml.Attribute("PreviewMouseWheel"));
        Assert.Contains(Racine().Descendants(Wpf + "CommandBinding"), c => (string?)c.Attribute("Command") == "ApplicationCommands.Copy" && (string?)c.Attribute("Executed") == "SurCopier" && (string?)c.Attribute("CanExecute") == "PeutCopier");
        Assert.Matches(@"void\s+SurMolette\(", CodeBehind);
        Assert.Matches(@"ScrollToVerticalOffset\(", CodeBehind);
        Assert.Contains("RevueImport.TexteCopie(", CodeBehind, StringComparison.Ordinal);
        Assert.Contains("SelectedItems", CodeBehind, StringComparison.Ordinal);
        Assert.Matches(@"Clipboard\.SetText\(", CodeBehind);
    }

    [Fact]
    public void L_echec_du_presse_papiers_est_traite_sans_exception_non_geree()
    {
        Assert.Contains("catch (COMException", CodeBehind, StringComparison.Ordinal);
        Assert.Contains("MessageBox", CodeBehind, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"catch\s*\(\s*Exception|catch\s*\{", CodeBehind);
    }

    [Fact]
    public void Le_presse_papiers_n_est_touche_que_par_le_code_behind_de_la_fenetre_jamais_par_Presentation()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        foreach (var f in Directory.EnumerateFiles(Path.Combine(racine, "src", "ImpotSource.Presentation"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Split(Path.DirectorySeparatorChar).Any(seg => seg is "obj" or "bin")))
        {
            var code = string.Join('\n', File.ReadAllLines(f).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            Assert.DoesNotContain("Clipboard", code, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Clipboard", File.ReadAllText(Path.Combine(racine, "src", "ImpotSource.App", "FenetreRevueImport.xaml")), StringComparison.Ordinal);
    }

    [Fact]
    public void L_en_tete_et_les_lignes_sont_dans_la_zone_defilante_dans_cet_ordre()
    {
        var defilant = Defilant();
        var titre = Texte("{Binding Titre}");
        var compteurs = Texte("{Binding Compteurs}");
        var avertissement = Texte("{Binding Avertissement}");
        var liste = Liste();

        foreach (var e in new[] { titre, compteurs, avertissement, liste })
        {
            Assert.True(EstDans(defilant, e));
        }

        Assert.True(titre.IsBefore(compteurs));
        Assert.True(compteurs.IsBefore(avertissement));
        Assert.True(avertissement.IsBefore(liste));
    }

    [Fact]
    public void Les_boutons_sont_dans_une_barre_du_bas_fixe_hors_de_la_zone_defilante_avec_leurs_proprietes()
    {
        var defilant = Defilant();
        var appliquer = Assert.Single(Racine().Descendants(Wpf + "Button"), b => (string?)b.Attribute("Content") == "Appliquer");
        var annuler = Assert.Single(Racine().Descendants(Wpf + "Button"), b => (string?)b.Attribute("Content") == "Annuler");
        var barre = Assert.Single(Racine().Descendants(), b => b.Attributes().Any(a => a.Name.LocalName == "DockPanel.Dock" && a.Value == "Bottom"));

        Assert.True(EstDans(barre, appliquer));
        Assert.True(EstDans(barre, annuler));
        Assert.False(EstDans(defilant, appliquer));
        Assert.False(EstDans(defilant, annuler));
        Assert.False(EstDans(barre, defilant));
        Assert.False(EstDans(defilant, barre));
        Assert.Equal("SurAppliquer", (string?)appliquer.Attribute("Click"));
        Assert.Null(appliquer.Attribute("IsDefault"));
        Assert.Null(annuler.Attribute("IsDefault"));
        Assert.Equal("True", (string?)annuler.Attribute("IsCancel"));
    }

    [Fact]
    public void Les_lignes_sont_un_ListBox_aux_colonnes_alignees_par_taille_partagee_avec_les_cinq_liaisons_d_origine()
    {
        var liste = Liste();
        var bloc = Assert.Single(Racine().Descendants(), e => e.Attributes().Any(a => a.Name.LocalName == "Grid.IsSharedSizeScope" && a.Value == "True"));

        Assert.True(EstDans(bloc, liste));
        Assert.Contains(liste.Descendants(Wpf + "ColumnDefinition"), c => c.Attribute("SharedSizeGroup") is not null);
        var liaisons = liste.Descendants(Wpf + "DataTemplate").Single().Descendants().Select(e => (string?)e.Attribute("Text")).Where(t => t is not null).ToList();
        foreach (var attendu in new[] { "{Binding Code, Mode=OneWay}", "{Binding Libelle, Mode=OneWay}", "{Binding Valeur, Mode=OneWay}", "{Binding Statut, Mode=OneWay}", "{Binding Motif, Mode=OneWay}" })
        {
            Assert.Contains(attendu, liaisons);
        }

        // Les lignes ignorées restent en gris italique (déclencheur sur le statut brut).
        Assert.Contains(liste.Descendants(Wpf + "DataTrigger"), t => (string?)t.Attribute("Binding") == "{Binding StatutBrut}" && (string?)t.Attribute("Value") == "Ignore");
    }

    [Fact]
    public void La_consigne_est_liee_a_la_revue_et_non_ecrite_dans_la_vue()
    {
        // J54 (D73) : l'ancienne phrase en dur (« devient un nouveau foyer ») est remplacée par une liaison sur RevueImport.Consigne.
        Assert.Contains(Racine().Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{Binding Consigne}");
    }

    [Fact]
    public void Aucun_texte_en_dur_n_est_ajoute_seuls_les_textes_d_origine_restent()
    {
        var autorises = new HashSet<string>(StringComparer.Ordinal)
        {
            "Relecture de l'import", "Appliquer", "Annuler", "Copier", "Tout sélectionner", "Case", "Libellé", "Valeur", "Statut", "Motif",
        };

        foreach (var e in Racine().DescendantsAndSelf())
        {
            foreach (var nom in new[] { "Text", "Content", "Header", "ToolTip", "Title" })
            {
                var valeur = (string?)e.Attribute(nom);
                Assert.True(valeur is null || valeur.StartsWith('{') || autorises.Contains(valeur), $"<{e.Name.LocalName} {nom}=\"{valeur}\"> : texte en dur nouveau");
            }

            Assert.True(!e.Nodes().OfType<XText>().Any(t => t.Value.Trim().Length > 0), $"<{e.Name.LocalName}> : texte en contenu dans le XAML");
        }
    }
}

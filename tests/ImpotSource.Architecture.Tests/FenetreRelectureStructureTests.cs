using System.Globalization;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Structure de la fenêtre « Relecture de l'import » (J37b) : le XAML est lu comme un document XML depuis la racine du dépôt. Le rendu réel WPF n'est PAS exécutable sous Linux : ces tests contrôlent la
/// structure (zone défilante unique, barre du bas hors défilement, ordre des blocs, taille de fenêtre, contrôles repliés, aucun texte en dur), pas l'aspect à l'écran ; la vérification visuelle reste à faire sous Windows.
/// </summary>
public class FenetreRelectureStructureTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static XDocument Charger() =>
        XDocument.Load(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", "FenetreRelectureImport.xaml"));

    // Document chargé une seule fois : les éléments comparés doivent venir du même arbre.
    private static readonly XDocument Document = Charger();

    private static XElement Racine() => Document.Root!;

    private static XElement Defilant() => Assert.Single(Racine().Descendants(Wpf + "ScrollViewer"));

    private static XElement Bouton(string membre) =>
        Assert.Single(Racine().Descendants(Wpf + "Button"), b => (string?)b.Attribute("Content") == "{x:Static pr:TextesRelecture." + membre + "}");

    private static XElement Phrase() =>
        Assert.Single(Racine().Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{Binding PhraseBlocage}");

    /// <summary>Vrai si <paramref name="e"/> est descendant de <paramref name="parent"/> (identité de référence : l'égalité xUnit sur XElement n'est pas fiable).</summary>
    private static bool EstDans(XElement parent, XElement e) => e.Ancestors().Any(a => ReferenceEquals(a, parent));

    private static XElement Bloc(string nom) =>
        Assert.Single(Racine().Descendants(), e => (string?)e.Attribute(X + "Name") == nom);

    [Fact]
    public void La_fenetre_tient_dans_un_ecran_de_1366_par_768_et_reste_redimensionnable()
    {
        var f = Racine();

        Assert.True(double.Parse((string)f.Attribute("Width")!, CultureInfo.InvariantCulture) <= 1100);
        Assert.True(double.Parse((string)f.Attribute("Height")!, CultureInfo.InvariantCulture) <= 640);
        Assert.True(double.Parse((string)f.Attribute("MinHeight")!, CultureInfo.InvariantCulture) <= 400);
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
    public void Aucun_DataGrid_dans_la_fenetre_pas_de_defilement_imbrique()
    {
        Assert.Empty(Racine().Descendants(Wpf + "DataGrid"));
        Assert.Empty(Racine().Descendants(Wpf + "ListView"));
        Assert.Empty(Racine().Descendants(Wpf + "ListBox"));
    }

    [Fact]
    public void Les_boutons_et_la_phrase_de_blocage_sont_hors_de_la_zone_defilante_dans_une_barre_du_bas()
    {
        var defilant = Defilant();
        var phrase = Phrase();
        var appliquer = Bouton("Appliquer");
        var annuler = Bouton("Annuler");

        foreach (var e in new[] { phrase, appliquer, annuler })
        {
            Assert.False(EstDans(defilant, e));
        }

        var barre = Assert.Single(Racine().Descendants(), b => b.Attributes().Any(a => a.Name.LocalName == "DockPanel.Dock" && a.Value == "Bottom"));
        Assert.True(EstDans(barre, phrase));
        Assert.True(EstDans(barre, appliquer));
        Assert.True(EstDans(barre, annuler));
        Assert.False(EstDans(barre, defilant));
        Assert.False(EstDans(defilant, barre));
        // La phrase est au-dessus des boutons : elle précède le conteneur des boutons dans l'ordre du document.
        Assert.True(phrase.IsBefore(appliquer));
        Assert.Equal("Wrap", (string?)phrase.Attribute("TextWrapping"));
        Assert.Contains("{Binding APhraseBlocage", (string?)phrase.Attribute("Visibility"), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_boutons_gardent_leurs_proprietes()
    {
        var appliquer = Bouton("Appliquer");
        var annuler = Bouton("Annuler");

        Assert.Equal("{Binding PeutAppliquer}", (string?)appliquer.Attribute("IsEnabled"));
        Assert.Equal("SurAppliquer", (string?)appliquer.Attribute("Click"));
        Assert.Null(appliquer.Attribute("IsDefault"));
        Assert.Equal("True", (string?)annuler.Attribute("IsCancel"));
        Assert.Null(annuler.Attribute("IsDefault"));
    }

    [Fact]
    public void Les_cinq_blocs_sont_dans_la_zone_defilante_dans_l_ordre_document_choix_valeurs_rappels_controles()
    {
        var defilant = Defilant();
        var noms = new[] { "BlocDocument", "BlocChoix", "BlocValeurs", "BlocRappels", "BlocControles" };
        var blocs = noms.Select(Bloc).ToList();

        Assert.All(blocs, b => Assert.True(EstDans(defilant, b)));
        for (var i = 1; i < blocs.Count; i++)
        {
            Assert.True(blocs[i - 1].IsBefore(blocs[i]), noms[i - 1] + " doit précéder " + noms[i]);
        }
    }

    [Fact]
    public void La_zone_du_nom_du_nouveau_logement_est_dans_le_bloc_du_choix_visible_seulement_pour_Nouveau_logement_entre_la_liste_et_la_confirmation()
    {
        var bloc = Bloc("BlocChoix");
        var zone = Assert.Single(bloc.Descendants(Wpf + "TextBox"));
        var conteneur = zone.Parent!;
        var liste = Assert.Single(bloc.Descendants(Wpf + "ComboBox"));
        var confirmation = Assert.Single(bloc.Descendants(Wpf + "CheckBox"));

        Assert.Equal("{Binding Choix.NomNouveau, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}", (string?)zone.Attribute("Text"));
        Assert.Equal("{Binding Choix.LibelleNom}", (string?)zone.Attribute("AutomationProperties.Name"));
        Assert.Equal("{Binding Choix.NouveauChoisi, Converter={StaticResource BooleenVersVisibilite}}", (string?)conteneur.Attribute("Visibility"));
        Assert.Equal("{Binding Choix.LibelleNom}", (string?)Assert.Single(conteneur.Elements(Wpf + "TextBlock")).Attribute("Text"));
        Assert.True(EstDans(Defilant(), zone));
        Assert.True(liste.IsBefore(conteneur), "la zone du nom suit la liste des logements");
        Assert.True(conteneur.IsBefore(confirmation), "la zone du nom précède la case de confirmation");
    }

    [Fact]
    public void Les_valeurs_sont_des_lignes_alignees_par_taille_partagee_et_non_une_grille_de_donnees()
    {
        var valeurs = Bloc("BlocValeurs");

        Assert.Contains(valeurs.DescendantsAndSelf(), e => e.Attributes().Any(a => a.Name.LocalName == "Grid.IsSharedSizeScope" && a.Value == "True"));
        Assert.Contains(valeurs.Descendants(Wpf + "ColumnDefinition"), c => c.Attribute("SharedSizeGroup") is not null);
        var liste = Assert.Single(valeurs.Descendants(Wpf + "ItemsControl"), i => (string?)i.Attribute("ItemsSource") == "{Binding LignesAffichees}");
        Assert.NotNull(liste);
    }

    [Fact]
    public void Les_controles_sont_un_Expander_replie_dont_l_en_tete_est_le_resume_avec_la_case_des_controles_seuls()
    {
        var bloc = Bloc("BlocControles");

        Assert.Equal(Wpf + "Expander", bloc.Name);
        Assert.Contains("{Binding ResumeControles", (string?)bloc.Attribute("Header"), StringComparison.Ordinal);
        // Aucun Expander (le bloc et le détail de chaque contrôle) n'est déplié à l'ouverture.
        Assert.All(bloc.DescendantsAndSelf(Wpf + "Expander"), e => Assert.NotEqual("True", (string?)e.Attribute("IsExpanded")));
        var caseSeuls = Assert.Single(Racine().Descendants(Wpf + "CheckBox"), c => (string?)c.Attribute("IsChecked") == "{Binding AfficherControlesSeuls, Mode=TwoWay}");
        Assert.True(EstDans(bloc, caseSeuls));
    }

    [Fact]
    public void La_formule_complete_n_est_que_dans_le_detail_replie_d_un_controle_la_phrase_est_en_en_tete()
    {
        var bloc = Bloc("BlocControles");
        var detail = Assert.Single(bloc.Descendants(Wpf + "Expander"));
        var formule = Assert.Single(Racine().Descendants(Wpf + "TextBlock"), t => ((string?)t.Attribute("Text") ?? string.Empty).StartsWith("{Binding Libelle", StringComparison.Ordinal));

        Assert.Contains("{Binding Phrase", (string?)detail.Attribute("Header"), StringComparison.Ordinal);
        Assert.True(EstDans(detail, formule));
    }

    [Fact]
    public void Aucun_texte_ni_formule_ecrit_dans_le_XAML_tout_vient_de_Presentation()
    {
        var racine = Racine();
        var textes = new[] { "Text", "Content", "Header", "ToolTip", "Title" };

        foreach (var e in racine.DescendantsAndSelf())
        {
            foreach (var nom in textes)
            {
                var valeur = (string?)e.Attribute(nom);
                Assert.True(valeur is null || valeur.StartsWith('{'), $"<{e.Name.LocalName} {nom}=\"{valeur}\"> : texte écrit en dur dans le XAML");
            }

            Assert.True(!e.Nodes().OfType<XText>().Any(t => t.Value.Trim().Length > 0), $"<{e.Name.LocalName}> : texte en contenu dans le XAML");
        }

        Assert.DoesNotContain(racine.DescendantsAndSelf().Attributes().Where(a => !a.IsNamespaceDeclaration), a => !a.Value.StartsWith('{') && a.Value.Contains('=', StringComparison.Ordinal));
    }

    // --- J53, étape 2a : cases de création, charte C1, C5, C7, C11 ---------------------------------------------------------------------------------------

    [Fact]
    public void La_fenetre_s_ouvre_a_1000_par_600_au_plus_et_ne_depasse_jamais_la_zone_de_travail()
    {
        var f = Racine();

        Assert.True(double.Parse((string)f.Attribute("Width")!, CultureInfo.InvariantCulture) <= 1000);
        Assert.True(double.Parse((string)f.Attribute("Height")!, CultureInfo.InvariantCulture) <= 600);
        var code = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", "FenetreRelectureImport.xaml.cs"));
        Assert.Contains("SystemParameters.WorkArea", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_cases_de_creation_sont_dans_un_bloc_de_la_zone_defilante_entre_le_choix_et_les_valeurs_chacune_avec_un_nom_accessible()
    {
        var defilant = Defilant();
        var bloc = Bloc("BlocCreations");

        Assert.True(EstDans(defilant, bloc));
        Assert.True(Bloc("BlocChoix").IsBefore(bloc));
        Assert.True(bloc.IsBefore(Bloc("BlocValeurs")));
        var liste = Assert.Single(bloc.Descendants(Wpf + "ItemsControl"), i => (string?)i.Attribute("ItemsSource") == "{Binding Creations}");
        var caseACocher = Assert.Single(liste.Descendants(Wpf + "CheckBox"));
        Assert.Equal("{Binding Cochee, Mode=TwoWay}", (string?)caseACocher.Attribute("IsChecked"));
        Assert.Equal("{Binding Libelle}", (string?)caseACocher.Attribute("Content"));
        Assert.Equal("{Binding Libelle}", (string?)caseACocher.Attribute("AutomationProperties.Name"));
        Assert.Contains("{Binding ABlocCreations", (string?)bloc.Attribute("Visibility"), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_raisons_les_phrases_a_completer_et_les_remarques_sont_annoncees_au_lecteur_d_ecran()
    {
        var bloc = Bloc("BlocCreations");
        var textes = bloc.Descendants(Wpf + "TextBlock").ToList();

        foreach (var liaison in new[] { "{Binding Motif}", "{Binding PhraseACompleter}", "{Binding Mode=OneWay}" })
        {
            var t = Assert.Single(textes, x => (string?)x.Attribute("Text") == liaison);
            Assert.NotNull(t.Attribute("AutomationProperties.LiveSetting"));
            Assert.Equal("Wrap", (string?)t.Attribute("TextWrapping"));
        }

        Assert.NotNull(Phrase().Attribute("AutomationProperties.LiveSetting"));
    }

    [Fact]
    public void Appliquer_inactif_s_explique_par_une_infobulle_visible_meme_desactive()
    {
        var appliquer = Bouton("Appliquer");

        Assert.Equal("{Binding PhraseBlocage}", (string?)appliquer.Attribute("ToolTip"));
        Assert.Equal("True", (string?)appliquer.Attribute("ToolTipService.ShowOnDisabled"));
    }

    [Fact]
    public void La_phrase_de_destination_est_liee_sous_les_compteurs_du_bloc_document()
    {
        var bloc = Bloc("BlocDocument");
        var phrase = Assert.Single(bloc.Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{Binding PhraseDestination}");

        Assert.Equal("{Binding APhraseDestination, Converter={StaticResource BooleenVersVisibilite}}", (string?)phrase.Attribute("Visibility"));
        Assert.Equal("SemiBold", (string?)phrase.Attribute("FontWeight"));
        Assert.Equal("Wrap", (string?)phrase.Attribute("TextWrapping"));
        Assert.Equal("0,0,0,4", (string?)phrase.Attribute("Margin"));
        var enfants = bloc.Elements().ToList();
        var compteurs = Assert.Single(enfants, t => (string?)t.Attribute("Text") == "{Binding Compteurs}");
        Assert.Equal(enfants.IndexOf(compteurs) + 1, enfants.IndexOf(phrase));
    }

    [Fact]
    public void La_phrase_de_bilan_est_dans_la_barre_du_bas_apres_la_phrase_de_blocage_et_avant_les_boutons_hors_de_la_zone_defilante()
    {
        var bilan = Assert.Single(Racine().Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{Binding PhraseBilan}");
        var barre = Bloc("BarreBas");

        Assert.True(EstDans(barre, bilan));
        Assert.False(EstDans(Defilant(), bilan));
        Assert.True(Phrase().IsBefore(bilan));
        Assert.True(bilan.IsBefore(Bouton("Appliquer")));
        Assert.True(bilan.IsBefore(Bouton("Annuler")));
        Assert.Same(barre, bilan.Parent);
        Assert.Equal("{Binding APhraseBilan, Converter={StaticResource BooleenVersVisibilite}}", (string?)bilan.Attribute("Visibility"));
        Assert.Equal("Polite", (string?)bilan.Attribute("AutomationProperties.LiveSetting"));
        Assert.Equal("Wrap", (string?)bilan.Attribute("TextWrapping"));
        Assert.Equal("{Binding PhraseBilan}", (string?)bilan.Attribute("AutomationProperties.Name"));
        Assert.Null(bilan.Attribute("Style"));
        Assert.DoesNotContain("TexteErreur", bilan.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_trois_titres_de_section_de_la_fenetre_portent_un_niveau_de_titre_3()
    {
        var titres = new[]
        {
            Assert.Single(Bloc("BlocChoix").Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{Binding Choix.Titre}"),
            Assert.Single(Bloc("BlocCreations").Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{x:Static pr:TextesRelecture.TitreCreations}"),
            Assert.Single(Bloc("BlocRappels").Descendants(Wpf + "TextBlock"), t => (string?)t.Attribute("Text") == "{x:Static pr:TextesRelecture.TitreRappels}"),
        };

        Assert.All(titres, t => Assert.Equal("Level3", (string?)t.Attribute("AutomationProperties.HeadingLevel")));
    }
}

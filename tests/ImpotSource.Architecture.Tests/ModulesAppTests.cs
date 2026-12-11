using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>Contrôle des sources d'App pour la navigation en modules (D40) : App n'est pas exécutable sous Linux, ses fichiers sont lus depuis la racine du dépôt.</summary>
public class ModulesAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void La_fenetre_a_pour_contexte_la_coquille_et_une_barre_laterale_liee_aux_modules()
    {
        Assert.Contains("DataContext = coquille;", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("new Coquille()", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("((Coquille)DataContext).APropos", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<ListBox\b(?=[^>]*DockPanel\.Dock=""Left"")(?=[^>]*ItemsSource=""\{Binding ElementsBarre\}"")(?=[^>]*SelectedItem=""\{Binding ModuleActif\}"")[^>]*>", xaml);
        Assert.Matches(@"<ContentControl\b[^>]*Content=""\{Binding ModuleActif\}""", xaml);
    }

    [Fact]
    public void L_en_tete_commun_porte_nom_version_millesime_et_la_mention_legale_hors_du_module()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Contains("{Binding NomEtVersion}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Millesime}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding MentionLegale}", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueModuleTaxeFonciere.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueModuleLmnp.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Une_vue_est_choisie_par_type_de_module_et_la_vue_IR_a_pour_contexte_le_ViewModel_de_l_IR()
    {
        var xaml = Source("MainWindow.xaml");
        // J29 (D50) : le gabarit du module IR mène à la vue cadre (bouton de bascule), qui porte la vue experte avec le ViewModel de l'IR pour contexte (ancienne assertion : gabarit directement sur VueModuleIr).
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mi:ModuleIr\}"">\s*<v:VueCadreIr />", xaml);
        Assert.Matches(@"<v:VueModuleIr\b[^>]*DataContext=""\{Binding Vue\}""", Source("VueCadreIr.xaml"));
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type ml:ModuleLmnp\}"">\s*<v:VueCadreLmnp />", xaml);
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mt:ModuleTaxeFonciere\}"">\s*<v:VueCadreTaxeFonciere />", xaml);
        Assert.Contains("x:Class=\"ImpotSource.App.VueModuleIr\"", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.Contains("{Binding SectionFoyer}", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("SectionFoyer", xaml, StringComparison.Ordinal);
        foreach (var vue in new[] { "VueModuleIr.xaml.cs", "VueModuleTaxeFonciere.xaml.cs" })
        {
            Assert.Matches(@"public \w+\(\) => InitializeComponent\(\);", Source(vue));
        }
    }

    private static readonly string[] LiaisonsLmnpAttendues =
    [
        "MentionNeConseillePas", "MentionHorsPerimetre", "MentionFaibleValeur", "MentionCessionHorsPerimetre", "ACessionSaisie", "AlertesCotisations", "MessageEtat", "MessageRefus", "Erreurs", "EstCalcule",
        "EstIncomplet", "EstRefuse", "PeutReprendreDansIr", "SegmentsMessageReprise", "Biens", "Titulaires", "Deficits", "OptionFrais", "ComptabiliteSuperSimplifiee", "Immobilisations",
        "Charges", "Differes", "ChargesNonAfferentes", "NonLoueSurExercice", "RecettesSoumisesCotisations", "DureeApplicable", "ResultatsBiens", "ResultatsTitulaires",
        "CaseAffectation", "MontantAffecte", "Suivi", "Immobilisations2033C", "CumulPratiqueTotal", "CumulAdmisTotal", "Reprise", "Stocks", "Trace", "Texte", "Erreur", "HasErreur", "Aide",
        "NoteImmobilisations", "CumulComptable", "ControleCumulComptable", "AControleCumulComptable",
    ];

    [Fact]
    public void La_vue_du_module_LMNP_lie_toutes_les_sections_et_les_mentions_au_ViewModel()
    {
        var xaml = Source("VueModuleLmnp.xaml");
        Assert.Contains("x:Class=\"ImpotSource.App.VueModuleLmnp\"", xaml, StringComparison.Ordinal);
        foreach (var nom in LiaisonsLmnpAttendues)
        {
            Assert.True(Regex.IsMatch(xaml, @"\{Binding (Path=)?" + nom + @"\b|ItemsSource=""\{Binding " + nom + @"\b"), "Liaison absente de VueModuleLmnp.xaml : " + nom);
        }

        foreach (var texte in new[] { "Logements", "Immobilisations du logement", "Recettes", "Charges", "Titulaires", "Reprise de l'année précédente", "Résultat", "Cumul des amortissements", "2033-C", "Suivi des différés", "Reprise pour l'année suivante", "Trace", "Mentions", "Aide", "Reprendre dans l'impôt sur le revenu" })
        {
            Assert.Contains(texte, xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void L_onglet_Aide_est_le_dernier_et_affiche_le_guide_en_lecture_seule_accessible()
    {
        var xaml = Source("VueModuleLmnp.xaml");
        var onglets = Regex.Matches(xaml, @"<TabItem Header=""(?<nom>[^""]+)""").Select(m => m.Groups["nom"].Value).ToList();
        Assert.Equal("Aide", onglets[^1]);
        Assert.Single(onglets, "Aide");

        var debut = xaml.IndexOf("<TabItem Header=\"Aide\"", StringComparison.Ordinal);
        var onglet = xaml.Substring(debut, xaml.IndexOf("</TabItem>", debut, StringComparison.Ordinal) - debut);
        var defilement = Regex.Match(onglet, @"<ScrollViewer\b[^>]*>");
        Assert.True(defilement.Success);
        Assert.Contains("VerticalScrollBarVisibility=\"Auto\"", defilement.Value, StringComparison.Ordinal);
        Assert.Contains("HorizontalScrollBarVisibility=\"Disabled\"", defilement.Value, StringComparison.Ordinal);
        Assert.Contains("Focusable=\"True\"", defilement.Value, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"Guide d'utilisation du module Location meublée\"", defilement.Value, StringComparison.Ordinal);
        Assert.Matches(@"<ItemsControl\b[^>]*ItemsSource=""\{Binding Aide\}""", onglet);
        Assert.Contains("MaxWidth=\"860\"", onglet, StringComparison.Ordinal);

        // J23c (D45) : les gabarits des blocs sont dans un dictionnaire partagé avec la fenêtre d'aide (GabaritsAide.xaml) ; leurs contrôles sont inchangés.
        var gabarits = Source("GabaritsAide.xaml");
        foreach (var type in new[] { "BlocTitre", "BlocParagraphe", "BlocListe", "BlocTableau", "BlocCitation" })
        {
            Assert.Contains($"DataType=\"{{x:Type mo:{type}}}\"", gabarits, StringComparison.Ordinal);
        }

        foreach (var niveau in new[] { "Level1", "Level2", "Level3" })
        {
            Assert.Contains("AutomationProperties.HeadingLevel", gabarits, StringComparison.Ordinal);
            Assert.Contains(niveau, gabarits, StringComparison.Ordinal);
        }

        Assert.Contains("UniformGrid Rows=\"1\"", gabarits, StringComparison.Ordinal);

        // Tout texte du guide passe à la ligne (aucun débordement horizontal à 1 000 px) ; le seul gestionnaire de l'onglet est celui du bouton d'ouverture de la fenêtre d'aide.
        var textes = Regex.Matches(gabarits, @"<TextBlock(?=[\s/>])[^>]*>");
        Assert.True(textes.Count >= 6, "Trop peu de TextBlock trouvés : le contrôle ne prouve rien.");
        foreach (Match texte in textes)
        {
            Assert.Contains("TextWrapping=\"Wrap\"", texte.Value, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Click=", gabarits, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(onglet, "Click="));
        Assert.Contains("Click=\"SurOuvrirAide\"", onglet, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_du_module_LMNP_nomme_chaque_controle_de_saisie_et_lie_les_textes_en_PropertyChanged()
    {
        var xaml = Source("VueModuleLmnp.xaml");
        var controles = Regex.Matches(xaml, @"<(TextBox|Button|ComboBox|CheckBox)\b[^>]*>", RegexOptions.CultureInvariant);
        Assert.True(controles.Count >= 15, "Trop peu de contrôles trouvés : le contrôle ne prouve rien.");
        foreach (Match c in controles)
        {
            Assert.Contains("AutomationProperties.Name=", c.Value, StringComparison.Ordinal);
            if (c.Groups[1].Value == "TextBox")
            {
                Assert.Matches(@"Text=""\{Binding Texte, UpdateSourceTrigger=PropertyChanged\}""", c.Value);
            }
        }

        Assert.DoesNotContain("Sections[", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_code_behind_de_la_vue_LMNP_se_borne_a_appeler_les_methodes_publiques_du_ViewModel()
    {
        var source = Source("VueModuleLmnp.xaml.cs");
        foreach (var methode in new[] { "AjouterBien(", "SupprimerBien(", "AjouterImmobilisation(", "SupprimerImmobilisation(", "AjouterCharge(", "SupprimerCharge(", "AjouterDiffere(", "SupprimerDiffere(", "ReprendreDansIr(" })
        {
            Assert.Contains(methode, source, StringComparison.Ordinal);
        }

        Assert.Contains("InitializeComponent()", source, StringComparison.Ordinal);
        foreach (var interdit in new[] { "decimal", "double", "float", "Math.", "DateTime", "CultureInfo", "ImpotSource.Core" })
        {
            Assert.DoesNotContain(interdit, source, StringComparison.Ordinal);
        }

        // Chaque gestionnaire Click du XAML existe dans le code-behind.
        foreach (Match m in Regex.Matches(Source("VueModuleLmnp.xaml"), @"Click=""(?<nom>\w+)"""))
        {
            Assert.Contains("void " + m.Groups["nom"].Value + "(", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Aucun_module_n_est_a_venir_et_la_vue_a_venir_n_existe_plus_dans_App()
    {
        // J26 (D48) : ancien test « la vue à venir ne sert plus qu'au module taxe fonciere », remplacé : la vue est supprimée.
        var app = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");
        Assert.False(File.Exists(Path.Combine(app, "VueAVenir.xaml")));
        Assert.False(File.Exists(Path.Combine(app, "VueAVenir.xaml.cs")));
        var fichiers = Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
            .Where(f => new[] { ".xaml", ".cs", ".csproj" }.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToList();
        Assert.True(fichiers.Count >= 10, "Trop peu de fichiers lus : le contrôle ne prouve rien.");
        Assert.DoesNotContain(fichiers, f => File.ReadAllText(f).Contains("VueAVenir", StringComparison.Ordinal));
        Assert.DoesNotContain(fichiers, f => File.ReadAllText(f).Contains("EstAVenir", StringComparison.Ordinal));
        var coquille = new ImpotSource.Presentation.Modules.Coquille();
        Assert.Equal(3, coquille.Modules.Count);
        Assert.DoesNotContain(coquille.Modules, m => m.EstAVenir || m.Etat == ImpotSource.Presentation.Modules.EtatModule.AVenir);
        Assert.Matches(@"ModuleTaxeFonciere\}""\>\s*<v:VueCadreTaxeFonciere", Source("MainWindow.xaml"));
    }

    [Fact]
    public void Les_dialogues_d_App_implementent_la_confirmation_de_la_reprise_dans_le_module_IR()
    {
        var source = Source("DialoguesWindows.cs");
        Assert.Contains("ConfirmerRepriseDansIr(", source, StringComparison.Ordinal);
        Assert.Contains("MessageBoxButton.YesNo", source, StringComparison.Ordinal);
    }
}

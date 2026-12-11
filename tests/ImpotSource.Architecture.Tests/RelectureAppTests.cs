using System.Reflection;
using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'écran de relecture des documents importés (J36 étape 2b, D53) : App n'est pas exécutable sous Linux, ses fichiers sont lus depuis la racine du dépôt. Fenêtre modale à lignes
/// modifiables, Appliquer désactivé tant que rien n'est coché, Annuler = Échap, confirmation de remplacement par MessageBox Oui / Non (Non par défaut), tous les textes viennent de Presentation, marque visible
/// dans le parcours, et, depuis J37 (étape 2b), le bouton d'import de la liasse dans le module Location meublée (aucun descripteur côté IR : aucune entrée côté IR).
/// </summary>
public class RelectureAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void La_relecture_s_affiche_dans_la_fenetre_dediee_modale_et_renvoie_vrai_seulement_sur_Appliquer()
    {
        var cs = Source("DialoguesWindows.cs");

        Assert.Matches(@"public bool AfficherRelectureImport\(RelectureImport relecture\)\s*=>[^;]*new FenetreRelectureImport\s*\{[^}]*Owner\s*=\s*proprietaire[^}]*DataContext\s*=\s*relecture[^}]*\}\s*\.ShowDialog\(\)\s*==\s*true\s*;", cs);
        Assert.DoesNotMatch(@"FenetreRelectureImport[^;]*\.Show\(\)", cs);
    }

    [Fact]
    public void La_confirmation_de_remplacement_est_un_Oui_Non_avec_Non_par_defaut_et_le_texte_remplacer_par_pour()
    {
        var cs = Source("DialoguesWindows.cs");
        var methode = Regex.Match(cs, @"public bool ConfirmerRemplacement\(string libelleChamp, string ancienne, string nouvelle\)(?<corps>.*?);", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        Assert.True(methode.Success, "ConfirmerRemplacement absente.");
        var corps = methode.Groups["corps"].Value;
        Assert.Contains("MessageBox.Show(proprietaire", corps, StringComparison.Ordinal);
        Assert.Contains("MessageBoxButton.YesNo", corps, StringComparison.Ordinal);
        Assert.Contains("MessageBoxResult.No)", corps, StringComparison.Ordinal);
        Assert.Contains("== MessageBoxResult.Yes", corps, StringComparison.Ordinal);
        Assert.Contains("Remplacer {ancienne} par {nouvelle} pour {libelleChamp} ?", corps, StringComparison.Ordinal);
    }

    [Fact]
    public void La_fenetre_de_relecture_montre_chaque_ligne_avec_une_valeur_modifiable_et_une_case_Retenir_sans_grille_de_donnees()
    {
        var xaml = Source("FenetreRelectureImport.xaml");

        // J37b : lignes dans un ItemsControl (pas de DataGrid : la fenêtre n'a qu'une zone défilante).
        Assert.Matches(@"<ItemsControl\b[^>]*ItemsSource=""\{Binding LignesAffichees\}""", xaml);
        Assert.DoesNotContain("<DataGrid", xaml, StringComparison.Ordinal);
        Assert.Matches(@"<CheckBox\b(?=[^>]*IsChecked=""\{Binding Retenir, Mode=TwoWay\}"")(?=[^>]*IsEnabled=""\{Binding PeutRetenir\}"")[^>]*/>", xaml);
        Assert.Matches(@"<TextBox\b(?=[^>]*Text=""\{Binding Valeur, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged\}"")[^>]*/>", xaml);
        foreach (var propriete in new[] { "Poste", "Champ", "ConfianceAffichee", "AncienneValeur", "Erreur", "CandidatsAffiches", "Motif", "Phrase", "Resultat", "Libelle" })
        {
            Assert.Contains("{Binding " + propriete, xaml, StringComparison.Ordinal);
        }

        foreach (var propriete in new[] { "Titre", "MillesimeAffiche", "Compteurs" })
        {
            Assert.Contains("{Binding " + propriete + "}", xaml, StringComparison.Ordinal);
        }

        Assert.Matches(@"<ItemsControl\b[^>]*ItemsSource=""\{Binding Controles\}""", xaml);
        Assert.Contains("{Binding ResumeControles", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Appliquer_est_desactive_tant_que_rien_n_est_coche_et_Annuler_ferme_par_Echap_sans_bouton_par_defaut()
    {
        var xaml = Source("FenetreRelectureImport.xaml");

        Assert.Matches(@"<Button\b(?=[^>]*Content=""\{x:Static pr:TextesRelecture\.Appliquer\}"")(?=[^>]*IsEnabled=""\{Binding PeutAppliquer\}"")(?=[^>]*Click=""SurAppliquer"")(?![^>]*IsDefault=""True"")[^>]*/>", xaml);
        Assert.Matches(@"<Button\b(?=[^>]*Content=""\{x:Static pr:TextesRelecture\.Annuler\}"")(?=[^>]*IsCancel=""True"")[^>]*/>", xaml);
        // Entrée dans une valeur modifiable ne doit déclencher ni Appliquer ni Annuler.
        Assert.DoesNotContain("IsDefault=\"True\"", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_textes_de_la_fenetre_viennent_de_Presentation_et_existent()
    {
        var xaml = Source("FenetreRelectureImport.xaml");
        var type = typeof(ImpotSource.Presentation.Import.Relecture.TextesRelecture);
        var references = Regex.Matches(xaml, @"\{x:Static pr:TextesRelecture\.(?<membre>\w+)\}", RegexOptions.CultureInvariant).Select(m => m.Groups["membre"].Value).Distinct().ToList();

        Assert.True(references.Count >= 10, "Moins de dix textes liés à TextesRelecture : les en-têtes et boutons ne viennent pas tous de Presentation.");
        foreach (var membre in references)
        {
            Assert.NotNull(type.GetField(membre, BindingFlags.Public | BindingFlags.Static));
        }

        Assert.Matches(@"xmlns:pr=""clr-namespace:ImpotSource\.Presentation\.Import\.Relecture;assembly=ImpotSource\.Presentation""", xaml);
        Assert.DoesNotMatch(@"Header=""[A-Za-zÀ-ÿ]", xaml);
        Assert.DoesNotMatch(@"Content=""[A-Za-zÀ-ÿ]", xaml);
    }

    [Fact]
    public void Le_code_behind_de_la_relecture_ne_fait_que_fermer_sur_Appliquer()
    {
        var cs = Source("FenetreRelectureImport.xaml.cs");

        Assert.Matches(@"InitializeComponent\(\)\s*;", cs);
        Assert.Matches(@"void\s+SurAppliquer\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)\s*=>\s*DialogResult\s*=\s*true\s*;", cs);
        Assert.Single(Regex.Matches(cs, @"=>"));
    }

    [Fact]
    public void L_import_de_la_liasse_est_un_bouton_du_module_Location_meublee_et_aucune_entree_cote_IR_ni_dans_le_menu_Fichier()
    {
        var xaml = Source("VueCadreLmnp.xaml");
        var cs = Source("VueCadreLmnp.xaml.cs");

        Assert.Matches(@"<Button\b(?=[^>]*Content=""\{x:Static ml:TextesImportLmnp\.BoutonImporterLiasse\}"")(?=[^>]*Click=""SurImporterLiasse"")(?=[^>]*IsEnabled=""\{Binding PeutImporterLiasse\}"")[^>]*/>", xaml);
        Assert.Matches(@"async\s+void\s+SurImporterLiasse\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
        Assert.Contains("await module.ImporterLiasseAsync();", cs, StringComparison.Ordinal);
        // Aucun descripteur côté IR : ni le menu, ni la fenêtre principale, ni l'application n'appellent l'import de document.
        foreach (var fichier in new[] { "MainWindow.xaml", "MainWindow.xaml.cs", "App.xaml", "App.xaml.cs", "VueParcoursIr.xaml", "VueModuleIr.xaml" })
        {
            if (File.Exists(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", fichier)))
            {
                var texte = Source(fichier);
                Assert.DoesNotContain("ImporterDocument", texte, StringComparison.Ordinal);
                Assert.DoesNotContain("ImporterLiasse", texte, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void La_relecture_montre_le_choix_du_logement_la_case_de_confirmation_les_rappels_et_le_repli_des_postes_de_controle()
    {
        var xaml = Source("FenetreRelectureImport.xaml");

        Assert.Matches(@"<ComboBox\b(?=[^>]*ItemsSource=""\{Binding Choix\.Options\}"")(?=[^>]*DisplayMemberPath=""Libelle"")(?=[^>]*SelectedItem=""\{Binding Choix\.Selection, Mode=TwoWay\}"")[^>]*/>", xaml);
        Assert.Matches(@"<CheckBox\b(?=[^>]*IsChecked=""\{Binding Choix\.Confirme, Mode=TwoWay\}"")(?=[^>]*Content=""\{Binding Choix\.LibelleConfirmation\}"")[^>]*/>", xaml);
        Assert.Contains("{Binding Choix.Titre}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Choix.Message}", xaml, StringComparison.Ordinal);
        Assert.Matches(@"<ItemsControl\b[^>]*ItemsSource=""\{Binding Rappels\}""", xaml);
        Assert.Matches(@"<CheckBox\b(?=[^>]*IsChecked=""\{Binding AfficherControlesSeuls, Mode=TwoWay\}"")(?=[^>]*Content=""\{x:Static pr:TextesRelecture\.AfficherControlesSeuls\}"")[^>]*/>", xaml);
        // Aucune valeur n'est choisie ni confirmée par la vue : le code-behind reste inchangé.
        Assert.Single(Regex.Matches(Source("FenetreRelectureImport.xaml.cs"), @"=>"));
    }

    [Fact]
    public void La_marque_importe_a_verifier_est_visible_dans_la_vue_experte_du_module_et_dans_le_parcours_Location_meublee()
    {
        var expert = Source("VueModuleLmnp.xaml");
        var parcours = Source("VueParcoursLmnp.xaml");
        var marque = @"<TextBlock\b(?=[^>]*Text=""\{Binding LibelleAVerifier\}"")(?=[^>]*Visibility=""\{Binding AVerifier, Converter=\{StaticResource BooleenVersVisibilite\}\}"")(?=[^>]*Background=""\{StaticResource FondAVerifier\}"")[^>]*/>";

        Assert.Matches(marque, expert);
        Assert.Matches(marque, parcours);
        // Zone « Je n'ai pas la durée » du parcours : la dotation d'une année pleine importée porte aussi la marque.
        Assert.Matches(@"<TextBlock\b(?=[^>]*Text=""\{Binding Dotation\.LibelleAVerifier\}"")(?=[^>]*Visibility=""\{Binding Dotation\.AVerifier, Converter=\{StaticResource BooleenVersVisibilite\}\}"")[^>]*/>", parcours);
    }

    [Fact]
    public void La_marque_importe_a_verifier_est_visible_dans_le_parcours_par_texte_et_par_fond()
    {
        var xaml = Source("VueParcoursIr.xaml");

        Assert.Matches(@"<TextBlock\b(?=[^>]*Text=""\{Binding LibelleAVerifier\}"")(?=[^>]*Visibility=""\{Binding AVerifier, Converter=\{StaticResource BooleenVersVisibilite\}\}"")(?=[^>]*Background=""\{StaticResource FondAVerifier\}"")[^>]*/>", xaml);
    }
}

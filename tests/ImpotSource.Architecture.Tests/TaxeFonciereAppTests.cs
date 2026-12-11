using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'écran du module « Taxe foncière » (J26, D48) : aucun bouton sans action (Click ou Command ; un ToggleButton aussi avec une liaison IsChecked), aide par champ (infobulle, texte d'aide,
/// bouton « ? » qui ouvre la fenêtre d'aide non modale), aucun texte d'aide en dur, légende, zones repliables, mentions, fenêtre d'aide, code-behind réduit aux clics. App n'est pas exécutable sous Linux : les fichiers
/// sont lus depuis la racine du dépôt.
/// </summary>
public class TaxeFonciereAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static string Vue() => Source("VueModuleTaxeFonciere.xaml");

    private static string Fenetre() => Source("FenetreAideTaxeFonciere.xaml");

    private static readonly Regex Bouton = new(@"<(?<type>Button|ToggleButton)(?=[\s/>])(?<attrs>[^>]*)>", RegexOptions.CultureInvariant);

    /// <summary>
    /// Boutons sans action d'un fichier XAML : un <c>&lt;Button&gt;</c> sans <c>Click</c> ni <c>Command</c>, un <c>&lt;ToggleButton&gt;</c> sans <c>Click</c>, <c>Command</c> ni liaison <c>IsChecked</c>. Un <c>IsCancel="True"</c> ou
    /// <c>IsDefault="True"</c> sans <c>Click</c> ne ferme rien dans une fenêtre non modale : il compte comme fautif. Ligne (à partir de 1) et balise.
    /// </summary>
    internal static IReadOnlyList<(int Ligne, string Balise)> BoutonsFautifs(string xaml)
    {
        var fautifs = new List<(int, string)>();
        foreach (Match m in Bouton.Matches(xaml))
        {
            var attrs = m.Groups["attrs"].Value;
            var action = attrs.Contains("Click=\"", StringComparison.Ordinal) || attrs.Contains("Command=\"", StringComparison.Ordinal)
                || (m.Groups["type"].Value == "ToggleButton" && (attrs.Contains("IsChecked=\"{Binding", StringComparison.Ordinal) || NomCiteParUnTexte(xaml, attrs)));
            if (!action)
            {
                var ligne = xaml.AsSpan(0, m.Index).Count('\n') + 1;
                fautifs.Add((ligne, m.Value));
            }
        }

        return fautifs;
    }

    /// <summary>J49 : un ToggleButton « ? » sans Click ni liaison IsChecked agit par son nom (<c>x:Name</c>) cité par un <c>ElementName=</c> (le texte d'aide se déplie sous le champ).</summary>
    private static bool NomCiteParUnTexte(string xaml, string attrs)
    {
        var nom = Regex.Match(attrs, @"\bx:Name=""(?<nom>\w+)""", RegexOptions.CultureInvariant);
        return nom.Success && Regex.IsMatch(xaml, @"ElementName=" + Regex.Escape(nom.Groups["nom"].Value) + @"\b", RegexOptions.CultureInvariant);
    }

    [Fact]
    public void Les_fichiers_du_module_existent_avec_leurs_classes()
    {
        Assert.Contains("x:Class=\"ImpotSource.App.VueModuleTaxeFonciere\"", Vue(), StringComparison.Ordinal);
        Assert.Contains("x:Class=\"ImpotSource.App.FenetreAideTaxeFonciere\"", Fenetre(), StringComparison.Ordinal);
        Assert.Contains("partial class VueModuleTaxeFonciere : UserControl", Source("VueModuleTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("partial class FenetreAideTaxeFonciere : Window, IFenetreAide", Source("FenetreAideTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_bouton_de_la_vue_ni_de_la_fenetre_d_aide_n_est_sans_action()
    {
        Assert.True(Bouton.Matches(Vue()).Count >= 3, "Trop peu de boutons dans la vue : le contrôle ne prouve rien.");
        Assert.True(Bouton.Matches(Fenetre()).Count >= 1, "Aucun bouton dans la fenêtre d'aide : le contrôle ne prouve rien.");
        foreach (var (nom, xaml) in new[] { ("VueModuleTaxeFonciere.xaml", Vue()), ("FenetreAideTaxeFonciere.xaml", Fenetre()) })
        {
            var fautifs = BoutonsFautifs(xaml);
            Assert.True(fautifs.Count == 0, nom + " : bouton(s) sans action : " + string.Join(" ; ", fautifs.Select(f => $"ligne {f.Ligne} : {f.Balise}")));
        }
    }

    [Fact]
    public void Le_controle_detecte_les_boutons_sans_action_et_accepte_ceux_qui_en_ont_une()
    {
        Assert.Single(BoutonsFautifs("<Button Content=\"Rien\" />"));
        Assert.Single(BoutonsFautifs("<Window>\n<Button Content=\"Fermer\" IsCancel=\"True\" />"));
        Assert.Equal(2, BoutonsFautifs("<Button Content=\"A\" IsDefault=\"True\"></Button><Button Content=\"B\"/>").Count);
        Assert.Single(BoutonsFautifs("<ToggleButton Content=\"?\" />"));
        Assert.Single(BoutonsFautifs("<ToggleButton x:Name=\"A1\" Style=\"{StaticResource BoutonAideChamp}\" />"));
        Assert.Empty(BoutonsFautifs("<ToggleButton x:Name=\"A1\" Style=\"{StaticResource BoutonAideChamp}\" /><TextBlock Visibility=\"{Binding IsChecked, ElementName=A1}\" />"));
        Assert.Single(BoutonsFautifs("<ToggleButton x:Name=\"A1\" /><TextBlock Visibility=\"{Binding IsChecked, ElementName=A12}\" />"));
        Assert.Equal(3, BoutonsFautifs("<Button>\n</Button>\n<Button Content=\"x\">").Select(f => f.Ligne).Max());
        Assert.Empty(BoutonsFautifs("<Button Click=\"SurX\" /><Button Command=\"{Binding C}\" /><ToggleButton IsChecked=\"{Binding Ouvert}\" /><ToggleButton Click=\"SurY\" />"));
        Assert.Empty(BoutonsFautifs("<Button.Style><Style /></Button.Style><ButtonBar />"));
    }

    // J27 : les listes de « Ma situation » sont des ComboBox, qui portent une infobulle, un texte d'aide et un bouton « ? » comme les autres champs.
    private static readonly Regex Saisie = new(@"<(TextBox|ComboBox|CheckBox)(?=[\s/>])[^>]*>", RegexOptions.CultureInvariant);

    [Fact]
    public void Chaque_champ_a_une_infobulle_un_texte_d_aide_lies_et_un_bouton_point_d_interrogation_qui_deplie_l_aide_sous_le_champ()
    {
        var xaml = Vue();
        var champs = Saisie.Matches(xaml);
        Assert.True(champs.Count >= 2, "Trop peu de champs : le contrôle ne prouve rien.");
        Assert.Empty(ErgonomieLmnpAppTests.ViolationsAide(xaml));
        foreach (Match c in champs)
        {
            Assert.Contains("AutomationProperties.Name=\"{Binding Libelle}\"", c.Value, StringComparison.Ordinal);
            Assert.Contains("ToolTip=\"{Binding Aide}\"", c.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.HelpText=\"{Binding Aide}\"", c.Value, StringComparison.Ordinal);
        }

        // J49 : plus aucun « ? » n'ouvre de fenêtre ; chacun est un ToggleButton du style commun, sans Click, nommé, dont le texte d'aide (AideChampsTaxeFonciere) se déplie sous le champ.
        var points = Regex.Matches(xaml, @"<ToggleButton(?=[\s/>])[^>]*>", RegexOptions.CultureInvariant).ToList();
        Assert.Equal(champs.Count, points.Count);
        Assert.DoesNotContain(Bouton.Matches(xaml), b => b.Groups["type"].Value == "Button" && b.Groups["attrs"].Value.Contains("Content=\"?\"", StringComparison.Ordinal));
        foreach (var p in points)
        {
            Assert.DoesNotContain("Click=", p.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("Content=", p.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.Name=\"{Binding NomAide}\"", p.Value, StringComparison.Ordinal);
            Assert.Contains("ToolTip=\"{Binding Aide}\"", p.Value, StringComparison.Ordinal);
            Assert.Contains("Style=\"{StaticResource BoutonAideChamp}\"", p.Value, StringComparison.Ordinal);
            var nom = Regex.Match(p.Value, @"x:Name=""(?<nom>\w+)""", RegexOptions.CultureInvariant).Groups["nom"].Value;
            Assert.NotEqual(string.Empty, nom);
            Assert.Single(Regex.Matches(xaml, @"Visibility=""\{Binding IsChecked, ElementName=" + nom + @", Converter=\{StaticResource BooleenVersVisibilite\}\}""", RegexOptions.CultureInvariant));
        }

        Assert.Equal(champs.Count, Regex.Matches(xaml, @"<TextBlock Text=""\{Binding Aide\}"" Style=""\{StaticResource TexteAide\}""", RegexOptions.CultureInvariant).Count);
        Assert.DoesNotContain("<Style x:Key=\"BoutonAide\"", xaml, StringComparison.Ordinal);

        var code = Source("VueModuleTaxeFonciere.xaml.cs");
        Assert.DoesNotMatch(@"void SurAide\(", code);
        Assert.DoesNotContain("IChampAvecAide", code, StringComparison.Ordinal);
        Assert.Contains("SelectionnerAide(null)", code, StringComparison.Ordinal);
        Assert.Contains("OuvertureAide", code, StringComparison.Ordinal);
        Assert.Contains(".Ouvrir()", code, StringComparison.Ordinal);
        Assert.Contains("Owner", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_texte_d_aide_n_est_ecrit_en_dur_dans_le_XAML_ni_dans_le_code_behind()
    {
        var constantes = typeof(AideChampsTaxeFonciere).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()!).ToList();
        var parametres = ImpotSource.Regles.FabriqueParametres.TaxeFonciere(2025);
        var dispositifs = ImpotSource.Regles.FabriqueParametres.DispositifsTaxeFonciere(2025);
        constantes.AddRange(typeof(AideChampsTaxeFonciere).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.ReturnType == typeof(string) && m.GetParameters().Length == 1)
            .Select(m => (string)m.Invoke(null, [m.GetParameters()[0].ParameterType == typeof(ImpotSource.Core.ParametresDispositifsTaxeFonciere) ? dispositifs : parametres])!));
        Assert.True(constantes.Count >= 28);
        foreach (var fichier in new[] { Vue(), Fenetre(), Source("VueModuleTaxeFonciere.xaml.cs"), Source("FenetreAideTaxeFonciere.xaml.cs") })
        {
            foreach (var c in constantes)
            {
                Assert.DoesNotContain(c[..40], fichier, StringComparison.Ordinal);
            }

            Assert.DoesNotMatch(@"x:Static\s+\w+:AideChampsTaxeFonciere\.(?!AideGenerale\b)", fichier);
        }
    }

    [Fact]
    public void La_vue_porte_la_legende_les_zones_repliables_la_valeur_locative_et_les_mentions_liees_au_ViewModel()
    {
        var xaml = Vue();
        Assert.Contains("* obligatoire", xaml, StringComparison.Ordinal);
        foreach (var liaison in new[]
        {
            "{Binding EnTete}", "{Binding RevenuNet}", "{Binding Commune}", "{Binding Epci}", "{Binding CasParticuliers}", "{Binding Teom}", "{Binding LibelleAffiche}", "{Binding Erreur}", "{Binding HasErreur, ",
            "{Binding MessageEtat}", "{Binding MessagesEcart}", "{Binding MessageArrondi}", "{Binding MessageNonMisEnRecouvrement}", "{Binding LignesControle}", "{Binding Trace}", "{Binding TotalAffiche}",
            "{Binding MontantAPayerAffiche}", "{Binding MentionNeConseillePas}", "{Binding MentionHorsPerimetre}", "{Binding ValeurLocative}", "{Binding BaseProposee}", "{Binding ExplicationBaseProposee}",
            "{Binding FraisTfpbEtGemapi}", "{Binding FraisSyndicatsEtTaxeIdf}", "{Binding FraisTse}", "{Binding FraisTeom}", "{Binding TotalAvis}", "{Binding MontantAPayerAvis}",
            "{Binding Erreurs}",
        })
        {
            Assert.Contains(liaison, xaml, StringComparison.Ordinal);
        }

        Assert.Contains("Header=\"{Binding EnTeteCasParticuliers}\" IsExpanded=\"{Binding CasParticuliersOuverts, Mode=TwoWay}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"{Binding EnTeteTeom}\" IsExpanded=\"{Binding TeomOuverte, Mode=TwoWay}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"J'ai la valeur locative cadastrale\" IsExpanded=\"{Binding ValeurLocativeOuverte, Mode=TwoWay}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Content=\"Utiliser cette base\"", xaml, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutUtiliserBase}\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Sections[", xaml, StringComparison.Ordinal);
        foreach (Match texte in Regex.Matches(xaml, @"<TextBox(?=[\s/>])[^>]*>"))
        {
            Assert.Contains("Text=\"{Binding Texte, UpdateSourceTrigger=PropertyChanged}\"", texte.Value, StringComparison.Ordinal);
        }

        foreach (Match colonne in Regex.Matches(xaml, @"<DataGridTextColumn(?=\s)[^>]*>", RegexOptions.CultureInvariant))
        {
            Assert.Contains("Mode=OneWay", colonne.Value, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_zone_Ma_situation_et_le_bouton_de_reprise_sont_lies_au_ViewModel_et_la_vue_n_a_aucune_regle()
    {
        var xaml = Vue();
        Assert.Contains("Header=\"{Binding EnTeteSituation}\" IsExpanded=\"{Binding SituationOuverte, Mode=TwoWay}\"", xaml, StringComparison.Ordinal);
        foreach (var liaison in new[]
        {
            "{Binding Situation}", "{Binding DateNaissance}", "{Binding AspaOuAsi}", "{Binding Aah}", "{Binding Occupation}", "{Binding MaintienOrigine}", "{Binding MaintienAnnee}", "{Binding QuotePart}", "{Binding Rfr}",
            "{Binding Parts}", "{Binding Dispositifs}", "{Binding MentionsDispositifs}", "{Binding MessageAvantApres}", "{Binding MentionOrigineReprise}", "{Binding InfobulleReprise}", "{Binding Options}",
        })
        {
            Assert.Contains(liaison, xaml, StringComparison.Ordinal);
        }

        var reprise = Bouton.Matches(xaml).Single(b => b.Groups["attrs"].Value.Contains("Reprendre de l'impôt sur le revenu", StringComparison.Ordinal)).Value;
        Assert.Contains("Click=\"SurReprendreDeLIr\"", reprise, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutReprendreDeLIr}\"", reprise, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding InfobulleReprise}\"", reprise, StringComparison.Ordinal);
        Assert.Contains("ToolTipService.ShowOnDisabled=\"True\"", reprise, StringComparison.Ordinal);
        Assert.Contains("ReprendreDeLIr()", Source("VueModuleTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
        foreach (Match liste in Regex.Matches(xaml, @"<ComboBox(?=[\s/>])[^>]*>", RegexOptions.CultureInvariant))
        {
            Assert.Contains("ItemsSource=\"{Binding Options}\"", liste.Value, StringComparison.Ordinal);
            Assert.Contains("SelectedValue=\"{Binding Valeur, Mode=TwoWay}\"", liste.Value, StringComparison.Ordinal);
            Assert.Contains("SelectedValuePath=\"Cle\"", liste.Value, StringComparison.Ordinal);
            Assert.Contains("DisplayMemberPath=\"Libelle\"", liste.Value, StringComparison.Ordinal);
        }

        // Un seul gabarit de liste, utilisé pour l'occupation et l'origine du maintien.
        Assert.Single(Regex.Matches(xaml, "<ComboBox", RegexOptions.CultureInvariant));
        foreach (var interdit in new[] { "1417", "12793", "12 793", "3416", "100 €" })
        {
            Assert.DoesNotContain(interdit, xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Aucune_valeur_n_est_calculee_dans_la_vue_la_base_proposee_vient_du_ViewModel()
    {
        var xaml = Vue();
        Assert.DoesNotContain("50", xaml.Replace("MaxWidth=\"500\"", string.Empty, StringComparison.Ordinal).Replace("Width=\"150\"", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("StringFormat", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Converter={StaticResource Calcul", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_code_behind_de_la_vue_se_borne_a_relayer_les_clics()
    {
        var source = Source("VueModuleTaxeFonciere.xaml.cs");
        Assert.Contains("InitializeComponent()", source, StringComparison.Ordinal);
        Assert.Contains("UtiliserBase()", source, StringComparison.Ordinal);
        foreach (var interdit in new[] { "decimal", "double", "float", "Math.", "DateTime", "CultureInfo", "ImpotSource.Core", "FabriqueParametres", "Regles" })
        {
            Assert.DoesNotContain(interdit, source, StringComparison.Ordinal);
        }

        foreach (Match m in Regex.Matches(Vue(), @"Click=""(?<nom>\w+)"""))
        {
            Assert.Contains("void " + m.Groups["nom"].Value + "(", source, StringComparison.Ordinal);
        }

        Assert.Equal(Regex.Matches(source, @"void Sur\w+\(").Count, Regex.Matches(source, @"void Sur\w+\(object sender, RoutedEventArgs e\)").Count);
    }

    [Fact]
    public void La_fenetre_d_aide_est_non_modale_redimensionnable_et_son_bouton_Fermer_ferme_vraiment()
    {
        var xaml = Fenetre();
        var code = Source("FenetreAideTaxeFonciere.xaml.cs");
        Assert.DoesNotContain("ResizeMode=\"NoResize\"", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding AideGenerale}", xaml, StringComparison.Ordinal);
        Assert.Matches(@"<ListBox\b(?=[^>]*ItemsSource=""\{Binding EntreesAide\}"")(?=[^>]*SelectedItem=""\{Binding EntreeAideSelectionnee, Mode=TwoWay\}"")[^>]*>", xaml);
        Assert.Contains("{Binding Libelle}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Aide}", xaml, StringComparison.Ordinal);
        var fermer = Bouton.Matches(xaml).Single(b => b.Groups["attrs"].Value.Contains("Content=\"Fermer\"", StringComparison.Ordinal)).Value;
        Assert.Contains("Click=\"SurFermer\"", fermer, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=", fermer, StringComparison.Ordinal);
        Assert.Matches(@"void SurFermer\(object sender, RoutedEventArgs e\) => Close\(\);", code);
        Assert.Contains("IFenetreAide", code, StringComparison.Ordinal);
        Assert.Contains("Show()", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog", code, StringComparison.Ordinal);
        Assert.Contains("Fermee?.Invoke()", code, StringComparison.Ordinal);
        Assert.Contains("ScrollIntoView", code, StringComparison.Ordinal);
    }

    [Fact]
    public void L_ouverture_de_la_fenetre_d_aide_est_a_instance_unique_et_le_bouton_general_l_ouvre()
    {
        var xaml = Vue();
        var code = Source("VueModuleTaxeFonciere.xaml.cs");
        Assert.Contains("new(() => new FenetreAideTaxeFonciere", code, StringComparison.Ordinal);
        Assert.Contains("static readonly OuvertureAide", code, StringComparison.Ordinal);
        var general = Bouton.Matches(xaml).Single(b => b.Groups["attrs"].Value.Contains("Click=\"SurOuvrirAideGenerale\"", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"Ouvrir l'aide dans une fenêtre\"", general, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"Ouvrir l'aide dans une fenêtre\"", general, StringComparison.Ordinal);
        Assert.Matches(@"void SurOuvrirAideGenerale\(", code);
    }
}

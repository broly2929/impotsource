using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'ergonomie de la saisie du module « Location meublée » (J23c, D45) : aide par champ (infobulle, texte d'aide, bouton « ? » nommé), onglets groupés comparés à leur description
/// dans Presentation, légende obligatoire / facultatif, zones « Cas particuliers » repliables, fenêtre d'aide non modale et gabarits d'aide partagés. App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class ErgonomieLmnpAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static string Vue() => Source("VueModuleLmnp.xaml");

    /// <summary>Texte du gabarit <paramref name="cle"/> (de sa clé à la fin de l'élément DataTemplate).</summary>
    private static string Gabarit(string xaml, string cle)
    {
        var debut = xaml.IndexOf("x:Key=\"" + cle + "\"", StringComparison.Ordinal);
        Assert.True(debut >= 0, "Gabarit absent : " + cle);
        return xaml.Substring(debut, xaml.IndexOf("</DataTemplate>", debut, StringComparison.Ordinal) - debut);
    }

    private static readonly Regex AideLiee = new(@"^\{(?:Binding Aide|x:Static ml:AideChampsLmnp\.(?<membre>\w+))\}$", RegexOptions.CultureInvariant);

    private static string Attribut(string balise, string nom)
    {
        var m = Regex.Match(balise, @"(?<![\w.])" + Regex.Escape(nom) + @"=""(?<valeur>[^""]*)""", RegexOptions.CultureInvariant);
        return m.Success ? m.Groups["valeur"].Value : string.Empty;
    }

    internal static IReadOnlyList<string> ViolationsAide(string xaml)
    {
        var violations = new List<string>();
        var controles = Regex.Matches(xaml, @"<(TextBox|ComboBox|CheckBox)\b[^>]*>", RegexOptions.CultureInvariant);
        foreach (Match c in controles)
        {
            var type = c.Groups[1].Value;
            var nom = Attribut(c.Value, "AutomationProperties.Name");
            var infobulle = Attribut(c.Value, "ToolTip");
            var texte = Attribut(c.Value, "AutomationProperties.HelpText");
            if (!AideLiee.IsMatch(infobulle))
            {
                violations.Add($"{type} « {nom} » : ToolTip absent ou en dur (« {infobulle} »)");
            }

            if (!AideLiee.IsMatch(texte))
            {
                violations.Add($"{type} « {nom} » : AutomationProperties.HelpText absent ou en dur (« {texte} »)");
            }

            if (infobulle != texte)
            {
                violations.Add($"{type} « {nom} » : ToolTip et HelpText différents");
            }
        }

        foreach (Match b in Regex.Matches(xaml, @"<ToggleButton\b[^>]*>", RegexOptions.CultureInvariant))
        {
            var nom = Attribut(b.Value, "AutomationProperties.Name");
            if (nom != "{Binding NomAide}" && !nom.StartsWith("Aide : ", StringComparison.Ordinal))
            {
                violations.Add($"ToggleButton sans nom accessible « Aide : … » (« {nom} »)");
            }

            if (!AideLiee.IsMatch(Attribut(b.Value, "ToolTip")))
            {
                violations.Add($"ToggleButton « {nom} » : ToolTip absent ou en dur");
            }

            if (!Attribut(b.Value, "Style").Contains("BoutonAide", StringComparison.Ordinal))
            {
                violations.Add($"ToggleButton « {nom} » : style BoutonAide absent");
            }

            if (Attribut(b.Value, "x:Name").Length == 0)
            {
                violations.Add($"ToggleButton « {nom} » : x:Name absent (le texte d'aide en dépend)");
            }
        }

        return violations;
    }

    [Fact]
    public void Chaque_controle_de_saisie_de_la_vue_LMNP_a_une_infobulle_et_un_texte_d_aide_lies_sans_texte_en_dur()
    {
        var xaml = Vue();
        var controles = Regex.Matches(xaml, @"<(TextBox|ComboBox|CheckBox)\b[^>]*>", RegexOptions.CultureInvariant);
        Assert.True(controles.Count >= 10, "Trop peu de contrôles trouvés : le contrôle ne prouve rien.");
        Assert.Empty(ViolationsAide(xaml));
    }

    [Fact]
    public void Les_infobulles_d_aide_sont_bornees_en_largeur_et_passent_a_la_ligne()
    {
        var app = Source("App.xaml");
        var style = Regex.Match(app, @"<Style TargetType=""ToolTip"">.*?</Style>", RegexOptions.Singleline | RegexOptions.CultureInvariant).Value;
        Assert.Contains("MaxWidth", style, StringComparison.Ordinal);
        Assert.Contains("TextWrapping=\"Wrap\"", style, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_bouton_d_aide_a_un_nom_accessible_et_son_texte_d_aide_depend_de_lui_une_seule_fois()
    {
        var xaml = Vue();
        var boutons = Regex.Matches(xaml, @"<ToggleButton\b[^>]*>", RegexOptions.CultureInvariant);
        var controles = Regex.Matches(xaml, @"<(TextBox|ComboBox|CheckBox)\b[^>]*>", RegexOptions.CultureInvariant);
        Assert.Equal(controles.Count, boutons.Count);
        foreach (Match b in boutons)
        {
            var nom = Attribut(b.Value, "x:Name");
            var references = Regex.Matches(xaml, @"ElementName=" + Regex.Escape(nom) + @"\b").Count;
            Assert.True(references == 1, $"Le bouton {nom} est référencé {references} fois par un texte d'aide (1 attendu).");
        }

        // Le bouton « ? » est atteignable au clavier : jamais IsTabStop faux ni Focusable faux sur un bouton d'aide.
        Assert.DoesNotMatch(@"<ToggleButton\b[^>]*(IsTabStop=""False""|Focusable=""False"")", xaml);
        // J49 : le style du « ? » est unique, dans App.xaml (BoutonAideChamp), et plus local à la vue.
        Assert.DoesNotContain("x:Key=\"BoutonAide\"", xaml, StringComparison.Ordinal);
        Assert.Contains("x:Key=\"BoutonAideChamp\"", Source("App.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Le_controle_d_aide_detecte_un_texte_en_dur_une_aide_absente_et_un_bouton_sans_nom()
    {
        var fautif = "<TextBox ToolTip=\"Texte\" AutomationProperties.HelpText=\"Texte\" AutomationProperties.Name=\"a\"/><ComboBox AutomationProperties.Name=\"b\"/>"
            + "<CheckBox ToolTip=\"{Binding Aide}\" AutomationProperties.HelpText=\"{x:Static ml:AideChampsLmnp.CaseNonLoue}\"/><ToggleButton ToolTip=\"x\"/>";
        Assert.Equal(9, ViolationsAide(fautif).Count);
        var correct = "<TextBox ToolTip=\"{Binding Aide}\" AutomationProperties.HelpText=\"{Binding Aide}\"/><ComboBox ToolTip=\"{x:Static ml:AideChampsLmnp.ListeTitulaire}\" AutomationProperties.HelpText=\"{x:Static ml:AideChampsLmnp.ListeTitulaire}\"/>"
            + "<ToggleButton x:Name=\"A1\" Style=\"{StaticResource BoutonAide}\" AutomationProperties.Name=\"{Binding NomAide}\" ToolTip=\"{Binding Aide}\"/>";
        Assert.Empty(ViolationsAide(correct));
    }

    [Fact]
    public void Chaque_x_Static_d_aide_ou_d_onglets_de_la_vue_designe_un_membre_public_non_vide_de_Presentation()
    {
        var xaml = Vue();
        var statiques = Regex.Matches(xaml, @"\{x:Static ml:(?<classe>\w+)\.(?<membre>\w+)\}", RegexOptions.CultureInvariant);
        var aides = statiques.Where(m => m.Groups["classe"].Value == "AideChampsLmnp").Select(m => m.Groups["membre"].Value).ToHashSet(StringComparer.Ordinal);
        foreach (var membre in new[] { "ListeOptionFrais", "ListeTitulaire", "ListeNatureImmobilisation", "ListeNatureCharge", "CaseSuperSimplifiee", "CaseNonLoue", "CaseCotisations" })
        {
            Assert.Contains(membre, aides);
        }

        foreach (var m in statiques.Where(m => m.Groups["classe"].Value is "AideChampsLmnp" or "OngletsLmnp"))
        {
            var type = typeof(AideChampsLmnp).Assembly.GetType("ImpotSource.Presentation.Modules.Lmnp." + m.Groups["classe"].Value);
            Assert.NotNull(type);
            var champ = type!.GetField(m.Groups["membre"].Value, BindingFlags.Public | BindingFlags.Static);
            Assert.True(champ is not null, "x:Static inconnu : " + m.Value);
            Assert.False(string.IsNullOrWhiteSpace((string?)champ!.GetRawConstantValue()), "x:Static vide : " + m.Value);
        }
    }

    [Fact]
    public void Les_en_tetes_d_onglets_du_XAML_sont_ceux_de_la_description_de_Presentation_dans_le_meme_ordre()
    {
        var xaml = Vue();
        var entetes = Regex.Matches(xaml, @"<TabItem\b[^>]*\bHeader=""(?<nom>[^""]+)""", RegexOptions.CultureInvariant).Select(m => m.Groups["nom"].Value).ToList();
        Assert.Equal(OngletsLmnp.EnTetesDansLOrdre(), entetes);
    }

    [Fact]
    public void Les_reperes_de_groupe_ne_sont_pas_selectionnables_et_chaque_groupe_a_son_style()
    {
        var xaml = Vue();
        var styles = new Dictionary<string, string> { ["Saisie"] = "StyleOngletSaisie", ["Résultats"] = "StyleOngletResultats", ["Aide"] = "StyleOngletAide" };
        foreach (var groupe in OngletsLmnp.Groupes)
        {
            Assert.Contains("x:Key=\"" + styles[groupe.Nom] + "\"", xaml, StringComparison.Ordinal);
            foreach (var onglet in groupe.Onglets)
            {
                var balise = Regex.Match(xaml, @"<TabItem\b[^>]*\bHeader=""" + Regex.Escape(onglet) + @"""[^>]*>").Value;
                Assert.Contains("Style=\"{StaticResource " + styles[groupe.Nom] + "}\"", balise, StringComparison.Ordinal);
            }

            if (groupe.AvecRepere)
            {
                var repere = Regex.Match(xaml, @"<TabItem\b[^>]*\bHeader=""" + Regex.Escape(groupe.Nom) + @"""[^>]*>").Value;
                Assert.Contains("IsEnabled=\"False\"", repere, StringComparison.Ordinal);
                Assert.Contains("IsTabStop=\"False\"", repere, StringComparison.Ordinal);
                Assert.Contains("Focusable=\"False\"", repere, StringComparison.Ordinal);
                Assert.Contains("Style=\"{StaticResource StyleRepereGroupe}\"", repere, StringComparison.Ordinal);
            }
        }

        Assert.Contains("x:Key=\"StyleRepereGroupe\"", xaml, StringComparison.Ordinal);
        Assert.Equal(3, styles.Values.Distinct().Count());
    }

    [Fact]
    public void La_legende_obligatoire_est_en_haut_des_trois_onglets_de_saisie_et_seulement_la()
    {
        var xaml = Vue();
        Assert.Equal(3, Regex.Matches(xaml, @"\{x:Static ml:OngletsLmnp\.LegendeObligatoire\}").Count);
        foreach (var nom in OngletsLmnp.Groupes[0].Onglets)
        {
            var debut = xaml.IndexOf("Header=\"" + nom + "\"", StringComparison.Ordinal);
            var fin = xaml.IndexOf("</TabItem>", debut, StringComparison.Ordinal);
            Assert.Contains("OngletsLmnp.LegendeObligatoire", xaml.Substring(debut, fin - debut), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_libelles_affiches_portent_facultatif_et_les_deficits_aussi()
    {
        var xaml = Vue();
        Assert.Equal(2, Regex.Matches(xaml, @"Text=""\{Binding LibelleAffiche\}""").Count);
        Assert.Matches(@"<TextBlock\b[^>]*Text=""\{Binding LibelleAffiche\}""[^>]*TextWrapping=""Wrap""", xaml);
        Assert.Contains("{Binding LibelleAffiche}", Gabarit(xaml, "GabaritChamp"), StringComparison.Ordinal);
        Assert.Contains("{Binding LibelleAffiche}", Gabarit(xaml, "GabaritDeficit"), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_zones_Cas_particuliers_sont_des_Expander_lies_en_TwoWay_avec_un_en_tete_a_compteur()
    {
        var xaml = Vue();
        var expanders = Regex.Matches(xaml, @"<Expander\b[^>]*>", RegexOptions.CultureInvariant);
        // J23d (D46) : un Expander de plus, la zone « Je n'ai pas la durée » de chaque immobilisation (liée à DeductionDuree.Ouverte, vérifiée dans le test dédié) ; les autres sont les zones « Cas particuliers ».
        var casParticuliers = expanders.Where(e => !e.Value.Contains("DeductionDuree.", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, expanders.Count);
        Assert.Equal(2, casParticuliers.Count);
        foreach (var e in casParticuliers)
        {
            Assert.Contains("IsExpanded=\"{Binding CasParticuliersOuverts, Mode=TwoWay}\"", e.Value, StringComparison.Ordinal);
            Assert.Contains("Header=\"{Binding EnTeteCasParticuliers}\"", e.Value, StringComparison.Ordinal);
        }

        // Zone du bien : cession (champ, mention, note), non loué, valeur locative et date de sortie des immobilisations ; la sortie a quitté la ligne principale de l'immobilisation.
        var gabaritBien = xaml.Substring(xaml.IndexOf("x:Key=\"GabaritBien\"", StringComparison.Ordinal));
        var zone = gabaritBien.Substring(gabaritBien.IndexOf("<Expander", StringComparison.Ordinal), gabaritBien.IndexOf("</Expander>", StringComparison.Ordinal) - gabaritBien.IndexOf("<Expander", StringComparison.Ordinal));
        foreach (var attendu in new[] { "Content=\"{Binding DateCession}\"", "MentionCessionHorsPerimetre", "Cession : la dotation", "NonLoueSurExercice", "Content=\"{Binding ValeurLocative}\"", "ItemsSource=\"{Binding Immobilisations}\"" })
        {
            Assert.Contains(attendu, zone, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Sortie", Gabarit(xaml, "GabaritImmobilisation"), StringComparison.Ordinal);
        Assert.Contains("Content=\"{Binding Sortie}\"", xaml, StringComparison.Ordinal);

        // Zone du module : la case « comptabilité super simplifiée » est dans l'Expander de l'onglet Logements, et nulle part ailleurs.
        var biens = xaml.Substring(xaml.IndexOf("<TabItem Header=\"Logements\"", StringComparison.Ordinal));
        var debut = biens.IndexOf("<Expander", StringComparison.Ordinal);
        var zoneModule = biens.Substring(debut, biens.IndexOf("</Expander>", debut, StringComparison.Ordinal) - debut);
        Assert.Contains("IsChecked=\"{Binding ComptabiliteSuperSimplifiee}\"", zoneModule, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(xaml, @"IsChecked=""\{Binding ComptabiliteSuperSimplifiee\}"""));
    }

    [Fact]
    public void La_zone_Je_n_ai_pas_la_duree_est_dans_l_immobilisation_absente_pour_un_terrain_et_le_bouton_utilise_la_proposition()
    {
        var xaml = Vue();
        var gabarit = Gabarit(xaml, "GabaritImmobilisation");
        var expander = Regex.Match(gabarit, @"<Expander\b[^>]*>", RegexOptions.CultureInvariant).Value;
        Assert.Contains("Header=\"{Binding DeductionDuree.Titre}\"", expander, StringComparison.Ordinal);
        Assert.Contains("IsExpanded=\"{Binding DeductionDuree.Ouverte, Mode=TwoWay}\"", expander, StringComparison.Ordinal);
        Assert.Contains("Visibility=\"{Binding DureeApplicable,", expander, StringComparison.Ordinal);
        foreach (var champ in new[] { "Dotation", "CumulPremiereAnnee", "CumulAnneeSuivante" })
        {
            Assert.Contains("Content=\"{Binding " + champ + "}\" ContentTemplate=\"{StaticResource GabaritChamp}\"", gabarit, StringComparison.Ordinal);
        }

        Assert.Contains("{Binding Message}", gabarit, StringComparison.Ordinal);
        Assert.Contains("{Binding Consignes}", gabarit, StringComparison.Ordinal);
        var bouton = Regex.Match(gabarit, @"<Button\b[^>]*Click=""SurUtiliserDuree""[^>]*>", RegexOptions.CultureInvariant).Value;
        Assert.Contains("Content=\"Utiliser cette durée\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutUtiliser}\"", bouton, StringComparison.Ordinal);
        var code = Source("VueModuleLmnp.xaml.cs");
        Assert.Contains("SurUtiliserDuree", code, StringComparison.Ordinal);
        Assert.Contains("DeductionDuree>(sender)?.Utiliser()", code, StringComparison.Ordinal);
    }

    [Fact]
    public void J55_le_message_et_le_bouton_Utiliser_cette_duree_sont_hors_du_repli_sous_le_champ_Duree()
    {
        var gabarit = Gabarit(Vue(), "GabaritImmobilisation");
        var debut = gabarit.IndexOf("<Expander", StringComparison.Ordinal);
        var fin = gabarit.IndexOf("</Expander>", debut, StringComparison.Ordinal);
        var repli = gabarit.Substring(debut, fin - debut);
        var hors = gabarit.Remove(debut, fin - debut);

        Assert.DoesNotContain("SurUtiliserDuree", repli, StringComparison.Ordinal);
        Assert.DoesNotContain("{Binding Message}", repli, StringComparison.Ordinal);
        Assert.Contains("{Binding Consignes}", repli, StringComparison.Ordinal);

        // Le champ Durée, puis (dans la même pile) la marque, le message et le bouton, visibles selon AfficherHorsZone.
        var champ = hors.IndexOf("Content=\"{Binding DureeAnnees}\"", StringComparison.Ordinal);
        var zone = hors.IndexOf("Visibility=\"{Binding AfficherHorsZone,", StringComparison.Ordinal);
        var message = hors.IndexOf("Text=\"{Binding Message}\"", StringComparison.Ordinal);
        var bouton = hors.IndexOf("Click=\"SurUtiliserDuree\"", StringComparison.Ordinal);
        Assert.True(champ >= 0 && champ < zone && zone < message && message < bouton, "Ordre attendu : champ Durée, zone visible, message, bouton.");
        Assert.Contains("Text=\"{Binding LibelleAVerifier}\"", hors.Substring(zone), StringComparison.Ordinal);
        var boutonXaml = Regex.Match(hors, @"<Button\b[^>]*Click=""SurUtiliserDuree""[^>]*>", RegexOptions.CultureInvariant).Value;
        Assert.Contains("Content=\"Utiliser cette durée\"", boutonXaml, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutUtiliser}\"", boutonXaml, StringComparison.Ordinal);
        Assert.Contains("ToolTipService.ShowOnDisabled=\"True\"", boutonXaml, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(gabarit, "SurUtiliserDuree"));
    }

    [Fact]
    public void La_fenetre_d_aide_est_non_modale_redimensionnable_et_utilise_les_gabarits_partages()
    {
        var xaml = Source("FenetreAide.xaml");
        var code = Source("FenetreAide.xaml.cs");
        Assert.Contains("x:Class=\"ImpotSource.App.FenetreAide\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("ResizeMode=\"NoResize\"", xaml, StringComparison.Ordinal);
        Assert.Matches(@"<ItemsControl\b[^>]*ItemsSource=""\{Binding Aide\}""", xaml);
        Assert.Contains("IFenetreAide", code, StringComparison.Ordinal);
        Assert.Contains("Show()", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog", code, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog", Source("VueModuleLmnp.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("Owner", Source("VueModuleLmnp.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("Fermee?.Invoke()", code, StringComparison.Ordinal);

        // Les cinq gabarits de blocs sont dans un seul dictionnaire fusionné dans l'application : l'onglet et la fenêtre ont exactement le même rendu.
        var gabarits = Source("GabaritsAide.xaml");
        foreach (var type in new[] { "BlocTitre", "BlocParagraphe", "BlocListe", "BlocTableau", "BlocCitation" })
        {
            Assert.Contains($"DataType=\"{{x:Type mo:{type}}}\"", gabarits, StringComparison.Ordinal);
            Assert.DoesNotContain($"DataType=\"{{x:Type mo:{type}}}\"", Vue(), StringComparison.Ordinal);
            Assert.DoesNotContain($"DataType=\"{{x:Type mo:{type}}}\"", xaml, StringComparison.Ordinal);
        }

        Assert.Contains("<ResourceDictionary Source=\"GabaritsAide.xaml\" />", Source("App.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Deux_boutons_ouvrent_la_fenetre_d_aide_et_le_code_behind_se_borne_a_relayer()
    {
        var xaml = Vue();
        var boutons = Regex.Matches(xaml, @"<Button\b[^>]*Click=""SurOuvrirAide""[^>]*>", RegexOptions.CultureInvariant);
        Assert.Equal(2, boutons.Count);
        foreach (Match b in boutons)
        {
            Assert.Contains("Content=\"Ouvrir l'aide dans une fenêtre\"", b.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.Name=\"Ouvrir l'aide dans une fenêtre\"", b.Value, StringComparison.Ordinal);
        }

        var code = Source("VueModuleLmnp.xaml.cs");
        Assert.Contains("OuvertureAide", code, StringComparison.Ordinal);
        Assert.Contains(".Ouvrir()", code, StringComparison.Ordinal);
        Assert.Matches(@"void SurOuvrirAide\(", code);

        // Le premier bouton est en haut de l'onglet Aide (avant son ScrollViewer), le second dans le panneau de droite.
        var onglet = xaml.Substring(xaml.IndexOf("<TabItem Header=\"Aide\"", StringComparison.Ordinal));
        Assert.True(onglet.IndexOf("SurOuvrirAide", StringComparison.Ordinal) < onglet.IndexOf("<ScrollViewer", StringComparison.Ordinal));
        var panneau = xaml.Substring(xaml.IndexOf("État du calcul", StringComparison.Ordinal), xaml.IndexOf("<TabControl", StringComparison.Ordinal) - xaml.IndexOf("État du calcul", StringComparison.Ordinal));
        Assert.Contains("SurOuvrirAide", panneau, StringComparison.Ordinal);
    }
}

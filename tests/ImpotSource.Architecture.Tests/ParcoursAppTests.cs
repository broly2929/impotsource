using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour le parcours par questions (J29, D50) : vue cadre avec bouton de bascule toujours visible, panneau de résultat partagé, vue du parcours (défilement vertical seul, ordre fixe,
/// questions masquées repliées, aide accessible, zone des acomptes repliable, renvois, lecture seule, glossaire repliable), aucun texte de question, d'aide ou de glossaire en dur, confirmation d'effacement.
/// App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class ParcoursAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static readonly string[] Vues = ["VueCadreIr.xaml", "VueParcoursIr.xaml", "PanneauResultatIr.xaml"];

    private static readonly Regex Controle = new(@"<(?<type>TextBox|Button|ToggleButton|ComboBox|CheckBox|Expander)(?=[\s/>])(?<attrs>[^>]*)>", RegexOptions.CultureInvariant);

    [Fact]
    public void Les_trois_vues_existent_avec_leurs_classes_et_un_code_behind_reduit()
    {
        foreach (var vue in Vues)
        {
            var nom = Path.GetFileNameWithoutExtension(vue);
            Assert.Contains($"x:Class=\"ImpotSource.App.{nom}\"", Source(vue), StringComparison.Ordinal);
            Assert.Contains($"partial class {nom} : UserControl", Source(vue + ".cs"), StringComparison.Ordinal);
            Assert.Contains("InitializeComponent()", Source(vue + ".cs"), StringComparison.Ordinal);
            foreach (var interdit in new[] { "decimal", "double", "float", "Math.", "DateTime", "CultureInfo", "ImpotSource.Core", "ImpotSource.Regles", "ImpotSource.Optimiseur" })
            {
                Assert.DoesNotContain(interdit, Source(vue + ".cs"), StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void Le_gabarit_du_module_IR_mene_a_la_vue_cadre()
    {
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mi:ModuleIr\}"">\s*<v:VueCadreIr />", Source("MainWindow.xaml"));
        Assert.DoesNotContain("VueParcoursIr", Source("MainWindow.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Le_cadre_porte_un_bouton_de_bascule_toujours_visible_et_deux_vues_exclusives()
    {
        var xaml = Source("VueCadreIr.xaml");
        // J39 : la barre porte aussi le bouton d'import d'un avis (voir ImportAvisImpotRevenuAppTests) ; le bouton de bascule est celui dont le clic est SurBasculer, et il est seul de son espèce.
        Assert.Equal(3, Controle.Matches(xaml).Count(m => m.Groups["type"].Value == "Button")); // bascule, import, guide (J49)
        var bouton = Assert.Single(Controle.Matches(xaml), m => m.Groups["type"].Value == "Button" && m.Value.Contains("Click=\"SurBasculer\"", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{Binding LibelleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("Click=\"SurBasculer\"", bouton, StringComparison.Ordinal);
        // J49 : nom accessible sans « _ » (NomBascule), infobulle et texte d'aide au nom de la vue (InfobulleBascule).
        Assert.Contains("AutomationProperties.Name=\"{Binding NomBascule}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("AutomationProperties.Name=\"{Binding LibelleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding InfobulleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.HelpText=\"{Binding InfobulleBascule}\"", bouton, StringComparison.Ordinal);
        // Toujours visible : ni Visibility, ni IsEnabled, ni style à déclencheur sur le bouton ; il est avant les deux vues.
        Assert.DoesNotContain("Visibility", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("IsEnabled", bouton, StringComparison.Ordinal);
        Assert.True(xaml.IndexOf("<Button", StringComparison.Ordinal) < xaml.IndexOf("<v:VueParcoursIr", StringComparison.Ordinal));
        Assert.Matches(@"<v:VueParcoursIr\b[^>]*Visibility=""\{Binding VueParcoursActive, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.Matches(@"<v:VueModuleIr\b(?=[^>]*DataContext=""\{Binding Vue\}"")(?=[^>]*Visibility=""\{Binding VueExperteActive, Converter=\{StaticResource BooleenVersVisibilite\}\}"")", xaml);
        Assert.DoesNotContain("Vue experte", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Parcours par questions", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_code_behind_du_cadre_appelle_les_methodes_publiques_du_module()
    {
        var source = Source("VueCadreIr.xaml.cs");
        Assert.Contains("void SurBasculer(", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersVueExperte()", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersParcours()", source, StringComparison.Ordinal);
        Assert.Contains("VueParcoursActive", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_panneau_de_resultat_est_partage_par_les_deux_vues_et_garde_ses_liaisons_et_sa_largeur()
    {
        var panneau = Source("PanneauResultatIr.xaml") + Source("ChiffresClesIr.xaml");
        Assert.Contains("Width=\"320\"", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.Contains("{Binding MessageEtat}", Source("ChiffresClesIr.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("{Binding MessageEtat}", Source("PanneauResultatIr.xaml"), StringComparison.Ordinal);
        foreach (var liaison in new[]
        {
            "{Binding Millesime}", "{Binding LignesCles}", "{Binding EstCalcule, Converter", "{Binding AfficheLmnp, Converter", "{Binding Lmnp.Resultat.Libelle}",
            "{Binding Lmnp.AssiettePs.Affichage}", "{Binding Lmnp.Reports}", "{Binding Lmnp.SoldePerdu}", "{Binding Lmnp.MentionReports}", "{Binding Lmnp.Alertes}", "{Binding Lmnp.Mentions}",
            "{Binding Erreurs}", "{Binding EstIncomplet, Converter", "{Binding MessageRefus}", "{Binding EstRefuse, Converter",
        })
        {
            Assert.Contains(liaison, panneau, StringComparison.Ordinal);
        }

        var experte = Source("VueModuleIr.xaml");
        Assert.Matches(@"<Grid\b(?=[^>]*DockPanel\.Dock=""Right"")(?=[^>]*Width=""320"")", experte);
        Assert.Contains("<v:PanneauResultatIr", experte, StringComparison.Ordinal);
        Assert.DoesNotContain("{Binding LignesCles}", experte, StringComparison.Ordinal);
        Assert.DoesNotContain("{Binding Erreurs}", experte, StringComparison.Ordinal);
        Assert.Contains("{Binding SectionFoyer}", experte, StringComparison.Ordinal);
        Assert.Matches(@"<v:PanneauResultatIr\b[^>]*DataContext=""\{Binding ViewModel\}""", Source("VueParcoursIr.xaml"));
        Assert.DoesNotContain("MentionLegale", panneau, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_du_parcours_defile_verticalement_sans_largeur_fixe_au_dela_de_la_zone_de_questions()
    {
        var xaml = Source("VueParcoursIr.xaml");
        Assert.Matches(@"<ScrollViewer\b(?=[^>]*VerticalScrollBarVisibility=""Auto"")(?=[^>]*HorizontalScrollBarVisibility=""Disabled"")", xaml);
        Assert.DoesNotContain("HorizontalScrollBarVisibility=\"Auto\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("HorizontalScrollBarVisibility=\"Visible\"", xaml, StringComparison.Ordinal);
        Assert.Contains("MaxWidth=\"450\"", xaml, StringComparison.Ordinal);
        foreach (Match m in Regex.Matches(xaml, @"\b(?<nom>Width|MinWidth)=""(?<valeur>\d+)"""))
        {
            Assert.True(int.Parse(m.Groups["valeur"].Value, System.Globalization.CultureInfo.InvariantCulture) <= 450, m.Value);
        }

        Assert.DoesNotContain("Sections[", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_sections_sont_dans_l_ordre_fixe_et_une_question_masquee_est_repliee()
    {
        var xaml = Source("VueParcoursIr.xaml");
        // Ordre de ParcoursIr (J29 et J30) : famille, revenus, placements, location vide, location meublée (puis son renvoi), épargne retraite, dons et dépenses, PAS.
        var ordre = new[]
        {
            "{Binding SectionFamille", "{Binding SectionRevenus", "{Binding SectionPlacements", "{Binding SectionLocationVide", "{Binding SectionLocationMeublee", "{Binding RenvoiLocationMeublee",
            "{Binding SectionEpargneRetraite", "{Binding SectionDonsDepenses", "{Binding SectionPas",
        };
        var positions = ordre.Select(o => xaml.IndexOf(o, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.Equal(positions.Count, positions.Distinct().Count());
        var pas = positions[^1];
        Assert.True(pas < xaml.IndexOf("{Binding QuestionsAcomptes", StringComparison.Ordinal));
        Assert.True(xaml.IndexOf("{Binding QuestionsAcomptes", StringComparison.Ordinal) < xaml.IndexOf("{Binding Renvois", StringComparison.Ordinal));
        Assert.True(xaml.IndexOf("{Binding Renvois", StringComparison.Ordinal) < xaml.IndexOf("{Binding ElementsLectureSeule", StringComparison.Ordinal));
        Assert.True(xaml.IndexOf("{Binding ElementsLectureSeule", StringComparison.Ordinal) < xaml.IndexOf("{Binding RechercheGlossaire.EntreesFiltrees}", StringComparison.Ordinal));
        Assert.Matches(@"Visibility=""\{Binding Visible, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.DoesNotContain("Visibility=\"Hidden\"", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding QuestionsRetenue}", xaml, StringComparison.Ordinal);
        // Chaque section du parcours est liée : le nombre de liaisons « Section… » du XAML égale celui des sections de ParcoursIr (hors section du PAS, liée par ses deux zones).
        var sectionsDuParcours = typeof(ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr).GetProperties().Where(p => p.Name.StartsWith("Section", StringComparison.Ordinal) && p.PropertyType == typeof(ImpotSource.Presentation.Parcours.SectionParcours)).Select(p => p.Name).ToList();
        Assert.Equal(8, sectionsDuParcours.Count);
        Assert.All(sectionsDuParcours, nom => Assert.Contains("{Binding " + nom + ".Titre}", xaml, StringComparison.Ordinal));
        Assert.All(sectionsDuParcours.Where(nom => nom != "SectionPas"), nom => Assert.Contains("{Binding " + nom + ".Questions}", xaml, StringComparison.Ordinal));
    }

    [Fact]
    public void Le_renvoi_de_la_location_meublee_est_replie_quand_il_est_vide_et_sans_texte_en_dur()
    {
        var xaml = Source("VueParcoursIr.xaml");
        var debut = xaml.IndexOf("<TextBlock TextWrapping=\"Wrap\" FontSize=\"13\" Margin=\"0,6,0,0\" AutomationProperties.Name=\"{Binding RenvoiLocationMeublee}\"", StringComparison.Ordinal);
        Assert.True(debut >= 0, "Renvoi de la location meublée absent.");
        var balise = xaml[debut..(xaml.IndexOf("</TextBlock>", debut, StringComparison.Ordinal))];
        Assert.Contains("TextWrapping=\"Wrap\"", balise, StringComparison.Ordinal);
        Assert.Matches(@"<DataTrigger Binding=""\{Binding RenvoiLocationMeublee\}"" Value="""">\s*<Setter Property=""Visibility"" Value=""Collapsed"" />", balise);
        Assert.Contains("AutomationProperties.Name=\"{Binding RenvoiLocationMeublee}\"", balise, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bloc_des_phrases_est_au_dessus_du_panneau_de_resultat_dans_le_parcours_seulement()
    {
        var xaml = Source("VueParcoursIr.xaml");
        var bloc = xaml.IndexOf("<StackPanel DataContext=\"{Binding Phrases}\"", StringComparison.Ordinal);
        var panneau = xaml.IndexOf("<v:PanneauResultatIr", StringComparison.Ordinal);
        Assert.True(bloc >= 0 && panneau >= 0 && bloc < panneau, "Le bloc des phrases doit précéder le panneau de résultat.");
        Assert.Matches(@"<Grid\b(?=[^>]*DockPanel\.Dock=""Right"")(?=[^>]*Width=""320"")", xaml);
        Assert.Matches(@"<v:PanneauResultatIr\b[^>]*DataContext=""\{Binding ViewModel\}""", xaml);
        Assert.Matches(@"<ScrollViewer\b(?=[^>]*VerticalScrollBarVisibility=""Auto"")(?=[^>]*HorizontalScrollBarVisibility=""Disabled"")[^>]*>\s*<StackPanel[^>]*>\s*<StackPanel DataContext=""\{Binding Phrases\}""", xaml);
        Assert.DoesNotMatch(@"<ScrollViewer\b[^>]*MaxHeight=", xaml);
        var corps = xaml[bloc..panneau];
        foreach (var liaison in new[]
        {
            "{Binding Titre}", "{Binding Phrases}", "{Binding Texte}", "{Binding ADesOrigine, Converter={StaticResource BooleenVersVisibilite}}", "{Binding TexteOrigine}", "{Binding ATrace, Converter={StaticResource BooleenVersVisibilite}}",
            "{Binding TexteTrace}", "{Binding MentionLegale}", "{Binding MentionNeConseillePas}", "{x:Static ph:ResultatEnPhrases.TitreOrigine}",
        })
        {
            Assert.Contains(liaison, corps, StringComparison.Ordinal);
        }

        // Accessibilité : le titre, chaque phrase et la zone « d'où vient ce montant » sont nommés.
        Assert.Contains("AutomationProperties.Name=\"{Binding Texte}\"", corps, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding Titre}\"", corps, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static ph:ResultatEnPhrases.TitreOrigine}\"", corps, StringComparison.Ordinal);
        Assert.Contains("xmlns:ph=\"clr-namespace:ImpotSource.Presentation.Modules.Ir.Phrases;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace((string?)typeof(ImpotSource.Presentation.Modules.Ir.Phrases.ResultatEnPhrases).GetField("TitreOrigine")!.GetRawConstantValue()));
        // Le panneau de résultat et la vue experte ne changent pas : aucune phrase, aucune mention dans leurs sources.
        foreach (var autre in new[] { "PanneauResultatIr.xaml", "VueModuleIr.xaml", "VueCadreIr.xaml" })
        {
            Assert.DoesNotContain("Phrases", Source(autre), StringComparison.Ordinal);
            Assert.DoesNotContain("MentionNeConseillePas", Source(autre), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Chaque_question_a_un_controle_nomme_une_infobulle_une_aide_et_un_bouton_d_aide_focusable()
    {
        var xaml = Source("VueParcoursIr.xaml");
        var controles = Controle.Matches(xaml).ToList();
        Assert.True(controles.Count >= 5, "Trop peu de contrôles : le contrôle ne prouve rien.");
        foreach (var c in controles)
        {
            Assert.Contains("AutomationProperties.Name=", c.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("Focusable=\"False\"", c.Value, StringComparison.Ordinal);
        }

        // J33 : la zone « Rechercher un mot » du glossaire (contrôlée par RechercheGlossaireAppTests) n'est pas la saisie d'une réponse.
        var texte = Assert.Single(controles, c => c.Groups["type"].Value == "TextBox" && !c.Value.Contains("RechercheGlossaire.Texte", StringComparison.Ordinal)).Value;
        Assert.Contains("Text=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged, ValidatesOnNotifyDataErrors=True}\"", texte, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", texte, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.HelpText=\"{Binding Aide}\"", texte, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding Infobulle}\"", texte, StringComparison.Ordinal);
        foreach (var combo in controles.Where(c => c.Groups["type"].Value == "ComboBox"))
        {
            Assert.Contains("ItemsSource=\"{Binding Options}\"", combo.Value, StringComparison.Ordinal);
            Assert.Contains("SelectedValue=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}\"", combo.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", combo.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.HelpText=\"{Binding Aide}\"", combo.Value, StringComparison.Ordinal);
        }

        // J33 : le bouton « Ouvrir un exemple » (en haut de la page, contrôlé par ExemplesAppTests) n'est pas un bouton d'aide de question.
        // J49 : le « ? » est un ToggleButton du style commun, lié à l'état du ViewModel (plus de Click ni de Content en dur).
        var aide = Assert.Single(controles, c => c.Groups["type"].Value == "ToggleButton").Value;
        Assert.Contains("Style=\"{StaticResource BoutonAideChamp}\"", aide, StringComparison.Ordinal);
        Assert.Contains("IsChecked=\"{Binding AideDepliee, Mode=TwoWay}\"", aide, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=", aide, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessibleAide}\"", aide, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding Infobulle}\"", aide, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"?\"", aide, StringComparison.Ordinal);
        Assert.Contains("{Binding AideDepliee, Converter={StaticResource BooleenVersVisibilite}}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Aide}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding CodesAffiches}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Erreur}", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void La_zone_des_acomptes_est_un_Expander_lie_en_TwoWay_a_la_zone_depliee()
    {
        var xaml = Source("VueParcoursIr.xaml");
        var expander = Assert.Single(Controle.Matches(xaml), c => c.Groups["type"].Value == "Expander" && c.Value.Contains("ZoneAcomptesDepliee", StringComparison.Ordinal)).Value;
        Assert.Contains("IsExpanded=\"{Binding ZoneAcomptesDepliee, Mode=TwoWay}\"", expander, StringComparison.Ordinal);
        Assert.Contains("Header=\"{x:Static pir:ParcoursIr.TitreZoneAcomptes}\"", expander, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_fins_de_page_sont_les_renvois_la_lecture_seule_et_le_glossaire_repliable()
    {
        var xaml = Source("VueParcoursIr.xaml");
        Assert.Contains("{x:Static pir:ParcoursIr.TitreRenvois}", xaml, StringComparison.Ordinal);
        Assert.Contains("{x:Static pir:ParcoursIr.TitreLectureSeule}", xaml, StringComparison.Ordinal);
        var glossaire = Assert.Single(Controle.Matches(xaml), c => c.Groups["type"].Value == "Expander" && c.Value.Contains("TitreGlossaire", StringComparison.Ordinal)).Value;
        Assert.Contains("Header=\"{x:Static pir:ParcoursIr.TitreGlossaire}\"", glossaire, StringComparison.Ordinal);
        Assert.DoesNotContain("IsExpanded=\"True\"", glossaire, StringComparison.Ordinal);
        foreach (var liaison in new[] { "{Binding RechercheGlossaire.EntreesFiltrees}", "{Binding Terme}", "{Binding MotSimple}", "{Binding Explication}", "{Binding Source", "{Binding Texte}" })
        {
            Assert.Contains(liaison, xaml, StringComparison.Ordinal);
        }

        foreach (var constante in new[] { "TitreRenvois", "TitreLectureSeule", "TitreGlossaire", "TitreZoneAcomptes" })
        {
            var champ = typeof(ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr).GetField(constante);
            Assert.NotNull(champ);
            Assert.False(string.IsNullOrWhiteSpace((string?)champ!.GetRawConstantValue()));
        }
    }

    [Fact]
    public void Aucun_texte_de_question_d_aide_de_renvoi_ou_de_glossaire_n_est_en_dur_dans_le_XAML()
    {
        foreach (var vue in Vues)
        {
            var xaml = Source(vue);
            foreach (Match m in Regex.Matches(xaml, @"\b(?<attr>Text|Header|Content|ToolTip)=""(?<valeur>[^""]*)"""))
            {
                var valeur = m.Groups["valeur"].Value;
                var admis = valeur.StartsWith('{') || valeur == "?" || (vue == "PanneauResultatIr.xaml" && m.Groups["attr"].Value == "Text");
                Assert.True(admis, $"{vue} : texte en dur « {valeur} »");
            }
        }

        var parcours = Source("VueParcoursIr.xaml");
        var (_, p) = (0, new ImpotSource.Presentation.Modules.Ir.Parcours.ParcoursIr(new ImpotSource.Presentation.FormulaireSaisie(2025), 2025, 10m));
        foreach (var q in p.Questions)
        {
            Assert.DoesNotContain(q.Texte, parcours, StringComparison.Ordinal);
            Assert.DoesNotContain(q.Aide, parcours, StringComparison.Ordinal);
        }

        foreach (var e in p.Glossaire.Entrees)
        {
            Assert.DoesNotContain(e.Explication, parcours, StringComparison.Ordinal);
        }

        foreach (var r in p.Renvois)
        {
            Assert.DoesNotContain(r.Theme, parcours, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Tout_bouton_des_vues_du_parcours_a_un_Click_ou_une_Command_et_chaque_gestionnaire_existe()
    {
        // J31 : le contrôle couvre aussi les vues du parcours de la taxe foncière.
        foreach (var vue in Vues.Concat(ParcoursTfAppTests.Vues))
        {
            Assert.Empty(TaxeFonciereAppTests.BoutonsFautifs(Source(vue)));
            foreach (Match m in Regex.Matches(Source(vue), @"Click=""(?<nom>\w+)"""))
            {
                Assert.Contains("void " + m.Groups["nom"].Value + "(", Source(vue + ".cs"), StringComparison.Ordinal);
            }
        }

        Assert.DoesNotContain("SurAide", Source("VueParcoursIr.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Les_dialogues_d_App_implementent_la_confirmation_d_effacement_en_francais_clair()
    {
        var source = Source("DialoguesWindows.cs");
        var debut = source.IndexOf("ConfirmerEffacementParcours(", StringComparison.Ordinal);
        Assert.True(debut >= 0);
        var methode = source[debut..];
        Assert.Contains("MessageBoxButton.YesNo", methode, StringComparison.Ordinal);
        Assert.Contains("{c.Libelle} (case {c.Code}) : ", methode, StringComparison.Ordinal);
        Assert.Contains("\\u2192", methode, StringComparison.Ordinal);
        Assert.Contains("« non »", methode, StringComparison.Ordinal);
        Assert.Contains("MessageBoxResult.No", methode, StringComparison.Ordinal);
    }
}

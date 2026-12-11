using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour le parcours par questions de la taxe foncière (J31, D50) : vue cadre avec bouton de bascule toujours visible (ouverture sur le parcours), vue du parcours (défilement vertical seul,
/// ordre fixe, gabarits par type de réponse, aucun code de case, bouton de reprise, renvoi, lecture seule, glossaire repliable), bloc des phrases avec ses mentions et ses zones repliables, aucun texte en dur, confirmation
/// d'effacement sans code. App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class ParcoursTfAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    internal static readonly string[] Vues = ["VueCadreTaxeFonciere.xaml", "VueParcoursTaxeFonciere.xaml"];

    private static readonly Regex Controle = new(@"<(?<type>TextBox|Button|ToggleButton|ComboBox|CheckBox|Expander)(?=[\s/>])(?<attrs>[^>]*)>", RegexOptions.CultureInvariant);

    private static int Position(string xaml, string morceau)
    {
        var i = xaml.IndexOf(morceau, StringComparison.Ordinal);
        Assert.True(i >= 0, "Absent du XAML : " + morceau);
        return i;
    }

    [Fact]
    public void Les_deux_vues_existent_avec_leurs_classes_et_un_code_behind_reduit()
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
    public void Le_gabarit_du_module_taxe_fonciere_mene_a_la_vue_cadre_qui_porte_la_vue_experte_existante()
    {
        var fenetre = Source("MainWindow.xaml");
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mt:ModuleTaxeFonciere\}"">\s*<v:VueCadreTaxeFonciere />", fenetre);
        Assert.DoesNotContain("VueModuleTaxeFonciere", fenetre, StringComparison.Ordinal);
        Assert.DoesNotContain("VueParcoursTaxeFonciere", fenetre, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_cadre_porte_un_bouton_de_bascule_toujours_visible_et_deux_vues_exclusives_dont_la_vue_experte_existante()
    {
        var xaml = Source("VueCadreTaxeFonciere.xaml");
        var bouton = Assert.Single(Controle.Matches(xaml), m => m.Groups["type"].Value == "Button" && m.Value.Contains("Click=\"SurBasculer\"", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{Binding LibelleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("Click=\"SurBasculer\"", bouton, StringComparison.Ordinal);
        // J49 : nom accessible sans « _ » (NomBascule), infobulle et texte d'aide au nom de la vue (InfobulleBascule).
        Assert.Contains("AutomationProperties.Name=\"{Binding NomBascule}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("AutomationProperties.Name=\"{Binding LibelleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding InfobulleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.HelpText=\"{Binding InfobulleBascule}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Visibility", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("IsEnabled", bouton, StringComparison.Ordinal);
        Assert.True(xaml.IndexOf("<Button", StringComparison.Ordinal) < xaml.IndexOf("<v:VueParcoursTaxeFonciere", StringComparison.Ordinal));
        Assert.Matches(@"<v:VueParcoursTaxeFonciere\b[^>]*Visibility=""\{Binding VueParcoursActive, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.Matches(@"<v:VueModuleTaxeFonciere\b[^>]*Visibility=""\{Binding VueExperteActive, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.DoesNotContain("Vue experte", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Parcours par questions", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_code_behind_du_cadre_appelle_les_methodes_publiques_du_module()
    {
        var source = Source("VueCadreTaxeFonciere.xaml.cs");
        Assert.Contains("void SurBasculer(", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersVueExperte()", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersParcours()", source, StringComparison.Ordinal);
        Assert.Contains("VueParcoursActive", source, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_experte_existante_ne_connait_ni_le_parcours_ni_la_bascule_ni_les_phrases()
    {
        var experte = Source("VueModuleTaxeFonciere.xaml");
        foreach (var mot in new[] { "Parcours", "Phrases", "Bascule", "VueExperteActive" })
        {
            Assert.DoesNotContain(mot, experte, StringComparison.Ordinal);
        }

        Assert.Contains("Content=\"" + ParcoursTaxeFonciere.LibelleReprise + "\"", experte, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_du_parcours_defile_verticalement_sans_largeur_fixe_au_dela_de_la_zone_de_questions()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        Assert.Matches(@"<ScrollViewer\b(?=[^>]*VerticalScrollBarVisibility=""Auto"")(?=[^>]*HorizontalScrollBarVisibility=""Disabled"")", xaml);
        Assert.DoesNotContain("HorizontalScrollBarVisibility=\"Auto\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("HorizontalScrollBarVisibility=\"Visible\"", xaml, StringComparison.Ordinal);
        Assert.Contains("MaxWidth=\"450\"", xaml, StringComparison.Ordinal);
        foreach (Match m in Regex.Matches(xaml, @"\b(?<nom>Width|MinWidth)=""(?<valeur>\d+)"""))
        {
            Assert.True(int.Parse(m.Groups["valeur"].Value, System.Globalization.CultureInfo.InvariantCulture) <= 450, m.Value);
        }

        Assert.DoesNotContain("Sections[", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Visibility=\"Hidden\"", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_sections_sont_dans_l_ordre_fixe_puis_le_renvoi_la_lecture_seule_et_le_glossaire()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        var ordre = new[]
        {
            "{Binding Parcours.SectionAvis.Titre}", "{Binding Parcours.SectionAvis.Questions}", "{Binding Parcours.MessageSansAvis}", "{Binding Parcours.SectionSituation.Titre}", "{Binding Parcours.IntroductionSituation}",
            "{Binding Parcours.AideIntroductionSituation}", "{Binding Parcours.QuestionsSituation}", "{Binding Parcours.TexteReprise}", "{x:Static ptf:ParcoursTaxeFonciere.LibelleReprise}", "{Binding MentionOrigineReprise}",
            "{Binding Parcours.QuestionsFoyerFiscal}", "{x:Static ptf:ParcoursTaxeFonciere.TitreRenvoi}", "{Binding Parcours.Renvoi}", "{x:Static ptf:ParcoursTaxeFonciere.TitreLectureSeule}", "{Binding Parcours.ElementsLectureSeule}",
            "{x:Static ptf:ParcoursTaxeFonciere.TitreGlossaire}", "{Binding Parcours.RechercheGlossaire.EntreesFiltrees}",
        };
        var positions = ordre.Select(o => Position(xaml, o)).ToList();
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.Equal(positions.Count, positions.Distinct().Count());
        // Les deux sections du parcours sont liées par leur titre et leurs questions.
        var sections = typeof(ParcoursTaxeFonciere).GetProperties().Where(p => p.Name.StartsWith("Section", StringComparison.Ordinal) && p.PropertyType == typeof(ImpotSource.Presentation.Parcours.SectionParcours)).Select(p => p.Name).ToList();
        Assert.Equal(["SectionAvis", "SectionSituation"], sections.OrderBy(s => s, StringComparer.Ordinal).ToArray());
        Assert.All(sections, nom => Assert.Contains("{Binding Parcours." + nom + ".Titre}", xaml, StringComparison.Ordinal));
        Assert.Matches(@"Visibility=""\{Binding Visible, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        // Pas de titre en plus pour l'introduction : le titre de la section est suivi directement des phrases d'introduction.
        Assert.DoesNotContain("TitreIntroduction", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_type_de_reponse_a_son_gabarit_choisi_par_un_declencheur_sur_son_indicateur()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        foreach (var cle in new[] { "ReponseTexte", "ReponseDate", "ReponseTaux", "ReponseParts", "ReponsePourcentage", "ReponseOptions" })
        {
            Assert.Matches(@"<DataTemplate x:Key=""" + cle + @"""", xaml);
        }

        foreach (var (indicateur, gabarit, valeur) in new[] { ("EstDate", "ReponseDate", "True"), ("EstTaux", "ReponseTaux", "True"), ("EstParts", "ReponseParts", "True"), ("EstPourcentage", "ReponsePourcentage", "True"), ("EstTexte", "ReponseOptions", "False") })
        {
            Assert.Matches(@"<DataTrigger Binding=""\{Binding " + indicateur + @"\}"" Value=""" + valeur + @""">\s*<Setter Property=""ContentTemplate"" Value=""\{StaticResource " + gabarit + @"\}"" />", xaml);
        }

        // Chaque gabarit de saisie tapée porte la même liaison, la même validation et les mêmes noms accessibles que le parcours de l'IR.
        // J33 : la zone « Rechercher un mot » du glossaire (contrôlée par RechercheGlossaireAppTests) n'est pas la saisie d'une réponse.
        var textes = Controle.Matches(xaml).Where(c => c.Groups["type"].Value == "TextBox" && !c.Value.Contains("RechercheGlossaire.Texte", StringComparison.Ordinal)).ToList();
        Assert.Equal(5, textes.Count);
        foreach (var t in textes)
        {
            Assert.Contains("Text=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged, ValidatesOnNotifyDataErrors=True}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.HelpText=\"{Binding Aide}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("ToolTip=\"{Binding Infobulle}\"", t.Value, StringComparison.Ordinal);
        }

        // La liste d'occupation et les oui / non : une liste lue sur Options (le choix « Sans réponse » vient de Presentation).
        var combo = Assert.Single(Controle.Matches(xaml), c => c.Groups["type"].Value == "ComboBox").Value;
        Assert.Contains("ItemsSource=\"{Binding Options}\"", combo, StringComparison.Ordinal);
        Assert.Contains("SelectedValue=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}\"", combo, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", combo, StringComparison.Ordinal);
        Assert.DoesNotContain("Sans réponse", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_code_de_case_n_est_affiche_dans_le_parcours()
    {
        foreach (var vue in Vues)
        {
            var xaml = Source(vue);
            Assert.DoesNotContain("CodesAffiches", xaml, StringComparison.Ordinal);
            Assert.DoesNotContain("(case", xaml, StringComparison.Ordinal);
            Assert.DoesNotContain("{Binding Code", xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Le_bouton_de_reprise_est_celui_du_module_avec_son_etat_son_infobulle_sa_mention_et_son_texte_d_accompagnement()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("SurReprendreDeLIr", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{x:Static ptf:ParcoursTaxeFonciere.LibelleReprise}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static ptf:ParcoursTaxeFonciere.LibelleReprise}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutReprendreDeLIr}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding InfobulleReprise}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTipService.ShowOnDisabled=\"True\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ReprendreDeLIr()", Source("VueParcoursTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("BasculerAideIntroduction", Source("VueParcoursTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void L_introduction_a_son_aide_repliable_par_un_bouton_point_d_interrogation_nomme()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        // J49 : ToggleButton du style commun lié à l'état du parcours (plus de Click ni de Content en dur).
        var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "ToggleButton" && c.Value.Contains("AideIntroductionDepliee", StringComparison.Ordinal)).Value;
        Assert.Contains("Style=\"{StaticResource BoutonAideChamp}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsChecked=\"{Binding Parcours.AideIntroductionDepliee, Mode=TwoWay}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"?\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("SurAideIntroduction", xaml, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding Parcours.NomAccessibleAideIntroduction}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("{Binding Parcours.AideIntroductionDepliee, Converter={StaticResource BooleenVersVisibilite}}", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Focusable=\"False\"", bouton, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bloc_des_phrases_est_dans_la_colonne_de_droite_avec_ses_mentions_et_ses_zones_repliables_nommees()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        var bloc = Position(xaml, "<StackPanel DataContext=\"{Binding Phrases}\"");
        Assert.Matches(@"<Grid\b(?=[^>]*DockPanel\.Dock=""Right"")(?=[^>]*Width=""320"")", xaml);
        Assert.Matches(@"<ScrollViewer\b(?=[^>]*VerticalScrollBarVisibility=""Auto"")(?=[^>]*HorizontalScrollBarVisibility=""Disabled"")[^>]*>\s*<StackPanel DataContext=""\{Binding Phrases\}""", xaml);
        var corps = xaml[bloc..];
        foreach (var liaison in new[]
        {
            "{Binding Titre}", "{Binding Phrases}", "{Binding Texte}", "{Binding ADesOrigine, Converter={StaticResource BooleenVersVisibilite}}", "{Binding TexteOrigine}", "{Binding ATrace, Converter={StaticResource BooleenVersVisibilite}}",
            "{Binding TexteTrace}", "{Binding MentionLegale}", "{Binding MentionNeConseillePas}", "{Binding MentionHorsPerimetre}", "{x:Static pht:ResultatEnPhrasesTaxeFonciere.TitreOrigine}",
        })
        {
            Assert.Contains(liaison, corps, StringComparison.Ordinal);
        }

        // Accessibilité : le titre, chaque phrase, chaque mention et la zone « d'où vient ce montant » sont nommés.
        foreach (var nom in new[] { "{Binding Titre}", "{Binding Texte}", "{Binding MentionLegale}", "{Binding MentionNeConseillePas}", "{Binding MentionHorsPerimetre}", "{x:Static pht:ResultatEnPhrasesTaxeFonciere.TitreOrigine}" })
        {
            Assert.Contains("AutomationProperties.Name=\"" + nom + "\"", corps, StringComparison.Ordinal);
        }

        Assert.Contains("xmlns:pht=\"clr-namespace:ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.Contains("xmlns:ptf=\"clr-namespace:ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace((string?)typeof(ResultatEnPhrasesTaxeFonciere).GetField("TitreOrigine")!.GetRawConstantValue()));
        // Le cadre ne porte ni phrase ni mention ; la vue experte ne porte aucune phrase (sa mention « ne conseille pas » est celle du module, inchangée).
        Assert.DoesNotContain("Phrases", Source("VueCadreTaxeFonciere.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("MentionNeConseillePas", Source("VueCadreTaxeFonciere.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("Phrases", Source("VueModuleTaxeFonciere.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Titres_renvoi_lecture_seule_glossaire_et_zones_repliables_sont_nommes_pour_les_lecteurs_d_ecran()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        foreach (var titre in new[] { "{Binding Parcours.SectionAvis.Titre}", "{Binding Parcours.SectionSituation.Titre}", "{x:Static ptf:ParcoursTaxeFonciere.TitreRenvoi}", "{x:Static ptf:ParcoursTaxeFonciere.TitreLectureSeule}" })
        {
            Assert.Matches(@"<TextBlock Text=""" + Regex.Escape(titre) + @"""[^>]*AutomationProperties\.Name=""" + Regex.Escape(titre) + @"""", xaml);
        }

        var glossaire = Assert.Single(Controle.Matches(xaml), c => c.Groups["type"].Value == "Expander" && c.Value.Contains("TitreGlossaire", StringComparison.Ordinal)).Value;
        Assert.Contains("Header=\"{x:Static ptf:ParcoursTaxeFonciere.TitreGlossaire}\"", glossaire, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static ptf:ParcoursTaxeFonciere.TitreGlossaire}\"", glossaire, StringComparison.Ordinal);
        Assert.DoesNotContain("IsExpanded=\"True\"", glossaire, StringComparison.Ordinal);
        foreach (var liaison in new[] { "{Binding Terme}", "{Binding MotSimple}", "{Binding Explication}", "{Binding SourceAffichee}" })
        {
            Assert.Contains(liaison, xaml, StringComparison.Ordinal);
        }

        foreach (var constante in new[] { "TitreRenvoi", "TitreLectureSeule", "TitreGlossaire", "LibelleReprise", "LibelleSansReponse" })
        {
            Assert.False(string.IsNullOrWhiteSpace((string?)typeof(ParcoursTaxeFonciere).GetField(constante)!.GetRawConstantValue()), constante);
        }
    }

    [Fact]
    public void Les_liaisons_du_parcours_existent_sur_les_types_du_parcours_de_la_taxe_fonciere_jusqu_au_deuxieme_niveau()
    {
        var types = new[]
        {
            typeof(ModuleTaxeFonciere), typeof(ParcoursTaxeFonciere), typeof(ImpotSource.Presentation.Parcours.ParcoursBase), typeof(ImpotSource.Presentation.Parcours.SectionParcours), typeof(ImpotSource.Presentation.Parcours.Question),
            typeof(ImpotSource.Presentation.OptionChoix), typeof(ImpotSource.Presentation.Parcours.ElementLectureSeule), typeof(ImpotSource.Presentation.Parcours.Glossaire), typeof(ImpotSource.Presentation.Parcours.EntreeGlossaire),
            typeof(BlocPhrasesTaxeFonciere), typeof(PhraseTaxeFonciere),
        };
        var connus = types.SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var vues = Vues.Select(v => (v, Source(v))).ToList();
        var liaisons = LiaisonsXamlTests.ContenusLiaisons(vues);
        Assert.True(liaisons.Count >= 40, "Moins de 40 liaisons : le contrôle ne prouve rien.");
        var inconnues = liaisons.Select(l => l.Nom).Distinct(StringComparer.Ordinal).Where(n => !connus.Contains(n)).ToList();
        Assert.True(inconnues.Count == 0, "Liaisons inconnues du parcours : " + string.Join(", ", inconnues));
        Assert.DoesNotContain("SectionFoyer", connus);
        // Deuxième niveau des chemins « Parcours.xxx » et « Phrases » : propriétés du parcours.
        var duParcours = typeof(ParcoursTaxeFonciere).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(Source("VueParcoursTaxeFonciere.xaml"), @"\{Binding Parcours\.(?<nom>\w+)"))
        {
            Assert.Contains(m.Groups["nom"].Value, duParcours);
        }

        var duBloc = typeof(BlocPhrasesTaxeFonciere).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var duPhrase = typeof(PhraseTaxeFonciere).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var nom in new[] { "Titre", "Phrases", "MentionLegale", "MentionNeConseillePas", "MentionHorsPerimetre" })
        {
            Assert.Contains(nom, duBloc);
        }

        foreach (var nom in new[] { "Texte", "ADesOrigine", "TexteOrigine", "ATrace", "TexteTrace" })
        {
            Assert.Contains(nom, duPhrase);
        }

        Assert.Empty(LiaisonsXamlTests.Violations(vues));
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
                Assert.True(valeur.StartsWith('{') || valeur == "?", $"{vue} : texte en dur « {valeur} »");
            }
        }

        var parcours = Source("VueParcoursTaxeFonciere.xaml");
        var module = new ModuleTaxeFonciere();
        var p = module.Parcours;
        foreach (var q in p.Questions)
        {
            Assert.DoesNotContain(q.Texte, parcours, StringComparison.Ordinal);
            Assert.DoesNotContain(q.Aide, parcours, StringComparison.Ordinal);
        }

        foreach (var texte in p.IntroductionSituation.Concat([p.AideIntroductionSituation, p.TexteReprise, p.Renvoi, p.MessageSansAvis]).Where(t => t.Length > 0))
        {
            Assert.DoesNotContain(texte, parcours, StringComparison.Ordinal);
        }

        foreach (var e in p.Glossaire.Entrees)
        {
            Assert.DoesNotContain(e.Explication, parcours, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Tout_bouton_des_vues_du_parcours_a_un_Click_ou_une_Command_et_chaque_gestionnaire_existe()
    {
        foreach (var vue in Vues)
        {
            Assert.Empty(TaxeFonciereAppTests.BoutonsFautifs(Source(vue)));
            foreach (Match m in Regex.Matches(Source(vue), @"Click=""(?<nom>\w+)"""))
            {
                Assert.Contains("void " + m.Groups["nom"].Value + "(", Source(vue + ".cs"), StringComparison.Ordinal);
            }
        }

        Assert.DoesNotContain("SurAide", Source("VueParcoursTaxeFonciere.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_controle_de_saisie_a_un_nom_accessible_et_aucun_n_est_exclu_du_clavier()
    {
        var xaml = Source("VueParcoursTaxeFonciere.xaml");
        var controles = Controle.Matches(xaml).ToList();
        Assert.True(controles.Count >= 8, "Trop peu de contrôles : le contrôle ne prouve rien.");
        foreach (var c in controles)
        {
            Assert.Contains("AutomationProperties.Name=", c.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("Focusable=\"False\"", c.Value, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_confirmation_d_effacement_des_dialogues_n_affiche_aucun_code_quand_il_est_vide()
    {
        var source = Source("DialoguesWindows.cs");
        var debut = source.IndexOf("ConfirmerEffacementParcours(", StringComparison.Ordinal);
        Assert.True(debut >= 0);
        var methode = source[debut..];
        Assert.Contains("c.Code.Length == 0", methode, StringComparison.Ordinal);
        Assert.Contains("{c.Libelle} (case {c.Code}) : ", methode, StringComparison.Ordinal);
    }

    [Fact]
    public void La_formule_d_effacement_de_T5_est_dans_le_resume_du_parcours_et_dans_decisions()
    {
        var formule = "jamais effacé par une question, sauf par la réponse « non » à T5, qui efface après confirmation toutes les cases de la taxe d'enlèvement des ordures ménagères";
        var racine = SourcesAppTests.RacineDuDepot();
        var resume = File.ReadAllText(Path.Combine(racine, "src", "ImpotSource.Presentation", "Modules", "TaxeFonciere", "Parcours", "ParcoursTaxeFonciere.cs"));
        // Le résumé XML s'écrit sur plusieurs lignes : les marques de commentaire sont retirées avant la comparaison.
        var aplati = string.Join(' ', resume.Split('\n', StringSplitOptions.TrimEntries).Select(l => l.TrimStart('/', ' ')));
        Assert.Contains(formule, aplati, StringComparison.Ordinal);
        var decisions = File.ReadAllText(Path.Combine(racine, "docs", "decisions.md"));
        Assert.Contains(formule, decisions.Replace("\n", " ", StringComparison.Ordinal), StringComparison.Ordinal);
    }
}

using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Modules.Lmnp.Phrases;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour le parcours par questions de la location meublée (J32, passe B, D50) : vue cadre avec bouton de bascule toujours visible (ouverture sur le parcours), vue du parcours (défilement vertical seul, ordre fixe des
/// sections, parties par colonne, sélecteur de logement, groupes répétables, zone « Je n'ai pas la durée », bouton de reprise, renvoi, lecture seule, glossaire repliable), bloc des phrases, aucun texte en dur, vue experte inchangée, et chaque
/// libellé d'écran cité entre guillemets par une aide existe à l'écran. App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class ParcoursLmnpAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    internal static readonly string[] Vues = ["VueCadreLmnp.xaml", "VueParcoursLmnp.xaml"];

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
    public void Le_gabarit_du_module_LMNP_mene_a_la_vue_cadre_qui_porte_la_vue_experte_existante()
    {
        var fenetre = Source("MainWindow.xaml");
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type ml:ModuleLmnp\}"">\s*<v:VueCadreLmnp />", fenetre);
        Assert.DoesNotContain("VueModuleLmnp", fenetre, StringComparison.Ordinal);
        Assert.DoesNotContain("VueParcoursLmnp", fenetre, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_cadre_porte_un_bouton_de_bascule_toujours_visible_et_deux_vues_exclusives_dont_la_vue_experte_existante()
    {
        var xaml = Source("VueCadreLmnp.xaml");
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
        Assert.True(xaml.IndexOf("<Button", StringComparison.Ordinal) < xaml.IndexOf("<v:VueParcoursLmnp", StringComparison.Ordinal));
        Assert.Matches(@"<v:VueParcoursLmnp\b[^>]*Visibility=""\{Binding VueParcoursActive, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.Matches(@"<v:VueModuleLmnp\b[^>]*Visibility=""\{Binding VueExperteActive, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
        Assert.DoesNotContain("Vue experte", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Parcours par questions", xaml, StringComparison.Ordinal);
        var source = Source("VueCadreLmnp.xaml.cs");
        Assert.Contains("void SurBasculer(", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersVueExperte()", source, StringComparison.Ordinal);
        Assert.Contains("BasculerVersParcours()", source, StringComparison.Ordinal);
        Assert.Contains("VueParcoursActive", source, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_experte_existante_ne_connait_ni_le_parcours_ni_la_bascule_ni_les_phrases()
    {
        var experte = Source("VueModuleLmnp.xaml");
        foreach (var mot in new[] { "Parcours.", "Phrases", "Bascule", "VueExperteActive", "VueParcoursActive" })
        {
            Assert.DoesNotContain(mot, experte, StringComparison.Ordinal);
        }

        Assert.Contains("ReprendreDansIr", Source("VueModuleLmnp.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_du_parcours_defile_verticalement_sans_largeur_fixe_au_dela_de_la_zone_de_questions()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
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
    public void Les_sections_sont_dans_l_ordre_fixe_puis_la_reprise_le_renvoi_la_lecture_seule_et_le_glossaire()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var ordre = new[]
        {
            "{Binding Parcours.Introduction}", "{Binding Parcours.AideIntroduction}",
            "{Binding Parcours.SectionRegimes.Titre}", "{Binding Parcours.PartiesRegimes}",
            "{Binding Parcours.SectionMicro.Titre}", "{Binding Parcours.PartiesMicro}",
            "{Binding Parcours.SectionReelCalcule.Titre}", "{Binding Parcours.PartiesReelCalcule}",
            "{Binding Parcours.TitreSelecteur}", "{Binding Parcours.LibelleSelecteur}", "{Binding Parcours.Logements}", "{Binding Parcours.LibelleAjouterLogement}", "{Binding Parcours.LibelleSupprimerLogement}", "{Binding Parcours.MessageSansLogement}",
            "{Binding Parcours.SectionLocation.Titre}", "{Binding Parcours.SectionLocation.Questions}",
            "{Binding Parcours.SectionCharges.Titre}", "{Binding Parcours.SectionCharges.Questions}", "{Binding Parcours.AutresCharges}",
            "{Binding Parcours.SectionBien.Titre}", "{x:Static pl:ParcoursLmnp.MentionPourTousLesLogements}", "{Binding Parcours.SectionBien.Questions}",
            "{Binding Parcours.SectionFrais.Titre}", "{Binding Parcours.PartiesFrais}",
            "{Binding Parcours.SectionCasParticuliers.Titre}", "{Binding Parcours.QuestionsCasAvant}", "{Binding Parcours.QuestionsCasLogement}", "{Binding Parcours.Differes}", "{Binding Parcours.QuestionsCasApres}",
            "{Binding Parcours.TexteReprise}", "{x:Static pl:ParcoursLmnp.LibelleReprise}", "{Binding SegmentsMessageReprise.Segments[0], Mode=OneWay}",
            "{x:Static pl:ParcoursLmnp.TitreRenvoi}", "{Binding Parcours.Renvoi}", "{x:Static pl:ParcoursLmnp.TitreLectureSeule}", "{Binding Parcours.ElementsLectureSeule}",
            "{x:Static pl:ParcoursLmnp.TitreGlossaire}", "{Binding Parcours.RechercheGlossaire.EntreesFiltrees}",
        };
        var positions = ordre.Select(o => Position(xaml, o)).ToList();
        Assert.Equal(positions.OrderBy(p => p).ToList(), positions);
        Assert.Equal(positions.Count, positions.Distinct().Count());
        // Les huit sections du parcours ont chacune leur propriété et leur titre lié.
        var sections = typeof(ParcoursLmnp).GetProperties().Where(p => p.Name.StartsWith("Section", StringComparison.Ordinal) && p.PropertyType == typeof(ImpotSource.Presentation.Parcours.SectionParcours)).Select(p => p.Name).ToList();
        Assert.Equal(Enum.GetNames<IdSectionLmnp>().Select(n => "Section" + n).OrderBy(n => n, StringComparer.Ordinal).ToArray(), sections.OrderBy(n => n, StringComparer.Ordinal).ToArray());
        Assert.All(sections, nom => Assert.Contains("{Binding Parcours." + nom + ".Titre}", xaml, StringComparison.Ordinal));
        Assert.Matches(@"Visibility=""\{Binding Visible, Converter=\{StaticResource BooleenVersVisibilite\}\}""", xaml);
    }

    [Fact]
    public void Les_parties_par_colonne_ont_leur_titre_lie_et_les_sections_vides_sont_repliees()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        Assert.Contains("{Binding Titre}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Questions}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding GroupeVisible, Converter={StaticResource BooleenVersVisibilite}}", xaml, StringComparison.Ordinal);
        foreach (var propriete in new[] { "MicroVisible", "ReelCalculeVisible", "FraisVisible", "CasParticuliersVisible", "SelecteurVisible", "AutresChargesVisible", "DifferesVisible" })
        {
            Assert.Contains("{Binding Parcours." + propriete + ", Converter={StaticResource BooleenVersVisibilite}}", xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Le_selecteur_de_logement_a_sa_liste_ses_deux_boutons_et_sa_confirmation_par_les_dialogues()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var combo = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "ComboBox" && c.Value.Contains("SurLogementChoisi", StringComparison.Ordinal)).Value;
        Assert.Contains("ItemsSource=\"{Binding Parcours.Logements}\"", combo, StringComparison.Ordinal);
        Assert.Contains("DisplayMemberPath=\"Libelle\"", combo, StringComparison.Ordinal);
        Assert.Contains("SelectedIndex=\"{Binding Parcours.IndexLogementAffiche, Mode=OneWay}\"", combo, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding Parcours.LibelleSelecteur}\"", combo, StringComparison.Ordinal);
        var code = Source("VueParcoursLmnp.xaml.cs");
        Assert.Contains("AfficherLogement(", code, StringComparison.Ordinal);
        Assert.Contains("AjouterLogement()", code, StringComparison.Ordinal);
        Assert.Contains("SupprimerLogementAffiche()", code, StringComparison.Ordinal);
        foreach (var nom in new[] { "{Binding Parcours.LibelleAjouterLogement}", "{Binding Parcours.LibelleSupprimerLogement}" })
        {
            var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("Content=\"" + nom + "\"", StringComparison.Ordinal)).Value;
            Assert.Contains("AutomationProperties.Name=\"" + nom + "\"", bouton, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void La_confirmation_de_suppression_d_un_logement_est_une_methode_des_dialogues_branchee_dans_DialoguesWindows()
    {
        var methode = typeof(ImpotSource.Presentation.Enregistrement.IDialogues).GetMethod("ConfirmerSuppressionLogement");
        Assert.NotNull(methode);
        Assert.Equal([typeof(string)], methode!.GetParameters().Select(p => p.ParameterType).ToArray());
        Assert.Equal(typeof(bool), methode.ReturnType);
        var source = Source("DialoguesWindows.cs");
        var debut = source.IndexOf("ConfirmerSuppressionLogement(", StringComparison.Ordinal);
        Assert.True(debut >= 0);
        var corps = source[debut..];
        Assert.DoesNotContain("NotImplementedException", corps[..Math.Min(corps.Length, 400)], StringComparison.Ordinal);
        Assert.Contains("MessageBoxButton.YesNo", corps[..Math.Min(corps.Length, 600)], StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_type_de_reponse_a_son_gabarit_choisi_par_un_declencheur_sans_gabarit_en_valeur_locale()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        foreach (var cle in new[] { "ReponseTexte", "ReponseDate", "ReponseOptions", "QuestionGabarit", "GroupeGabarit", "PartieGabarit" })
        {
            Assert.Matches(@"<DataTemplate x:Key=""" + cle + @"""", xaml);
        }

        Assert.Matches(@"<DataTrigger Binding=""\{Binding EstTexte\}"" Value=""False"">\s*<Setter Property=""ContentTemplate"" Value=""\{StaticResource ReponseOptions\}"" />", xaml);
        Assert.Matches(@"<DataTrigger Binding=""\{Binding EstDate\}"" Value=""True"">\s*<Setter Property=""ContentTemplate"" Value=""\{StaticResource ReponseDate\}"" />", xaml);
        var textes = Controle.Matches(xaml).Where(c => c.Groups["type"].Value == "TextBox").ToList();
        Assert.True(textes.Count >= 2);
        foreach (var t in textes.Where(t => t.Value.Contains("{Binding Reponse", StringComparison.Ordinal)))
        {
            Assert.Contains("Text=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged, ValidatesOnNotifyDataErrors=True}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("AutomationProperties.HelpText=\"{Binding Aide}\"", t.Value, StringComparison.Ordinal);
            Assert.Contains("IsEnabled=\"{Binding EstModifiable}\"", t.Value, StringComparison.Ordinal);
        }

        var combo = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "ComboBox" && c.Value.Contains("ItemsSource=\"{Binding Options}\"", StringComparison.Ordinal)).Value;
        Assert.Contains("SelectedValue=\"{Binding Reponse, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}\"", combo, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding EstModifiable}\"", combo, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding NomAccessible}\"", combo, StringComparison.Ordinal);
        Assert.DoesNotContain("Sans réponse", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_codes_de_case_s_affichent_en_petit_apres_la_question()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        Assert.Matches(@"<TextBlock\b[^>]*Text=""\{Binding CodesAffiches\}""[^>]*FontSize=""12""", xaml);
        Assert.DoesNotContain("{Binding Code}", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_groupes_repetables_ont_leurs_boutons_ajouter_et_retirer_lies_aux_libelles_du_groupe()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var ajouter = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("Content=\"{Binding LibelleAjouter}\"", StringComparison.Ordinal)).Value;
        Assert.Contains("Click=\"SurAjouterLigne\"", ajouter, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding LibelleAjouter}\"", ajouter, StringComparison.Ordinal);
        var code = Source("VueParcoursLmnp.xaml.cs");
        Assert.Contains("void SurAjouterLigne(", code, StringComparison.Ordinal);
        Assert.Contains("Ajouter()", code, StringComparison.Ordinal);
        Assert.Contains("void SurRetirerLigne(", code, StringComparison.Ordinal);
        Assert.Contains("Retirer()", code, StringComparison.Ordinal);
        Assert.Contains("{Binding Lignes}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Groupe}", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void J55_dans_le_parcours_le_message_la_marque_et_le_bouton_sont_hors_du_repli_Je_n_ai_pas_la_duree()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var gabarit = xaml.Substring(xaml.IndexOf("<DataTemplate DataType=\"{x:Type ml:DeductionDuree}\">", StringComparison.Ordinal));
        gabarit = gabarit.Substring(0, gabarit.IndexOf("</DataTemplate>", StringComparison.Ordinal));
        var debut = gabarit.IndexOf("<Expander", StringComparison.Ordinal);
        var fin = gabarit.IndexOf("</Expander>", debut, StringComparison.Ordinal);
        var repli = gabarit.Substring(debut, fin - debut);
        var hors = gabarit.Remove(debut, fin - debut);

        Assert.DoesNotContain("SurUtiliserDuree", repli, StringComparison.Ordinal);
        Assert.DoesNotContain("{Binding Message}", repli, StringComparison.Ordinal);
        Assert.Contains("{Binding Consignes}", repli, StringComparison.Ordinal);
        Assert.Contains("Visibility=\"{Binding AfficherHorsZone,", hors, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding LibelleAVerifier}\"", hors, StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding Message}\"", hors, StringComparison.Ordinal);
        var bouton = Controle.Matches(hors).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("SurUtiliserDuree", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{x:Static ml:DeductionDuree.TexteUtiliser}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTipService.ShowOnDisabled=\"True\"", bouton, StringComparison.Ordinal);
        Assert.True(hors.IndexOf("Visibility=\"{Binding AfficherHorsZone,", StringComparison.Ordinal) < hors.IndexOf("Text=\"{Binding Message}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void La_zone_je_n_ai_pas_la_duree_est_un_complement_de_la_question_avec_son_bouton_et_ses_champs_nommes()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type ml:DeductionDuree\}"">", xaml);
        Assert.Contains("Content=\"{Binding Complement}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"{Binding Titre}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("IsExpanded=\"{Binding Ouverte, Mode=TwoWay}\"", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Consignes}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Message}", xaml, StringComparison.Ordinal);
        var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("SurUtiliserDuree", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{x:Static ml:DeductionDuree.TexteUtiliser}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutUtiliser}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static ml:DeductionDuree.TexteUtiliser}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("Utiliser()", Source("VueParcoursLmnp.xaml.cs"), StringComparison.Ordinal);
        foreach (var champ in new[] { "Dotation", "CumulPremiereAnnee", "CumulAnneeSuivante" })
        {
            Assert.Contains("{Binding " + champ + ".Texte", xaml, StringComparison.Ordinal);
            Assert.Contains("{Binding " + champ + ".Libelle}", xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Le_bouton_de_reprise_est_celui_du_module_avec_son_etat_son_message_et_son_texte_d_accompagnement()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "Button" && c.Value.Contains("SurReprendreDansIr", StringComparison.Ordinal)).Value;
        Assert.Contains("Content=\"{x:Static pl:ParcoursLmnp.LibelleReprise}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static pl:ParcoursLmnp.LibelleReprise}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsEnabled=\"{Binding PeutReprendreDansIr}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ReprendreDansIr()", Source("VueParcoursLmnp.xaml.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("BasculerAideIntroduction", Source("VueParcoursLmnp.xaml.cs"), StringComparison.Ordinal);
        Assert.DoesNotContain("ReprendreDeLIr", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("ReprendreDeLaTaxe", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void L_introduction_a_son_aide_repliable_par_un_bouton_point_d_interrogation_nomme()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        // J49 : ToggleButton du style commun lié à l'état du parcours (plus de Click ni de Content en dur).
        var bouton = Controle.Matches(xaml).Single(c => c.Groups["type"].Value == "ToggleButton" && c.Value.Contains("AideIntroductionDepliee", StringComparison.Ordinal)).Value;
        Assert.Contains("Style=\"{StaticResource BoutonAideChamp}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("IsChecked=\"{Binding Parcours.AideIntroductionDepliee, Mode=TwoWay}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Content=\"?\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("SurAideIntroduction", xaml, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding Parcours.NomAccessibleAideIntroduction}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("{Binding Parcours.AideIntroductionDepliee, Converter={StaticResource BooleenVersVisibilite}}", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bloc_des_phrases_est_dans_la_colonne_de_droite_avec_ses_mentions_et_ses_zones_repliables_nommees()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var bloc = Position(xaml, "<StackPanel DataContext=\"{Binding Phrases}\"");
        Assert.Matches(@"<Grid\b(?=[^>]*DockPanel\.Dock=""Right"")(?=[^>]*Width=""320"")", xaml);
        Assert.Matches(@"<ScrollViewer\b(?=[^>]*VerticalScrollBarVisibility=""Auto"")(?=[^>]*HorizontalScrollBarVisibility=""Disabled"")[^>]*>\s*<StackPanel DataContext=""\{Binding Phrases\}""", xaml);
        var corps = xaml[bloc..];
        foreach (var liaison in new[] { "{Binding Titre}", "{Binding Phrases}", "{Binding Texte}", "{Binding ADesOrigine, Converter={StaticResource BooleenVersVisibilite}}", "{Binding TexteOrigine}", "{Binding TexteTrace}", "{Binding MentionLegale}", "{Binding MentionNeConseillePas}", "{x:Static pf:ResultatEnPhrasesLmnp.TitreOrigine}" })
        {
            Assert.Contains(liaison, corps, StringComparison.Ordinal);
        }

        foreach (var nom in new[] { "{Binding Titre}", "{Binding Texte}", "{Binding MentionLegale}", "{Binding MentionNeConseillePas}", "{x:Static pf:ResultatEnPhrasesLmnp.TitreOrigine}" })
        {
            Assert.Contains("AutomationProperties.Name=\"" + nom + "\"", corps, StringComparison.Ordinal);
        }

        Assert.False(string.IsNullOrWhiteSpace((string?)typeof(ResultatEnPhrasesLmnp).GetField("TitreOrigine")!.GetRawConstantValue()));
        Assert.DoesNotContain("Phrases", Source("VueCadreLmnp.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Titres_renvoi_lecture_seule_glossaire_et_parties_sont_nommes_pour_les_lecteurs_d_ecran()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        foreach (var titre in new[] { "{Binding Parcours.SectionRegimes.Titre}", "{Binding Parcours.SectionMicro.Titre}", "{Binding Parcours.SectionLocation.Titre}", "{Binding Parcours.SectionCasParticuliers.Titre}", "{x:Static pl:ParcoursLmnp.TitreRenvoi}", "{x:Static pl:ParcoursLmnp.TitreLectureSeule}", "{Binding Parcours.TitreSelecteur}", "{Binding Titre}" })
        {
            Assert.Matches(@"<TextBlock Text=""" + Regex.Escape(titre) + @"""[^>]*AutomationProperties\.Name=""" + Regex.Escape(titre) + @"""", xaml);
        }

        var glossaire = Assert.Single(Controle.Matches(xaml), c => c.Groups["type"].Value == "Expander" && c.Value.Contains("TitreGlossaire", StringComparison.Ordinal)).Value;
        Assert.Contains("Header=\"{x:Static pl:ParcoursLmnp.TitreGlossaire}\"", glossaire, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static pl:ParcoursLmnp.TitreGlossaire}\"", glossaire, StringComparison.Ordinal);
        Assert.DoesNotContain("IsExpanded=\"True\"", glossaire, StringComparison.Ordinal);
        foreach (var constante in new[] { "TitreRenvoi", "TitreLectureSeule", "TitreGlossaire", "LibelleReprise", "LibelleSansReponse", "MentionPourTousLesLogements" })
        {
            Assert.False(string.IsNullOrWhiteSpace((string?)typeof(ParcoursLmnp).GetField(constante)!.GetRawConstantValue()), constante);
        }
    }

    [Fact]
    public void Aucun_texte_de_question_d_aide_de_renvoi_ou_de_glossaire_n_est_en_dur_dans_le_XAML()
    {
        foreach (var vue in Vues)
        {
            foreach (Match m in Regex.Matches(Source(vue), @"\b(?<attr>Text|Header|Content|ToolTip)=""(?<valeur>[^""]*)"""))
            {
                var valeur = m.Groups["valeur"].Value;
                Assert.True(valeur.StartsWith('{') || valeur == "?", $"{vue} : texte en dur « {valeur} »");
            }
        }

        var parcours = Source("VueParcoursLmnp.xaml");
        var p = new ModuleLmnp().Parcours ?? new ParcoursLmnp(new ModuleLmnp(), new ImpotSource.Presentation.FormulaireSaisie(2025));
        foreach (var q in p.Questions)
        {
            Assert.DoesNotContain(q.Texte, parcours, StringComparison.Ordinal);
            Assert.DoesNotContain(q.Aide, parcours, StringComparison.Ordinal);
        }

        foreach (var texte in new[] { p.Introduction, p.AideIntroduction, p.TexteReprise, p.Renvoi, p.TitreSelecteur, p.LibelleSelecteur })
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
            foreach (Match m in Regex.Matches(Source(vue), @"(?:Click|SelectionChanged)=""(?<nom>\w+)"""))
            {
                Assert.Contains("void " + m.Groups["nom"].Value + "(", Source(vue + ".cs"), StringComparison.Ordinal);
            }
        }

        Assert.DoesNotContain("SurAide", Source("VueParcoursLmnp.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Chaque_controle_de_saisie_a_un_nom_accessible_et_aucun_n_est_exclu_du_clavier()
    {
        var xaml = Source("VueParcoursLmnp.xaml");
        var controles = Controle.Matches(xaml).ToList();
        Assert.True(controles.Count >= 10, "Trop peu de contrôles : le contrôle ne prouve rien.");
        foreach (var c in controles)
        {
            Assert.Contains("AutomationProperties.Name=", c.Value, StringComparison.Ordinal);
            Assert.DoesNotContain("Focusable=\"False\"", c.Value, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Les_liaisons_du_parcours_existent_sur_les_types_du_parcours_de_la_location_meublee_jusqu_au_deuxieme_niveau()
    {
        var types = new[]
        {
            typeof(ModuleLmnp), typeof(ParcoursLmnp), typeof(PartieLmnp), typeof(LogementProposeLmnp), typeof(ImpotSource.Presentation.Parcours.ParcoursBase), typeof(ImpotSource.Presentation.Parcours.SectionParcours),
            typeof(ImpotSource.Presentation.Parcours.Question), typeof(ImpotSource.Presentation.OptionChoix), typeof(ImpotSource.Presentation.Parcours.ElementLectureSeule), typeof(ImpotSource.Presentation.Parcours.Glossaire),
            typeof(ImpotSource.Presentation.Parcours.EntreeGlossaire), typeof(ImpotSource.Presentation.Parcours.GroupeRepetable), typeof(ImpotSource.Presentation.Parcours.LigneGroupe), typeof(DeductionDuree), typeof(ChampLmnp),
            typeof(BlocPhrasesLmnp), typeof(PhraseLmnp),
        };
        var connus = types.SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var vues = Vues.Select(v => (v, Source(v))).ToList();
        var liaisons = LiaisonsXamlTests.ContenusLiaisons(vues);
        Assert.True(liaisons.Count >= 60, "Moins de 60 liaisons : le contrôle ne prouve rien.");
        var inconnues = liaisons.Select(l => l.Nom).Distinct(StringComparer.Ordinal).Where(n => !connus.Contains(n)).ToList();
        Assert.True(inconnues.Count == 0, "Liaisons inconnues du parcours : " + string.Join(", ", inconnues));
        var duParcours = typeof(ParcoursLmnp).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(Source("VueParcoursLmnp.xaml"), @"\{Binding Parcours\.(?<nom>\w+)"))
        {
            Assert.Contains(m.Groups["nom"].Value, duParcours);
        }

        Assert.Empty(LiaisonsXamlTests.Violations(vues));
    }

    // --- Libellés d'écran cités par les aides -----------------------------------------------------------------------------------------------------------

    /// <summary>Fragments entre guillemets des aides qui sont des exemples de saisie ou des réponses, et non des libellés d'écran : exceptions nommées.</summary>
    private static readonly string[] ExemplesEtReponses = ["Frais de dossier du prêt", "Honoraires juridiques", "Studio du centre", "oui", "non"];

    /// <summary>Libellés cités entre guillemets par les aides qui ne figurent dans aucun texte d'écran (hors exemples et réponses).</summary>
    internal static IReadOnlyList<string> LibellesAbsents(IEnumerable<string> aides, IEnumerable<string> ecran, string sourcesOnglets)
    {
        var ecranListe = ecran.ToList();
        return [.. aides.SelectMany(a => Regex.Matches(a, "« (?<texte>[^»]+?) »").Select(m => m.Groups["texte"].Value)).Where(t => !ExemplesEtReponses.Contains(t)).Distinct(StringComparer.Ordinal)
            .Where(c => !ecranListe.Any(e => e.Contains(c, StringComparison.OrdinalIgnoreCase)) && !sourcesOnglets.Contains(c, StringComparison.Ordinal))];
    }

    [Fact]
    public void Tout_libelle_d_ecran_cite_entre_guillemets_par_une_aide_ou_l_introduction_existe_a_l_ecran_ou_dans_la_vue_experte()
    {
        var module = new ModuleLmnp();
        var p = module.Parcours ?? new ParcoursLmnp(module, new ImpotSource.Presentation.FormulaireSaisie(2025));
        var aides = p.Questions.Select(q => q.Aide).Concat([p.AideIntroduction, p.Introduction, p.TexteReprise])
            .Concat(new[] { "C6", "P2" }.Select(_ => string.Empty)).ToList();
        var bien = module.AjouterBien();
        p.AfficherLogement(0);
        p.AutresCharges.Ajouter();
        p.Differes.Ajouter();
        p.FraisActivite("N").Ajouter();
        aides.AddRange(p.Groupes.SelectMany(g => g.Lignes.SelectMany(l => l.Questions)).Select(q => q.Aide));
        Assert.NotNull(bien);
        var citations = aides.SelectMany(a => Regex.Matches(a, "« (?<texte>[^»]+?) »").Select(m => m.Groups["texte"].Value)).Where(t => !ExemplesEtReponses.Contains(t)).Distinct(StringComparer.Ordinal).ToList();
        Assert.Contains("Je n'ai pas la durée", citations);
        Assert.Contains("Reprise pour l'année suivante", citations);

        var sourcesOnglets = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.Presentation", "Modules", "Lmnp", "OngletsLmnp.cs"));
        var ecran = new List<string> { DeductionDuree.TexteTitre, DeductionDuree.TexteUtiliser, ModuleLmnp.LibelleVueExperte, ModuleLmnp.LibelleParcours, ParcoursLmnp.LibelleReprise };
        ecran.AddRange(p.Sections.Select(s => s.Titre));
        ecran.AddRange(p.Questions.SelectMany(q => q.Options).Select(o => o.Libelle));
        ecran.AddRange(p.Questions.Select(q => q.Texte));
        var absentes = LibellesAbsents(aides, ecran, sourcesOnglets);
        Assert.True(absentes.Count == 0, "Libellés cités par une aide et absents de l'écran : " + string.Join(" ; ", absentes));

        // « Je n'ai pas la durée » est bien rendu par la vue du parcours (liaison sur le titre de la zone) et « Reprise pour l'année suivante » est un onglet de la vue experte liée aux titres d'onglets.
        Assert.Contains("Header=\"{Binding Titre}\"", Source("VueParcoursLmnp.xaml"), StringComparison.Ordinal);
        Assert.Contains("Reprise pour l'année suivante", sourcesOnglets, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_controle_des_libelles_voit_un_libelle_absent()
    {
        // Données fictives définies ici : une aide citant « Vue détaillée » et « Vue experte » ; l'écran ne porte que « Vue experte ».
        var aides = new[] { "Passez en « Vue détaillée » ou en « Vue experte », par exemple « Studio du centre »." };
        Assert.Equal(["Vue détaillée"], LibellesAbsents(aides, ["Vue experte"], string.Empty));
        Assert.Empty(LibellesAbsents(aides, ["Vue experte", "Vue détaillée"], string.Empty));
        Assert.Empty(LibellesAbsents(["Aucune citation ici."], ["Vue experte"], string.Empty));
    }
}

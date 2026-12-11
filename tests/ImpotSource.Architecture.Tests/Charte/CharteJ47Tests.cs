using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.Accueil;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>
/// J47 — style ActionPrincipale (C3), touches d'accès des actions principales (C10c) et unicité des lettres d'accès par portée. Les textes testés des boutons d'import ne changent pas : le Content porte
/// une constante dérivée (« _ » + libellé), le nom accessible garde le libellé sans marque.
/// </summary>
public class CharteJ47Tests
{
    [Fact]
    public void Les_constantes_de_bouton_sont_le_libelle_precede_d_un_soulignement()
    {
        Assert.Equal("_" + TextesImportAvisImpotRevenu.LibelleImporterAvis, TextesImportAvisImpotRevenu.BoutonImporterAvis);
        Assert.Equal("_" + TextesImportTaxeFonciere.LibelleImporterAvis, TextesImportTaxeFonciere.BoutonImporterAvis);
        Assert.Equal("_" + TextesImportLmnp.LibelleImporterLiasse, TextesImportLmnp.BoutonImporterLiasse);
        // Exemples : la constante du Content porte le « _ », le nom accessible est une constante sans marque. « Appliquer » d'une fenêtre d'import n'a jamais de touche d'accès (D69, 2026-12-10).
        Assert.Equal("_" + TextesExemples.NomOuvrir, TextesExemples.LibelleOuvrir);
        Assert.Equal("Appliquer", TextesRelecture.Appliquer);
        Assert.Equal("Ouvrir", TextesExemples.NomOuvrir);
        // Les libellés testés par ailleurs ne changent pas.
        Assert.Equal("Importer une déclaration ou un avis d'impôt (PDF)…", TextesImportAvisImpotRevenu.LibelleImporterAvis);
    }

    [Theory]
    [InlineData("VueCadreIr.xaml", "SurImporterAvis", "mi:TextesImportAvisImpotRevenu.BoutonImporterAvis", "mi:TextesImportAvisImpotRevenu.LibelleImporterAvis")]
    [InlineData("VueCadreLmnp.xaml", "SurImporterLiasse", "ml:TextesImportLmnp.BoutonImporterLiasse", "ml:TextesImportLmnp.LibelleImporterLiasse")]
    [InlineData("VueCadreTaxeFonciere.xaml", "SurImporterAvis", "mt:TextesImportTaxeFonciere.BoutonImporterAvis", "mt:TextesImportTaxeFonciere.LibelleImporterAvis")]
    [InlineData("FenetreExemples.xaml", "SurOuvrir", "ex:TextesExemples.LibelleOuvrir", "ex:TextesExemples.NomOuvrir")]
    public void L_action_principale_a_le_style_une_touche_d_acces_et_un_nom_accessible_sans_marque(string fichier, string clic, string contenu, string nom)
    {
        var bouton = CharteXaml.Documents[fichier].Descendants().Single(e => e.Nom() == "Button" && e.Attr("Click") == clic);
        Assert.Equal("{StaticResource ActionPrincipale}", bouton.Attr("Style"));
        Assert.Equal("{x:Static " + contenu + "}", bouton.Attr("Content"));
        Assert.Equal("{x:Static " + nom + "}", bouton.Attr("AutomationProperties.Name"));
    }

    [Theory]
    [InlineData("FenetreMotDePasse.xaml", "SurValider", "_Ouvrir", "Ouvrir")]
    [InlineData("FenetreProtection.xaml", "SurValider", "_Enregistrer", "Enregistrer")]
    public void Les_fenetres_de_mot_de_passe_et_de_protection_ont_leur_action_principale_avec_touche_d_acces(string fichier, string clic, string contenu, string nom)
    {
        var bouton = CharteXaml.Documents[fichier].Descendants().Single(e => e.Nom() == "Button" && e.Attr("Click") == clic);
        Assert.Equal("{StaticResource ActionPrincipale}", bouton.Attr("Style"));
        Assert.Equal(contenu, bouton.Attr("Content"));
        Assert.Equal(nom, bouton.Attr("AutomationProperties.Name"));
    }

    [Fact]
    public void Appliquer_des_fenetres_d_import_a_le_style_et_aucune_touche_d_acces()
    {
        // Une touche d'accès WPF peut se déclencher sans Alt quand le focus est sur une case à cocher : un import ne doit jamais s'appliquer sur une lettre tapée (D69, 2026-12-10).
        foreach (var fichier in new[] { "FenetreRelectureImport.xaml", "FenetreRevueImport.xaml" })
        {
            var bouton = CharteXaml.Documents[fichier].Descendants().Single(e => e.Nom() == "Button" && e.Attr("Click") == "SurAppliquer");
            Assert.Equal("{StaticResource ActionPrincipale}", bouton.Attr("Style"));
            var contenu = Resolu(bouton.Attr("Content"));
            Assert.Equal("Appliquer", contenu);
            Assert.DoesNotContain('_', contenu!);
            var nom = bouton.Attr("AutomationProperties.Name");
            Assert.True(nom is null || Resolu(nom) == "Appliquer", fichier + " : nom accessible " + nom);
        }

        Assert.DoesNotContain(ExceptionsCharte.Toutes, e => e.Cle.EndsWith("|SurAppliquer", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_style_ActionPrincipale_est_gras_a_bordure_foncee_sans_fond_et_la_couleur_du_bandeau_est_une_ressource()
    {
        var app = CharteXaml.Documents["App.xaml"];
        var style = app.Descendants().Single(x => x.Nom() == "Style" && x.Attr("Key") == "ActionPrincipale");
        Assert.Equal("Button", style.Attr("TargetType"));
        var setters = style.Elements().Where(s => s.Nom() == "Setter").ToDictionary(s => s.Attr("Property")!, s => s.Attr("Value")!, StringComparer.Ordinal);
        Assert.Equal("SemiBold", setters["FontWeight"]);
        Assert.Equal("14,4", setters["Padding"]);
        Assert.Equal("2", setters["BorderThickness"]);
        Assert.Equal("{StaticResource CouleurBandeau}", setters["BorderBrush"]);
        // Pas de fond : le gabarit par défaut repeint le fond au survol, un texte clair y deviendrait illisible.
        Assert.DoesNotContain("Background", setters.Keys);
        Assert.DoesNotContain("Foreground", setters.Keys);
        var couleur = app.Descendants().Single(x => x.Nom() == "SolidColorBrush" && x.Attr("Key") == "CouleurBandeau");
        Assert.Equal("#1F2A44", couleur.Attr("Color"));
        Assert.Equal("{StaticResource CouleurBandeau}", CharteXaml.Documents["MainWindow.xaml"].Descendants().Single(x => x.Attr("AutomationProperties.Name") == "En-tête et mention légale").Attr("Background"));
    }

    // ---- Unicité des lettres d'accès par portée ----------------------------------------------------------------------------------------------------------------------------------

    private static string? Resolu(string? valeur)
    {
        var m = valeur is null ? null : Regex.Match(valeur, @"^\{x:Static\s+\w+:(\w+)\.(\w+)\}$", RegexOptions.CultureInvariant);
        if (m is not { Success: true })
        {
            return valeur;
        }

        var t = typeof(ModuleIr).Assembly.GetTypes().FirstOrDefault(x => x.Name == m.Groups[1].Value);
        var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        return t?.GetField(m.Groups[2].Value, flags)?.GetValue(null) as string ?? t?.GetProperty(m.Groups[2].Value, flags)?.GetValue(null) as string;
    }

    /// <summary>Lettre d'accès d'un libellé (le caractère qui suit le premier « _ »), en majuscule ; nul sans marque.</summary>
    internal static char? Lettre(string? libelle)
    {
        var i = libelle?.IndexOf('_', StringComparison.Ordinal) ?? -1;
        return i >= 0 && i + 1 < libelle!.Length ? char.ToUpperInvariant(libelle[i + 1]) : null;
    }

    /// <summary>Lettres utilisées plus d'une fois dans une portée (libellés avec marque « _ »).</summary>
    internal static IReadOnlyList<char> LettresEnDouble(IEnumerable<string?> libelles) =>
        libelles.Select(Lettre).Where(l => l is not null).Select(l => l!.Value).GroupBy(l => l).Where(g => g.Count() > 1).Select(g => g.Key).Order().ToList();

    private static IEnumerable<string?> Libelles(XDocument doc) =>
        doc.Descendants().Where(e => e.Nom() is "Button" or "ToggleButton" or "CheckBox" or "RadioButton").Select(e => Resolu(e.Attr("Content")));

    private static IEnumerable<string?> MenusDeLaBarre() =>
        CharteXaml.Documents["MainWindow.xaml"].Descendants().Where(e => e.Nom() == "Menu").SelectMany(m => m.Elements().Where(i => i.Nom() == "MenuItem")).Select(i => i.Attr("Header"));

    [Fact]
    public void Le_detecteur_de_lettres_en_double_voit_un_doublon_sans_tenir_compte_de_la_casse()
    {
        Assert.Empty(LettresEnDouble(["_Fichier", "_Aide", "Aller", "Importer _documents"]));
        Assert.Equal(['I'], LettresEnDouble(["_Importer", "Un _import", "_Aide"]));
        Assert.Equal(['A', 'I'], LettresEnDouble(["_Aide", "_Avis", "Un _import", "_Importer", null]));
    }

    [Fact]
    public void Les_menus_de_la_barre_n_emploient_que_F_et_A()
    {
        Assert.Equal(['A', 'F'], MenusDeLaBarre().Select(Lettre).Select(l => l!.Value).Order().ToArray());
    }

    [Fact]
    public void Aucune_lettre_d_acces_en_double_dans_une_fenetre_secondaire()
    {
        foreach (var (fichier, doc) in CharteXaml.Fichiers().Where(f => f.Doc.Root!.Nom() == "Window" && f.Fichier != "MainWindow.xaml"))
        {
            Assert.True(LettresEnDouble(Libelles(doc)).Count == 0, fichier + " : lettres en double " + string.Join(",", LettresEnDouble(Libelles(doc))));
        }
    }

    [Theory]
    [InlineData("VueAccueil")]
    [InlineData("VueCadreIr", "VueParcoursIr", "VueModuleIr")]
    [InlineData("VueCadreLmnp", "VueParcoursLmnp", "VueModuleLmnp")]
    [InlineData("VueCadreTaxeFonciere", "VueParcoursTaxeFonciere", "VueModuleTaxeFonciere")]
    public void Aucune_lettre_d_acces_en_double_dans_la_fenetre_principale_pour_chaque_vue_affichee(params string[] fichiers)
    {
        // Portée : les menus de la barre (F, A) et tous les boutons à touche d'accès de la vue affichée (l'accueil et les cadres ne sont jamais affichés ensemble).
        var libelles = MenusDeLaBarre().Concat(fichiers.SelectMany(f => Libelles(CharteXaml.Documents[f + ".xaml"]))).ToList();
        Assert.NotEmpty(libelles);
        var doubles = LettresEnDouble(libelles);
        Assert.True(doubles.Count == 0, string.Join(",", fichiers) + " : lettres en double " + string.Join(",", doubles));
    }
}

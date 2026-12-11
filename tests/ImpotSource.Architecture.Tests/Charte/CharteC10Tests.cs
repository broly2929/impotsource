using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C10 — clavier : Échap = Annuler dans toute fenêtre de dialogue (la fenêtre principale n'en est pas une), Entrée n'applique jamais un import, touches d'accès sur les actions principales et sur la bascule.</summary>
public class CharteC10Tests
{
    /// <summary>Action principale de chaque écran avant l'introduction du style ActionPrincipale (C3, J47) : le fichier et le gestionnaire de clic du bouton.</summary>
    private static readonly (string Fichier, string Clic)[] ActionsPrincipales =
    {
        ("FenetreRelectureImport.xaml", "SurAppliquer"), ("FenetreRevueImport.xaml", "SurAppliquer"), ("FenetreExemples.xaml", "SurOuvrir"), ("FenetreMotDePasse.xaml", "SurValider"), ("FenetreProtection.xaml", "SurValider"),
    };

    private static readonly string[] ModulesAvecBascule = { "ModuleIr", "ModuleLmnp", "ModuleTaxeFonciere" };

    [Fact]
    public void C10a_toute_fenetre_a_un_bouton_IsCancel()
    {
        var fenetres = CharteXaml.Fichiers().Where(f => f.Doc.Root!.Nom() == "Window" && f.Fichier != "MainWindow.xaml").ToList();
        var ecarts = fenetres
            .Where(f => f.Doc.Descendants().Count(b => b.Nom() == "Button" && b.Attr("IsCancel") == "True") != 1)
            .Select(f => f.Doc.Root!.VersEcart("IsCancel", "pas exactement un bouton IsCancel"));
        CharteXaml.Verifier("C10a", ecarts, fenetres.Count);
    }

    [Fact]
    public void C10b_aucun_IsDefault_dans_les_fenetres_d_import()
    {
        var boutons = CharteXaml.Elements().Where(x => x.Fichier is "FenetreRelectureImport.xaml" or "FenetreRevueImport.xaml" && x.E.Nom() == "Button").ToList();
        var ecarts = boutons.Where(x => x.E.Attr("IsDefault") == "True").Select(x => x.E.VersEcart());
        CharteXaml.Verifier("C10b", ecarts, boutons.Count);
    }

    private static string? Libelle(XElement bouton)
    {
        var c = bouton.Attr("Content");
        var m = c is null ? null : Regex.Match(c, @"^\{x:Static\s+\w+:(\w+)\.(\w+)\}$", RegexOptions.CultureInvariant);
        return m is { Success: true } ? Constante(m.Groups[1].Value, m.Groups[2].Value) : c;
    }

    private static string? Constante(string type, string membre)
    {
        var t = typeof(ImpotSource.Presentation.Modules.Ir.ModuleIr).Assembly.GetTypes().FirstOrDefault(x => x.Name == type);
        var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        return t?.GetField(membre, flags)?.GetValue(null) as string ?? t?.GetProperty(membre, flags)?.GetValue(null) as string;
    }

    [Fact]
    public void C10c_touche_d_acces_sur_chaque_action_principale_et_sur_la_bascule()
    {
        var ecarts = new List<Ecart>();
        var boutons = CharteXaml.Elements().Where(x => x.E.Nom() == "Button").ToList();
        foreach (var (fichier, e) in boutons)
        {
            var principale = e.Attr("Style") == "{StaticResource ActionPrincipale}" || ActionsPrincipales.Any(a => a.Fichier == fichier && a.Clic == e.Attr("Click"));
            // « Appliquer » d'une fenêtre d'import : jamais de touche d'accès (D69, 2026-12-10) ; l'absence de « _ » est exigée par CharteJ47Tests.
            var appliquerImport = fichier is "FenetreRelectureImport.xaml" or "FenetreRevueImport.xaml" && e.Attr("Click") == "SurAppliquer";
            if (appliquerImport)
            {
                if (Libelle(e)?.Contains('_', StringComparison.Ordinal) == true)
                {
                    ecarts.Add(e.VersEcart("SurAppliquer", "touche d'accès (_) interdite sur « Appliquer » d'un import"));
                }
            }
            else if (principale && Libelle(e)?.Contains('_', StringComparison.Ordinal) != true)
            {
                ecarts.Add(e.VersEcart(e.Attr("Click") ?? e.Repere(), "pas de touche d'accès (_) dans le libellé"));
            }
        }

        foreach (var module in ModulesAvecBascule)
        {
            foreach (var membre in new[] { "LibelleVueExperte", "LibelleParcours" })
            {
                if (Constante(module, membre)?.Contains('_', StringComparison.Ordinal) != true)
                {
                    ecarts.Add(new Ecart(module + ".cs", "Constante", membre, 0, "pas de touche d'accès (_) dans le libellé de la bascule"));
                }
            }
        }

        CharteXaml.Verifier("C10c", ecarts, boutons.Count + ModulesAvecBascule.Length * 2);
    }
}

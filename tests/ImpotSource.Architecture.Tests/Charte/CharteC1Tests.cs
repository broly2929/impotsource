using System.Globalization;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C1 — taille prise en charge (1000 x 600 au plein écran) : budgets de largeurs fixes et tailles de fenêtres. Heuristique : la largeur est un calcul statique sur le XAML (voir CharteXaml.Largeur), sans mesure WPF.</summary>
public class CharteC1Tests
{
    private static bool EstVueDeModule(string fichier) =>
        fichier.StartsWith("VueParcours", StringComparison.Ordinal) || fichier.StartsWith("VueModule", StringComparison.Ordinal)
        || fichier.StartsWith("VueCadre", StringComparison.Ordinal) || fichier == "PanneauResultatIr.xaml";

    [Fact]
    public void C1a_chaine_horizontale_des_vues_de_module_dans_le_budget()
    {
        var ecarts = new List<Ecart>();
        var vues = CharteXaml.Fichiers().Where(f => EstVueDeModule(f.Fichier)).ToList();
        foreach (var (fichier, doc) in vues)
        {
            var largeur = CharteXaml.Largeur(doc.Root!);
            if (largeur > CharteXaml.BudgetModule)
            {
                ecarts.Add(new Ecart(fichier, "Chaîne horizontale", "> " + CharteXaml.BudgetModule, doc.Root!.Ligne(), "largeur calculée " + largeur.ToString(CultureInfo.InvariantCulture)));
            }
        }

        CharteXaml.Verifier("C1a", ecarts, vues.Count);
    }

    [Fact]
    public void C1b_fenetres_dans_1000_par_600_et_fenetre_principale_adaptee_a_l_ecran()
    {
        var ecarts = new List<Ecart>();
        var fenetres = CharteXaml.Fichiers().Where(f => f.Doc.Root!.Nom() == "Window").ToList();
        foreach (var (fichier, doc) in fenetres)
        {
            var w = doc.Root!;
            if (fichier == "MainWindow.xaml")
            {
                // Aucune taille en dur (le code-behind lira la zone de travail) et ouverture centrée.
                if (w.Attr("Width") is not null || w.Attr("Height") is not null || w.Attr("WindowStartupLocation") != "CenterScreen")
                {
                    ecarts.Add(w.VersEcart("taille et position", "Width/Height en dur ou fenêtre non centrée sur l'écran"));
                }

                continue;
            }

            // Seul SizeToContent="WidthAndHeight" dispense de toute taille ; avec "Width" la hauteur reste contrôlée, avec "Height" la largeur, sans valeur les deux.
            var taille = w.Attr("SizeToContent");
            var largeurEnDur = taille is not ("WidthAndHeight" or "Width") && CharteXaml.Nombre(w.Attr("Width")) > CharteXaml.BudgetFenetre;
            var hauteurEnDur = taille is not ("WidthAndHeight" or "Height") && CharteXaml.Nombre(w.Attr("Height")) > CharteXaml.HauteurMinimale;
            if (largeurEnDur || hauteurEnDur)
            {
                ecarts.Add(w.VersEcart("taille", $"{w.Attr("Width")} x {w.Attr("Height")}"));
            }
        }

        CharteXaml.Verifier("C1b", ecarts, fenetres.Count);
    }
}

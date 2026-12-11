using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C6 — états vides : une liste dotée d'un bouton d'ajout (frère dans le même panneau) a, dans ce panneau, un TextBlock dont Text et Visibility sont liés.</summary>
public class CharteC6Tests
{
    private static bool EstBoutonAjouter(XElement b) =>
        b.Nom() == "Button" && (b.Attr("Click")?.StartsWith("SurAjouter", StringComparison.Ordinal) == true || b.Attr("Content")?.Contains("LibelleAjouter", StringComparison.Ordinal) == true);

    [Fact]
    public void C6_toute_liste_avec_bouton_d_ajout_a_un_texte_d_etat_vide_lie()
    {
        var ecarts = new List<Ecart>();
        var listes = CharteXaml.Elements().Where(x => x.E.Nom() is "ItemsControl" or "ListBox" or "DataGrid").ToList();
        foreach (var (_, liste) in listes)
        {
            var panneau = liste.Parent;
            if (panneau is null || !panneau.Elements().Any(EstBoutonAjouter))
            {
                continue;
            }

            // J46 : autant de textes d'état vide liés que de listes dans le panneau (chaque groupe titre / texte vide / liste / bouton a son propre panneau), sinon un seul texte couvrirait plusieurs listes.
            var textesVides = panneau.Elements().Count(t => t.Nom() == "TextBlock" && CharteXaml.EstLie(t.Attr("Text")) && CharteXaml.EstLie(t.Attr("Visibility")));
            var nombreListes = panneau.Elements().Count(t => t.Nom() is "ItemsControl" or "ListBox" or "DataGrid");
            if (textesVides < nombreListes)
            {
                ecarts.Add(liste.VersEcart(detail: "moins de textes d'état vide liés (" + textesVides.ToString(System.Globalization.CultureInfo.InvariantCulture) + ") que de listes (" + nombreListes.ToString(System.Globalization.CultureInfo.InvariantCulture) + ") dans le panneau"));
            }
        }

        CharteXaml.Verifier("C6", ecarts, listes.Count);
    }
}

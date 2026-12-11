using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C2 — défilement : un seul défilement vertical par zone, pas de défilement horizontal hors tableau, actions d'import hors du défilement (forme réduite, voir docs/state.md).</summary>
public class CharteC2Tests
{
    private static IEnumerable<(string Fichier, XElement E)> Defilants() => CharteXaml.Elements().Where(x => x.E.Nom() == "ScrollViewer");

    [Fact]
    public void C2a_aucun_ScrollViewer_n_a_de_MaxHeight()
    {
        CharteXaml.Verifier("C2a", Defilants().Where(x => x.E.Attr("MaxHeight") is not null).Select(x => x.E.VersEcart(detail: "MaxHeight " + x.E.Attr("MaxHeight"))), Defilants().Count());
    }

    [Fact]
    public void C2b_aucun_ScrollViewer_sous_un_autre_ScrollViewer()
    {
        CharteXaml.Verifier("C2b", Defilants().Where(x => x.E.EstDans("ScrollViewer")).Select(x => x.E.VersEcart()), Defilants().Count());
    }

    [Fact]
    public void C2c_defilement_horizontal_admis_seulement_sur_un_DataGrid()
    {
        var ecarts = CharteXaml.Elements()
            .Where(x => x.E.Nom() != "DataGrid")
            .Where(x => x.E.Attributes().Any(a => a.Name.LocalName.EndsWith("HorizontalScrollBarVisibility", StringComparison.Ordinal) && a.Value != "Disabled"))
            .Select(x => x.E.VersEcart(detail: "HorizontalScrollBarVisibility ≠ Disabled"));
        CharteXaml.Verifier("C2c", ecarts, CharteXaml.Elements().Count(x => x.E.Nom() != "DataGrid"));
    }

    [Fact]
    public void C2d_actions_hors_du_defilement()
    {
        var ecarts = new List<Ecart>();
        var boutons = CharteXaml.Elements().Where(x => x.E.Nom() == "Button" && x.E.EstDans("ScrollViewer")).ToList();
        foreach (var (fichier, e) in boutons)
        {
            var fenetre = CharteXaml.Documents[fichier].Root!.Nom() == "Window";
            var importe = e.Attr("Click")?.StartsWith("SurImporter", StringComparison.Ordinal) == true;
            if ((fenetre && !e.EstDansGabarit()) || (!fenetre && importe))
            {
                ecarts.Add(e.VersEcart());
            }
        }

        CharteXaml.Verifier("C2d", ecarts, boutons.Count);
    }
}

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>C14 — fenêtres : titre non vide ; Annuler et action principale en bas à droite (le vocabulaire du titre relève de C8, étape 2 ; Entrée sur un import, voir C10b). Heuristique C14b : « en bas » = ancêtre ancré DockPanel.Dock="Bottom" ou dernier enfant de la racine ; « à droite » = un ancêtre HorizontalAlignment="Right".</summary>
public class CharteC14Tests
{
    [Fact]
    public void C14a_toute_fenetre_a_un_titre()
    {
        var fenetres = CharteXaml.Fichiers().Where(f => f.Doc.Root!.Nom() == "Window").ToList();
        var ecarts = fenetres.Where(f => string.IsNullOrWhiteSpace(f.Doc.Root!.Attr("Title"))).Select(f => f.Doc.Root!.VersEcart("Title", "titre absent ou vide"));
        CharteXaml.Verifier("C14a", ecarts, fenetres.Count);
    }

    [Fact]
    public void C14b_Annuler_et_action_principale_en_bas_a_droite()
    {
        var ecarts = new List<Ecart>();
        var controles = 0;
        foreach (var (_, doc) in CharteXaml.Fichiers().Where(f => f.Doc.Root!.Nom() == "Window"))
        {
            var racine = doc.Root!.Elements().First(c => !c.Nom().Contains('.', StringComparison.Ordinal));
            foreach (var b in doc.Descendants().Where(x => x.Nom() == "Button" && (x.Attr("IsCancel") == "True" || x.Attr("Style") == "{StaticResource ActionPrincipale}")))
            {
                controles++;
                var chaine = b.AncestorsAndSelf().TakeWhile(a => !ReferenceEquals(a, racine)).ToList();
                var droite = chaine.Any(a => a.Attr("HorizontalAlignment") == "Right");
                var enBas = chaine.Any(a => a.Attr("DockPanel.Dock") == "Bottom" || (ReferenceEquals(a.Parent, racine) && ReferenceEquals(racine.Elements().Last(), a)));
                if (!droite || !enBas)
                {
                    ecarts.Add(b.VersEcart(detail: "pas en bas à droite"));
                }
            }
        }

        CharteXaml.Verifier("C14b", ecarts, controles);
    }
}

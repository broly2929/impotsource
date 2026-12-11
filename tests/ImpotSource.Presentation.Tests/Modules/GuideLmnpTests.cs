using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.Presentation.Tests;

/// <summary>Guide d'utilisation du module Location meublée embarqué dans l'application (D44, J22) : ressource identique au fichier du dépôt, mention légale, analyse du markdown en blocs.</summary>
public class GuideLmnpTests
{
    private static string Racine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    private static string Normaliser(string s) => s.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private static string FichierGuide() => Normaliser(File.ReadAllText(Path.Combine(Racine(), "docs", "guide", "guide-lmnp.md")));

    private static IEnumerable<string> Textes(BlocAide bloc) => bloc switch
    {
        BlocTitre t => [t.Texte],
        BlocParagraphe p => [p.Texte],
        BlocListe l => l.Elements.SelectMany(e => new[] { e.Repere, e.Texte }),
        BlocTableau t => t.Lignes.SelectMany(l => l.Cellules.Select(c => c.Texte)),
        BlocCitation c => c.Paragraphes,
        _ => throw new InvalidOperationException(bloc.GetType().Name),
    };

    [Fact]
    public void La_ressource_embarquee_est_identique_au_fichier_du_guide()
    {
        Assert.False(string.IsNullOrWhiteSpace(GuideLmnp.Texte));
        Assert.Equal(FichierGuide(), Normaliser(GuideLmnp.Texte));
    }

    [Fact]
    public void Le_guide_porte_la_mention_legale_et_la_formule_ne_conseille_pas_et_aucun_conseil()
    {
        var guide = FichierGuide();
        Assert.Contains(ImpotSource.Optimiseur.Optimiseur.MentionLegale, guide, StringComparison.Ordinal);
        Assert.Contains("ImpotSource simule, il ne conseille pas", guide, StringComparison.Ordinal);
        foreach (var formule in FormulesDeConseil)
        {
            Assert.DoesNotContain(formule, guide, StringComparison.OrdinalIgnoreCase);
        }
    }

    // Le guide explique, il ne conseille pas : « recommandation » reste admis (vocabulaire du texte fiscal), pas les tournures qui engagent l'utilisateur.
    private static readonly string[] FormulesDeConseil =
    [
        "vous devriez", "nous vous conseillons", "nous recommandons", "je vous recommande", "il est préférable", "il vaut mieux", "optimisez", "il est conseillé",
    ];

    [Fact]
    public void Chaque_tableau_du_guide_a_au_plus_quatre_colonnes_et_autant_de_cellules_sur_chaque_ligne()
    {
        var tableaux = new ModuleLmnp().Aide.OfType<BlocTableau>().ToList();
        Assert.True(tableaux.Count >= 5, "Trop peu de tableaux : le contrôle ne prouve rien.");
        foreach (var tableau in tableaux)
        {
            var colonnes = tableau.Lignes[0].Cellules.Count;
            Assert.InRange(colonnes, 1, 4);
            Assert.All(tableau.Lignes, l => Assert.Equal(colonnes, l.Cellules.Count));
        }
    }

    [Fact]
    public void La_mention_legale_figure_dans_les_premiers_blocs_de_l_aide()
    {
        var aide = new ModuleLmnp().Aide;
        Assert.NotEmpty(aide);
        var premiers = aide.Take(3).SelectMany(Textes).ToList();
        Assert.Contains(premiers, t => t.Contains(ImpotSource.Optimiseur.Optimiseur.MentionLegale, StringComparison.Ordinal));
        Assert.Contains(premiers, t => t.Contains("ImpotSource simule, il ne conseille pas", StringComparison.Ordinal));
        Assert.Equal(new BlocTitre(1, "Guide du module Location meublée (LMNP au réel)"), aide[0]);
    }

    [Fact]
    public void L_aide_est_construite_une_fois_sans_bloc_vide_ni_reste_de_markdown()
    {
        var a = new ModuleLmnp();
        var b = new ModuleLmnp();
        Assert.Same(a.Aide, b.Aide);
        Assert.True(a.Aide.Count > 50);
        foreach (var bloc in a.Aide)
        {
            var textes = Textes(bloc).ToList();
            Assert.NotEmpty(textes);
            foreach (var texte in textes)
            {
                Assert.False(string.IsNullOrWhiteSpace(texte), bloc.ToString());
                Assert.DoesNotContain("<!--", texte, StringComparison.Ordinal);
                Assert.DoesNotContain("-->", texte, StringComparison.Ordinal);
                Assert.DoesNotContain("**", texte, StringComparison.Ordinal);
                Assert.DoesNotContain("`", texte, StringComparison.Ordinal);
            }
        }

        Assert.Contains(a.Aide, b2 => b2 is BlocTableau);
        Assert.Contains(a.Aide, b2 => b2 is BlocListe l && l.Elements.Any(e => e.Retrait == 1));
        Assert.Contains(a.Aide, b2 => b2 is BlocListe l && l.Elements.Any(e => e.Repere == "1."));
        Assert.Contains(a.Aide, b2 => b2 is BlocCitation);
        Assert.Contains(a.Aide, b2 => b2 is BlocTitre { Niveau: 3 });
    }

    [Fact]
    public void L_analyseur_reconnait_chaque_type_de_bloc_et_nettoie_le_texte()
    {
        var blocs = AnalyseurAide.Analyser(
            "# Titre un\n\n## Deux\n\n### Trois\n\nUn **gras** et `code` <!-- c -->fin.\nsuite.\n\n- a\n- b\n  - sous\n\n1. un\n2. deux\n\n| H1 | H2 |\n|---|---|\n| a | <!-- X:y -->b |\n\n> cit 1\n> suite\n>\n> cit 2\n\n<!-- seul -->\n\n");
        var attendu = new BlocAide[]
        {
            new BlocTitre(1, "Titre un"),
            new BlocTitre(2, "Deux"),
            new BlocTitre(3, "Trois"),
            new BlocParagraphe("Un gras et code fin. suite."),
            new BlocListe(new ListeAffichee<ElementListeAide>([new("•", "a", 0), new("•", "b", 0), new("•", "sous", 1)])),
            new BlocListe(new ListeAffichee<ElementListeAide>([new("1.", "un", 0), new("2.", "deux", 0)])),
            new BlocTableau(new ListeAffichee<LigneTableauAide>(
            [
                new(new ListeAffichee<CelluleAide>([new("H1", true), new("H2", true)])),
                new(new ListeAffichee<CelluleAide>([new("a", false), new("b", false)])),
            ])),
            new BlocCitation(new ListeAffichee<string>(["cit 1 suite", "cit 2"])),
        };
        Assert.Equal(attendu.Length, blocs.Count);
        for (var i = 0; i < attendu.Length; i++)
        {
            Assert.Equal(attendu[i], blocs[i]);
        }
    }

    [Fact]
    public void L_analyseur_ignore_le_vide_et_accepte_les_fins_de_ligne_Windows()
    {
        Assert.Empty(AnalyseurAide.Analyser(string.Empty));
        Assert.Empty(AnalyseurAide.Analyser("\n\n<!-- seul -->\n**\n"));
        var blocs = AnalyseurAide.Analyser("## A\r\n\r\ntexte\r\n");
        Assert.Equal([new BlocTitre(2, "A"), new BlocParagraphe("texte")], blocs.ToArray());
    }
}

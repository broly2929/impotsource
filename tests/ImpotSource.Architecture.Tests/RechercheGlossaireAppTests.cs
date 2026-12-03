using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Sources d'App de la recherche dans le glossaire (J33, D50) : dans les trois vues de parcours, une zone « Rechercher un mot » au-dessus de la liste, texte et libellé venant de Presentation (aucun texte en dur),
/// nom accessible, liste liée aux entrées filtrées. Aucun code-behind : le filtre est dans Presentation. L'App n'est pas exécutable sous Linux : les fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class RechercheGlossaireAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    // Vue, préfixe de liaison du contexte (IR : le parcours est le contexte ; TF et LMNP : propriété « Parcours » du module).
    public static TheoryData<string, string> Vues => new()
    {
        { "VueParcoursIr.xaml", string.Empty },
        { "VueParcoursTaxeFonciere.xaml", "Parcours." },
        { "VueParcoursLmnp.xaml", "Parcours." },
    };

    private static string BlocGlossaire(string xaml)
    {
        var debut = xaml.IndexOf("TitreGlossaire", StringComparison.Ordinal);
        Assert.True(debut >= 0, "titre du glossaire absent");
        var fin = xaml.IndexOf("</Expander>", debut, StringComparison.Ordinal);
        Assert.True(fin > debut, "bloc du glossaire non fermé");
        return xaml[debut..fin];
    }

    [Theory]
    [MemberData(nameof(Vues))]
    public void Le_glossaire_a_une_zone_de_recherche_nommee_au_dessus_de_la_liste_filtree(string vue, string prefixe)
    {
        var xaml = Source(vue);
        Assert.Contains("xmlns:pg=\"clr-namespace:ImpotSource.Presentation.Parcours;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        var bloc = BlocGlossaire(xaml);
        var zone = Assert.Single(Regex.Matches(bloc, @"<TextBox\b(?<attrs>[^>]*)>", RegexOptions.CultureInvariant)).Value;
        Assert.Contains("Text=\"{Binding " + prefixe + "RechercheGlossaire.Texte, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}\"", zone, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{x:Static pg:RechercheGlossaire.LibelleZone}\"", zone, StringComparison.Ordinal);
        Assert.DoesNotContain("TextChanged", zone, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=", zone, StringComparison.Ordinal);

        // Libellé visible de la zone, venant de Presentation.
        Assert.Contains("<TextBlock Text=\"{x:Static pg:RechercheGlossaire.LibelleZone}\"", bloc, StringComparison.Ordinal);

        // La zone précède la liste, et la liste lie les entrées filtrées (jamais le glossaire entier).
        var liste = "ItemsSource=\"{Binding " + prefixe + "RechercheGlossaire.EntreesFiltrees}\"";
        Assert.Contains(liste, bloc, StringComparison.Ordinal);
        Assert.True(bloc.IndexOf(zone, StringComparison.Ordinal) < bloc.IndexOf(liste, StringComparison.Ordinal));
        Assert.DoesNotContain("Glossaire.Entrees}", xaml, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Vues))]
    public void Aucun_texte_de_la_recherche_n_est_en_dur_et_le_code_behind_ne_la_connait_pas(string vue, string prefixe)
    {
        _ = prefixe;
        var bloc = BlocGlossaire(Source(vue));
        foreach (Match m in Regex.Matches(bloc, @"\b(?<attr>Text|Header|Content|ToolTip)=""(?<valeur>[^""]*)"""))
        {
            Assert.True(m.Groups["valeur"].Value.StartsWith('{'), $"{vue} : texte en dur « {m.Groups["valeur"].Value} »");
        }

        Assert.DoesNotContain("Rechercher un mot", Source(vue), StringComparison.Ordinal);
        Assert.DoesNotContain("Recherche", Source(vue + ".cs"), StringComparison.Ordinal);
    }
}

using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Architecture des foyers types fictifs (J33, D50) : l'espace <c>Presentation.Exemples</c> ne dépend ni du moteur de calcul (Core, Regles, Optimiseur, ViewModel, point d'entrée du calcul) ni des espaces des parcours ni d'un module, et n'a ni WPF,
/// ni <c>System.IO</c>, ni réseau. Les contenus des exemples sont des ressources embarquées lues par le même chemin qu'un fichier (<c>ContenuFoyer.LireContenu</c>, dans <c>Enregistrement</c>).
/// </summary>
public class ExemplesTests
{
    private const string Exemples = "ImpotSource.Presentation.Exemples";

    private static readonly string[] Interdits =
    [
        "ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.Core", "ImpotSource.Presentation.MainViewModel", "ImpotSource.Presentation.Parcours", "ImpotSource.Presentation.Modules",
        "System.Windows", "System.IO", "System.Net",
    ];

    public static TheoryData<string> EspacesInterdits => new(Interdits);

    [Fact]
    public void L_espace_des_exemples_contient_les_types_attendus()
    {
        ParcoursTests.ExigerNonVide(Exemples);
        var noms = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Exemples).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "ExempleFictif", "CatalogueExemples", "TextesExemples" })
        {
            Assert.Contains(attendu, noms);
        }
    }

    [Theory]
    [MemberData(nameof(EspacesInterdits))]
    public void L_espace_des_exemples_ne_depend_ni_du_moteur_ni_des_parcours_ni_d_un_module(string interdit)
    {
        ParcoursTests.ExigerNonVide(Exemples);
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Exemples).ShouldNot().HaveDependencyOn(interdit).GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{Exemples} ne doit pas dépendre de {interdit} (D50, D27) — types fautifs : {fautifs}");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Parcours")]
    [InlineData("ImpotSource.Presentation.Modules.Ir.Parcours")]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp.Parcours")]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere.Parcours")]
    public void Les_espaces_des_parcours_ne_connaissent_pas_les_exemples(string parcours)
    {
        ParcoursTests.ExigerNonVide(parcours);
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(parcours).ShouldNot().HaveDependencyOn(Exemples).GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{parcours} ne doit pas dépendre de {Exemples} — types fautifs : {fautifs}");
    }
}

using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

public class DependancesTests
{
    private static void AssertRespectee(TestResult resultat, string regle)
    {
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{regle} — types fautifs : {fautifs}");
    }

    [Fact]
    public void Core_contient_des_types_a_analyser()
    {
        // Garde-fou : une règle d'architecture sur une assembly vide passerait sans rien prouver.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Core).GetTypes());
    }

    [Fact]
    public void Core_ne_depend_d_aucun_autre_projet()
    {
        var resultat = Types.InAssembly(Assemblies.Core)
            .ShouldNot()
            .HaveDependencyOnAny("ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Core ne doit dépendre ni de Regles, ni d'Optimiseur, ni d'App");
        Assert.DoesNotContain(Assemblies.References(Assemblies.Core), r => r.StartsWith("ImpotSource.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("System.Windows")]
    [InlineData("System.Net")]
    [InlineData("System.IO")]
    public void Core_ne_depend_pas_de_l_espace_de_noms(string espaceDeNoms)
    {
        var resultat = Types.InAssembly(Assemblies.Core)
            .ShouldNot()
            .HaveDependencyOn(espaceDeNoms)
            .GetResult();

        AssertRespectee(resultat, $"Core ne doit pas dépendre de {espaceDeNoms}");
    }

    [Fact]
    public void Core_ne_reference_aucune_assembly_WPF()
    {
        var interdites = new[] { "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml" };
        Assert.Empty(Assemblies.References(Assemblies.Core).Intersect(interdites));
    }

    [Fact]
    public void Regles_ne_depend_ni_d_Optimiseur_ni_d_App()
    {
        var resultat = Types.InAssembly(Assemblies.Regles)
            .ShouldNot()
            .HaveDependencyOnAny("ImpotSource.Optimiseur", "ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Regles ne doit dépendre ni d'Optimiseur ni d'App");
        var references = Assemblies.References(Assemblies.Regles);
        Assert.DoesNotContain("ImpotSource.Optimiseur", references);
        Assert.DoesNotContain("ImpotSource.App", references);
    }

    [Fact]
    public void Optimiseur_contient_des_types_a_analyser()
    {
        // Garde-fou : une règle d'architecture sur une assembly vide passerait sans rien prouver.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Optimiseur).GetTypes());
    }

    [Fact]
    public void Optimiseur_ne_depend_pas_d_App()
    {
        var resultat = Types.InAssembly(Assemblies.Optimiseur)
            .ShouldNot()
            .HaveDependencyOn("ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Optimiseur ne doit pas dépendre d'App");
        Assert.DoesNotContain("ImpotSource.App", Assemblies.References(Assemblies.Optimiseur));
    }

    [Theory]
    [InlineData("System.IO")]
    [InlineData("System.Net")]
    public void Optimiseur_ne_depend_pas_de_l_espace_de_noms(string espaceDeNoms)
    {
        var resultat = Types.InAssembly(Assemblies.Optimiseur)
            .ShouldNot()
            .HaveDependencyOn(espaceDeNoms)
            .GetResult();

        AssertRespectee(resultat, $"Optimiseur ne doit pas dépendre de {espaceDeNoms}");
    }

    [Theory]
    [MemberData(nameof(Assemblies.HorsApp), MemberType = typeof(Assemblies))]
    public void Aucun_projet_hors_App_ne_depend_du_reseau(string nomAssembly)
    {
        var assembly = Assemblies.ParNom(nomAssembly);

        var resultat = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOn("System.Net")
            .GetResult();

        AssertRespectee(resultat, $"{nomAssembly} ne doit pas dépendre de System.Net (application 100 % locale)");
        Assert.DoesNotContain(Assemblies.References(assembly), r => r.StartsWith("System.Net", StringComparison.Ordinal));
    }
}

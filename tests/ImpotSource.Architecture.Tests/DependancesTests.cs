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
            .HaveDependencyOnAny("ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.Presentation", "ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Core ne doit dépendre ni de Regles, ni d'Optimiseur, ni de Presentation, ni d'App");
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
    public void Regles_ne_depend_ni_d_Optimiseur_ni_de_Presentation_ni_d_App()
    {
        var resultat = Types.InAssembly(Assemblies.Regles)
            .ShouldNot()
            .HaveDependencyOnAny("ImpotSource.Optimiseur", "ImpotSource.Presentation", "ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Regles ne doit dépendre ni d'Optimiseur, ni de Presentation, ni d'App");
        var references = Assemblies.References(Assemblies.Regles);
        Assert.DoesNotContain("ImpotSource.Optimiseur", references);
        Assert.DoesNotContain("ImpotSource.Presentation", references);
        Assert.DoesNotContain("ImpotSource.App", references);
    }

    [Fact]
    public void Optimiseur_contient_des_types_a_analyser()
    {
        // Garde-fou : une règle d'architecture sur une assembly vide passerait sans rien prouver.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Optimiseur).GetTypes());
    }

    [Fact]
    public void Optimiseur_ne_depend_ni_de_Presentation_ni_d_App()
    {
        var resultat = Types.InAssembly(Assemblies.Optimiseur)
            .ShouldNot()
            .HaveDependencyOnAny("ImpotSource.Presentation", "ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Optimiseur ne doit dépendre ni de Presentation ni d'App");
        var references = Assemblies.References(Assemblies.Optimiseur);
        Assert.DoesNotContain("ImpotSource.Presentation", references);
        Assert.DoesNotContain("ImpotSource.App", references);
    }

    [Fact]
    public void Presentation_contient_des_types_a_analyser()
    {
        // Garde-fou : une règle d'architecture sur une assembly vide passerait sans rien prouver.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).GetTypes());
    }

    [Fact]
    public void Presentation_ne_depend_pas_d_App()
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .ShouldNot()
            .HaveDependencyOn("ImpotSource.App")
            .GetResult();

        AssertRespectee(resultat, "Presentation ne doit pas dépendre d'App (D27)");
        Assert.DoesNotContain("ImpotSource.App", Assemblies.References(Assemblies.Presentation));
    }

    [Fact]
    public void Presentation_ne_reference_aucune_assembly_WPF()
    {
        var interdites = new[] { "PresentationCore", "PresentationFramework", "WindowsBase", "System.Xaml" };
        Assert.Empty(Assemblies.References(Assemblies.Presentation).Intersect(interdites));
    }

    /// <summary>Seul espace de noms de Presentation admis à toucher le système de fichiers (D28) : un seul type de stockage local.</summary>
    private const string EspaceDisque = "ImpotSource.Presentation.Enregistrement.Disque";

    [Fact]
    public void Presentation_contient_le_stockage_disque_et_l_espace_Enregistrement()
    {
        // Garde-fou : une règle « hors Disque » sur un espace vide, ou une règle réseau qui ne verrait pas Enregistrement, ne prouverait rien.
        var disque = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceDisque).GetTypes()
            .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToList();
        Assert.Single(disque);
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace("ImpotSource.Presentation.Enregistrement").And().DoNotResideInNamespace(EspaceDisque).GetTypes());
    }

    [Fact]
    public void Presentation_hors_stockage_disque_ne_depend_pas_de_System_IO()
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .That().DoNotResideInNamespace(EspaceDisque)
            .ShouldNot()
            .HaveDependencyOn("System.IO")
            .GetResult();

        AssertRespectee(resultat, $"Presentation ne doit pas dépendre de System.IO hors de {EspaceDisque} (D28)");

        // Les types de System.IO (File, Path, Stream…) vivent dans System.Runtime : aucune assembly « System.IO.* » (FileSystem.Watcher, Pipes…) n'est référencée.
        Assert.DoesNotContain(Assemblies.References(Assemblies.Presentation), r => r.StartsWith("System.IO.", StringComparison.Ordinal));
    }

    /// <summary>Seul espace de noms de Presentation autorisé à utiliser PdfPig (D32) : l'extracteur et, depuis J37 (D55), les polices du document (repli de lecture des glyphes sans correspondance Unicode).</summary>
    private const string EspacePdf = "ImpotSource.Presentation.Import.Pdf";

    [Fact]
    public void Presentation_contient_l_extracteur_Pdf_et_l_espace_Import()
    {
        // Garde-fou : une règle « hors Pdf » sur un espace vide ne prouverait rien.
        var pdf = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspacePdf).GetTypes()
            .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToList();
        // D55 : l'espace Pdf n'est pas vide ; la règle « seul Pdf dépend de PdfPig » (test suivant) ne dépend plus du nombre exact de ses types.
        Assert.NotEmpty(pdf);
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace("ImpotSource.Presentation.Import").And().DoNotResideInNamespace(EspacePdf).GetTypes());
        Assert.Contains(Assemblies.References(Assemblies.Presentation), r => r == "UglyToad.PdfPig");
    }

    [Fact]
    public void Seul_l_espace_Pdf_depend_de_PdfPig()
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .That().DoNotResideInNamespace(EspacePdf)
            .ShouldNot()
            .HaveDependencyOn("UglyToad.PdfPig")
            .GetResult();

        AssertRespectee(resultat, $"Presentation ne doit dépendre de UglyToad.PdfPig que dans {EspacePdf} (D32)");

        // Contrôle positif : l'extracteur, lui, dépend bien de PdfPig (sinon la règle ci-dessus ne contrôlerait rien).
        Assert.True(Types.InAssembly(Assemblies.Presentation).That().HaveName("ExtracteurPdf").Should().HaveDependencyOn("UglyToad.PdfPig").GetResult().IsSuccessful);
    }

    [Theory]
    [InlineData("ImpotSource.Core")]
    [InlineData("ImpotSource.Regles")]
    [InlineData("ImpotSource.Optimiseur")]
    public void Les_autres_projets_ne_referencent_pas_PdfPig(string nomAssembly)
    {
        var assembly = Assemblies.ParNom(nomAssembly);
        Assert.DoesNotContain(Assemblies.References(assembly), r => r.StartsWith("UglyToad", StringComparison.Ordinal));
        AssertRespectee(Types.InAssembly(assembly).ShouldNot().HaveDependencyOn("UglyToad.PdfPig").GetResult(), $"{nomAssembly} ne doit pas dépendre de PdfPig (D32)");
    }

    [Fact]
    public void L_espace_Pdf_n_introduit_ni_System_IO_ni_System_Net()
    {
        foreach (var espace in new[] { "System.IO", "System.Net" })
        {
            var resultat = Types.InAssembly(Assemblies.Presentation)
                .That().ResideInNamespace(EspacePdf)
                .ShouldNot()
                .HaveDependencyOn(espace)
                .GetResult();

            AssertRespectee(resultat, $"{EspacePdf} ne doit pas dépendre de {espace} (D32 : lecture d'un tableau d'octets en mémoire)");
        }
    }

    /// <summary>Espace de l'empreinte anonymisée (D34) : anonymisation pure, mise en page, aperçu ; aucun accès à PdfPig, au disque, au réseau ni à un journal.</summary>
    private const string EspaceEmpreinte = "ImpotSource.Presentation.Import.Empreinte";

    [Fact]
    public void L_espace_Empreinte_est_pur_sans_PdfPig_ni_disque_ni_reseau()
    {
        // Garde-fou : une règle sur un espace vide ne prouverait rien.
        var noms = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceEmpreinte).GetTypes().Select(t => t.Name).ToList();
        Assert.Contains("AnonymiseurEmpreinte", noms);
        Assert.Contains("VocabulaireEmpreinte", noms);
        Assert.Contains("ApercuEmpreinte", noms);
        Assert.Contains("FormatEmpreinte", noms);

        foreach (var espace in new[] { "UglyToad.PdfPig", "System.IO", "System.Net", "System.Windows" })
        {
            var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceEmpreinte).ShouldNot().HaveDependencyOn(espace).GetResult();

            AssertRespectee(resultat, $"{EspaceEmpreinte} ne doit pas dépendre de {espace} (D34 : l'extraction reste dans {EspacePdf})");
        }
    }

    [Theory]
    [InlineData("System.Diagnostics.Trace")]
    [InlineData("System.Diagnostics.Debug")]
    [InlineData("System.Diagnostics.Tracing")]
    [InlineData("System.Diagnostics.EventLog")]
    [InlineData("Microsoft.Extensions.Logging")]
    public void Presentation_n_ecrit_aucun_journal(string espaceDeNoms)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).ShouldNot().HaveDependencyOn(espaceDeNoms).GetResult();

        AssertRespectee(resultat, $"Presentation ne doit pas dépendre de {espaceDeNoms} : aucun journal (D32, D34 : ni texte du PDF ni empreinte dans un journal)");
    }

    [Theory]
    [InlineData("System.Net")]
    [InlineData("System.Windows")]
    public void Presentation_ne_depend_pas_de_l_espace_de_noms(string espaceDeNoms)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .ShouldNot()
            .HaveDependencyOn(espaceDeNoms)
            .GetResult();

        AssertRespectee(resultat, $"Presentation ne doit pas dépendre de {espaceDeNoms} (D27, D28)");
        Assert.DoesNotContain(Assemblies.References(Assemblies.Presentation), r => r.StartsWith(espaceDeNoms + ".", StringComparison.Ordinal));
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

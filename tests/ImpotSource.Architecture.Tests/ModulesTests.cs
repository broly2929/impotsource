using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>Architecture de la navigation en modules (D40, J14) : isolation des modules entre eux, des modules « à venir » vis-à-vis de l'IR, pureté des modules.</summary>
public class ModulesTests
{
    private const string Racine = "ImpotSource.Presentation.Modules";

    private static readonly string[] Modules = ["Ir", "Lmnp", "TaxeFonciere"];

    public static TheoryData<string, string> PairesDeModules
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var x in Modules)
            {
                foreach (var y in Modules.Where(m => m != x))
                {
                    data.Add(x, y);
                }
            }

            return data;
        }
    }

    private static void AssertRespectee(TestResult resultat, string regle)
    {
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{regle} — types fautifs : {fautifs}");
    }

    private static IEnumerable<Type> TypesDe(string espace) =>
        Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(espace).GetTypes()
            .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).ToList();

    [Theory]
    [InlineData("Ir")]
    [InlineData("Lmnp")]
    [InlineData("TaxeFonciere")]
    public void Chaque_espace_de_module_contient_au_moins_un_type(string module)
    {
        // Garde-fou : une règle sur un espace vide ne prouverait rien.
        Assert.NotEmpty(TypesDe($"{Racine}.{module}"));
    }

    [Fact]
    public void L_espace_Modules_contient_le_contrat_et_la_coquille()
    {
        var noms = TypesDe(Racine).Select(t => t.Name).ToList();
        Assert.Contains("Coquille", noms);
        Assert.Contains("IModule", noms);
        Assert.Contains("EtatModule", noms);
        Assert.Contains("ISectionEnregistrable", noms);
        Assert.Contains("ReprisePourIr", noms);
        Assert.Contains("ChangementCaseIr", noms);
    }

    [Theory]
    [InlineData("ISectionEnregistrable")]
    [InlineData("ReprisePourIr")]
    [InlineData("CaseIr")]
    [InlineData("ChangementCaseIr")]
    [InlineData("ResultatRepriseIr")]
    public void Les_contrats_neutres_entre_modules_et_coquille_ne_dependent_ni_des_modules_ni_de_l_enregistrement_ni_de_l_IR(string contrat)
    {
        // Le module LMNP et le fichier ne se connaissent que par ces contrats, branchés par la coquille (D40, J19).
        var interdits = new[]
        {
            $"{Racine}.Ir", $"{Racine}.Lmnp", $"{Racine}.TaxeFonciere", "ImpotSource.Presentation.MainViewModel", "ImpotSource.Presentation.FormulaireSaisie",
            "ImpotSource.Presentation.ChampSaisie", "ImpotSource.Presentation.Enregistrement", "ImpotSource.Presentation.Import", "System.Windows",
        };
        var types = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Racine).And().HaveName(contrat);
        Assert.NotEmpty(types.GetTypes());
        foreach (var interdit in interdits)
        {
            var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Racine).And().HaveName(contrat).ShouldNot().HaveDependencyOn(interdit).GetResult();
            AssertRespectee(resultat, $"{contrat} ne doit pas dépendre de {interdit} (D40)");
        }
    }

    [Fact]
    public void Le_module_LMNP_est_disponible_et_porte_la_saisie_le_calcul_et_la_section_du_fichier()
    {
        var types = TypesDe($"{Racine}.Lmnp").Select(t => t.Name).ToList();
        Assert.Contains("ModuleLmnp", types);
        Assert.Contains("BienSaisie", types);
        Assert.Contains("ChampLmnp", types);
        var module = TypesDe($"{Racine}.Lmnp").Single(t => t.Name == "ModuleLmnp");
        Assert.Contains(module.GetInterfaces(), i => i.Name == "ISectionEnregistrable");
        Assert.Contains(module.GetInterfaces(), i => i.Name == "IModule");
    }

    [Theory]
    [MemberData(nameof(PairesDeModules))]
    public void Un_module_ne_depend_d_aucun_autre_module(string x, string y)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .That().ResideInNamespace($"{Racine}.{x}")
            .ShouldNot().HaveDependencyOn($"{Racine}.{y}")
            .GetResult();

        AssertRespectee(resultat, $"Modules.{x} ne doit pas dépendre de Modules.{y} (D40)");
    }

    [Theory]
    [InlineData("Lmnp")]
    [InlineData("TaxeFonciere")]
    public void Un_module_ne_depend_ni_de_l_IR_ni_de_la_saisie_ni_de_l_enregistrement_ni_de_l_import(string module)
    {
        var interdits = new[]
        {
            "ImpotSource.Presentation.MainViewModel", "ImpotSource.Presentation.FormulaireSaisie", "ImpotSource.Presentation.ChampSaisie",
            "ImpotSource.Presentation.Enregistrement", "ImpotSource.Presentation.Import",
        };
        foreach (var interdit in interdits)
        {
            var resultat = Types.InAssembly(Assemblies.Presentation)
                .That().ResideInNamespace($"{Racine}.{module}")
                .ShouldNot().HaveDependencyOn(interdit)
                .GetResult();

            AssertRespectee(resultat, $"Modules.{module} ne doit pas dépendre de {interdit} (D40)");
        }
    }

    [Theory]
    [InlineData("System.Windows")]
    [InlineData("System.IO")]
    [InlineData("System.Net")]
    public void Les_modules_et_la_coquille_n_utilisent_ni_WPF_ni_fichier_ni_reseau(string espaceDeNoms)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation)
            .That().ResideInNamespace(Racine)
            .ShouldNot().HaveDependencyOn(espaceDeNoms)
            .GetResult();

        AssertRespectee(resultat, $"{Racine} ne doit pas dépendre de {espaceDeNoms} (D27, D28, D40)");
    }

    [Theory]
    [InlineData("ImpotSource.Core")]
    [InlineData("ImpotSource.Regles")]
    [InlineData("ImpotSource.Optimiseur")]
    public void Les_projets_du_moteur_ne_dependent_pas_des_modules_ni_d_App(string nomAssembly)
    {
        var assembly = Assemblies.ParNom(nomAssembly);
        AssertRespectee(Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(Racine, "ImpotSource.Presentation", "ImpotSource.App").GetResult(), $"{nomAssembly} ne doit dépendre ni de Presentation (donc de ses modules) ni d'App (D40)");
        Assert.DoesNotContain(Assemblies.References(assembly), r => r is "ImpotSource.Presentation" or "ImpotSource.App");
        Assert.DoesNotContain(Assemblies.References(assembly), r => r is "PresentationCore" or "PresentationFramework" or "WindowsBase" or "System.Xaml");
    }
}

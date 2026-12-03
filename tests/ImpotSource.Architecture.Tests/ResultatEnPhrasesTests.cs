using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Le résultat en phrases du parcours IR (D50, choix 5 a ; J30) et celui du parcours de la taxe foncière (J31) ne calculent rien : leurs types (<c>Presentation.Modules.Ir.Phrases</c> et <c>Presentation.Modules.TaxeFonciere.Phrases</c>) ne dépendent ni de Regles, ni de l'Optimiseur, ni du point d'entrée du
/// calcul de Core, n'ont ni WPF ni fichier ni réseau ; leurs sources ne contiennent ni littéral numérique ni opérateur arithmétique ni arrondi ni somme (seuls des tests de signe ou de nullité, avec
/// <c>decimal.Zero</c>). Core reste lisible : les types du résultat (lecture) et les codes de trace sont des données, pas du calcul.
/// </summary>
public class ResultatEnPhrasesTests
{
    private const string Espace = "ImpotSource.Presentation.Modules.Ir.Phrases";
    private const string EspaceTf = "ImpotSource.Presentation.Modules.TaxeFonciere.Phrases";
    private const string EspaceLmnp = "ImpotSource.Presentation.Modules.Lmnp.Phrases";

    private static readonly Regex Nombre = new(@"(?<![\w.])\d[\d_]*(?:\.\d+)?(?:[mMdDfFuUlL]+)?(?![\w])", RegexOptions.CultureInvariant);
    private static readonly Regex AbonnementNotification = new(@"PropertyChanged\s*\+=", RegexOptions.CultureInvariant);
    private static readonly Regex Operateur = new(@"[+\-*/%]", RegexOptions.CultureInvariant);
    private static readonly string[] Interdits = ["Math.", "Round", ".Sum(", "Calculer(", "ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotFoyer", "double", "float"];

    private static IEnumerable<string> Fichiers() =>
        Directory.EnumerateFiles(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.Presentation", "Modules", "Ir", "Phrases"), "*.cs")
            .Concat(Directory.EnumerateFiles(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.Presentation", "Modules", "TaxeFonciere", "Phrases"), "*.cs"))
            .Concat(Directory.EnumerateFiles(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.Presentation", "Modules", "Lmnp", "Phrases"), "*.cs"));

    internal static IReadOnlyList<string> Violations(string fichier, string source)
    {
        // Exception nommée : l'abonnement à l'événement de notification (« PropertyChanged += … ») n'est pas une opération arithmétique.
        var (brut, _) = ParcoursSourcesTests.Decouper(source);
        var code = AbonnementNotification.Replace(brut, "PropertyChanged ");
        var violations = new List<string>();
        violations.AddRange(Nombre.Matches(code).Select(m => $"{fichier} : littéral numérique {m.Value}"));
        violations.AddRange(Operateur.Matches(code).Select(m => $"{fichier} : opérateur arithmétique {m.Value}"));
        violations.AddRange(Interdits.Where(i => code.Contains(i, StringComparison.Ordinal)).Select(i => $"{fichier} : « {i} » interdit"));
        return violations;
    }

    [Fact]
    public void Le_detecteur_voit_un_calcul()
    {
        Assert.NotEmpty(Violations("x.cs", "var a = b + 2m;"));
        Assert.NotEmpty(Violations("x.cs", "var a = Math.Round(b);"));
        Assert.NotEmpty(Violations("x.cs", "var a = ImpotFoyer.Calculer(f, p);"));
        Assert.NotEmpty(Violations("x.cs", "if (b > 0) { }"));
        Assert.NotEmpty(Violations("x.cs", "total += 1m;"));
        Assert.Empty(Violations("x.cs", "vm.PropertyChanged += (_, e) => { };"));
        Assert.Empty(Violations("x.cs", "if (b > decimal.Zero) { var t = \"1 + 2\"; } // 1 + 2"));
    }

    [Fact]
    public void Les_sources_du_resultat_en_phrases_ne_contiennent_aucun_calcul()
    {
        var fichiers = Fichiers().ToList();
        Assert.True(fichiers.Count >= 6, "Fichiers du résultat en phrases introuvables.");
        Assert.Contains("ResultatEnPhrasesTaxeFonciere.cs", fichiers.Select(Path.GetFileName));
        Assert.Contains("ResultatEnPhrasesLmnp.cs", fichiers.Select(Path.GetFileName));
        Assert.Contains("BlocPhrasesLmnp.cs", fichiers.Select(Path.GetFileName));
        foreach (var f in fichiers)
        {
            Assert.Empty(Violations(Path.GetFileName(f), File.ReadAllText(f)));
        }
    }

    [Fact]
    public void L_espace_contient_les_types_attendus()
    {
        var types = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Espace).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "ResultatEnPhrases", "PhraseResultat", "BlocPhrasesIr" })
        {
            Assert.Contains(attendu, types);
        }
    }

    [Fact]
    public void L_espace_de_la_taxe_fonciere_contient_les_types_attendus()
    {
        var types = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceTf).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "ResultatEnPhrasesTaxeFonciere", "PhraseTaxeFonciere", "OrigineTaxeFonciere", "BlocPhrasesTaxeFonciere" })
        {
            Assert.Contains(attendu, types);
        }
    }

    [Fact]
    public void L_espace_de_la_location_meublee_contient_les_types_attendus()
    {
        var types = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceLmnp).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "ResultatEnPhrasesLmnp", "PhraseLmnp", "OrigineLmnp", "BlocPhrasesLmnp" })
        {
            Assert.Contains(attendu, types);
        }
    }

    [Theory]
    [InlineData("ImpotSource.Regles")]
    [InlineData("ImpotSource.Optimiseur")]
    [InlineData("ImpotSource.Core.ImpotFoyer")]
    [InlineData("System.Windows")]
    [InlineData("System.IO")]
    [InlineData("System.Net")]
    public void Le_resultat_en_phrases_ne_depend_pas_du_calcul_ni_des_entrees_sorties(string interdit)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Espace).Or().ResideInNamespace(EspaceTf).Or().ResideInNamespace(EspaceLmnp).ShouldNot().HaveDependencyOn(interdit).GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{Espace} et {EspaceTf} ne doivent pas dépendre de {interdit} — types fautifs : {fautifs}");
    }

    [Fact]
    public void Les_phrases_de_la_taxe_fonciere_ne_dependent_pas_des_phrases_de_l_IR_ni_l_inverse()
    {
        var tf = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceTf).ShouldNot().HaveDependencyOn(Espace).GetResult();
        Assert.True(tf.IsSuccessful, "Les phrases de la taxe foncière ne dépendent pas de celles de l'IR");
        var ir = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Espace).ShouldNot().HaveDependencyOn(EspaceTf).GetResult();
        Assert.True(ir.IsSuccessful, "Les phrases de l'IR ne dépendent pas de celles de la taxe foncière");
        foreach (var (a, b) in new[] { (EspaceLmnp, Espace), (EspaceLmnp, EspaceTf), (Espace, EspaceLmnp), (EspaceTf, EspaceLmnp) })
        {
            var r = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(a).ShouldNot().HaveDependencyOn(b).GetResult();
            Assert.True(r.IsSuccessful, $"{a} ne dépend pas de {b}");
        }
    }

    [Fact]
    public void Aucun_autre_module_ne_depend_du_resultat_en_phrases_hors_le_module_IR_et_le_parcours_ne_depend_pas_des_phrases()
    {
        foreach (var module in new[] { "ImpotSource.Presentation.Modules.Lmnp", "ImpotSource.Presentation.Modules.TaxeFonciere", "ImpotSource.Presentation.Parcours", "ImpotSource.Presentation.Modules.Ir.Parcours", "ImpotSource.Presentation.Modules.Lmnp.Parcours" })
        {
            var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(module).ShouldNot().HaveDependencyOn(Espace).GetResult();
            Assert.True(resultat.IsSuccessful, module);
        }

        foreach (var module in new[] { "ImpotSource.Presentation.Modules.Lmnp", "ImpotSource.Presentation.Modules.Ir", "ImpotSource.Presentation.Parcours", "ImpotSource.Presentation.Modules.TaxeFonciere.Parcours" })
        {
            var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(module).ShouldNot().HaveDependencyOn(EspaceTf).GetResult();
            Assert.True(resultat.IsSuccessful, module);
        }
    }
}

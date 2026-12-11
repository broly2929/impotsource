using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>Architecture du socle de lecture des avis et des bilans (J36, D53) : descripteurs dans Regles, moteur de lecture dans Presentation.</summary>
public class LectureDocumentsTests
{
    private const string EspaceDescripteurs = "ImpotSource.Regles.Documents";
    private const string EspaceLecture = "ImpotSource.Presentation.Import.Lecture";

    private static void AssertRespectee(TestResult resultat, string regle)
    {
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{regle} — types fautifs : {fautifs}");
    }

    [Fact]
    public void Les_espaces_Documents_et_Lecture_contiennent_des_types_a_analyser()
    {
        // Garde-fou : une règle sur un espace vide ne prouverait rien.
        var descripteurs = Types.InAssembly(Assemblies.Regles).That().ResideInNamespace(EspaceDescripteurs).GetTypes().Select(t => t.Name).ToList();
        Assert.Contains("DescripteurDocument", descripteurs);
        Assert.Contains("Normalisation", descripteurs);
        Assert.Contains("LecteurDescripteur", descripteurs);
        Assert.Contains("RegistreDescripteurs", descripteurs);
        var lecture = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceLecture).GetTypes().Select(t => t.Name).ToList();
        Assert.Contains("MoteurLecture", lecture);
        Assert.Contains("LectureMontant", lecture);
        Assert.Contains("ResultatLecture", lecture);
    }

    [Fact]
    public void Les_descripteurs_ne_dependent_que_de_Core_et_de_la_BCL()
    {
        var autresTypesDeRegles = Assemblies.Regles.GetTypes()
            .Where(t => !string.Equals(t.Namespace, EspaceDescripteurs, StringComparison.Ordinal) && t.FullName is not null && !t.FullName.Contains('<', StringComparison.Ordinal))
            .Select(t => t.FullName!)
            .ToArray();
        Assert.NotEmpty(autresTypesDeRegles);

        var resultat = Types.InAssembly(Assemblies.Regles)
            .That().ResideInNamespace(EspaceDescripteurs)
            .ShouldNot()
            .HaveDependencyOnAny(autresTypesDeRegles)
            .GetResult();
        AssertRespectee(resultat, $"{EspaceDescripteurs} ne doit dépendre d'aucun autre type de Regles");

        foreach (var interdit in new[] { "ImpotSource.Optimiseur", "ImpotSource.Presentation", "ImpotSource.App", "UglyToad", "System.Windows", "System.Net" })
        {
            AssertRespectee(
                Types.InAssembly(Assemblies.Regles).That().ResideInNamespace(EspaceDescripteurs).ShouldNot().HaveDependencyOn(interdit).GetResult(),
                $"{EspaceDescripteurs} ne doit pas dépendre de {interdit}");
        }
    }

    [Fact]
    public void Les_descripteurs_ne_touchent_pas_au_systeme_de_fichiers()
    {
        // Garde (vert dès l'écriture : la règle protège l'avenir, Documents n'a jamais touché aux fichiers). Contrôle positif : le jeu de types analysé dépend bien de System.IO (InvalidDataException).
        Assert.NotEmpty(Types.InAssembly(Assemblies.Regles).That().ResideInNamespace(EspaceDescripteurs).And().HaveDependencyOn("System.IO.InvalidDataException").GetTypes());
        foreach (var interdit in new[] { "System.IO.File", "System.IO.Directory", "System.IO.Path", "System.IO.FileStream" })
        {
            AssertRespectee(
                Types.InAssembly(Assemblies.Regles).That().ResideInNamespace(EspaceDescripteurs).ShouldNot().HaveDependencyOn(interdit).GetResult(),
                $"{EspaceDescripteurs} ne doit pas dépendre de {interdit} (aucune E/S : le registre embarque ses descripteurs en ressources)");
        }
    }

    [Theory]
    [InlineData("UglyToad")]
    [InlineData("ImpotSource.App")]
    [InlineData("ImpotSource.Presentation.Import.Pdf")]
    [InlineData("ImpotSource.Presentation.Modules")]
    [InlineData("ImpotSource.Optimiseur")]
    [InlineData("System.IO")]
    [InlineData("System.Net")]
    [InlineData("System.Windows")]
    public void Le_moteur_de_lecture_ne_depend_ni_de_PdfPig_ni_de_l_App_ni_des_modules_ni_des_entrees_sorties(string interdit)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceLecture).ShouldNot().HaveDependencyOn(interdit).GetResult();

        AssertRespectee(resultat, $"{EspaceLecture} ne doit pas dépendre de {interdit} (J36 : lecture pure, seul MotPositionne vient de l'extraction)");
    }

    [Fact]
    public void Le_moteur_de_lecture_depend_bien_des_descripteurs_et_de_MotPositionne()
    {
        // Contrôle positif : les règles ci-dessus portent sur un espace qui dépend réellement de ces types.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceLecture).And().HaveDependencyOn("ImpotSource.Regles.Documents").GetTypes());
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(EspaceLecture).And().HaveDependencyOn("ImpotSource.Presentation.Import.MotPositionne").GetTypes());
        Assert.Contains(Assemblies.References(Assemblies.Presentation), r => r == "ImpotSource.Regles");
    }

    [Fact]
    public void Aucun_type_public_de_Documents_ou_de_Lecture_n_expose_double_ou_float()
    {
        var publics = Assemblies.Regles.GetExportedTypes().Where(t => string.Equals(t.Namespace, EspaceDescripteurs, StringComparison.Ordinal))
            .Concat(Assemblies.Presentation.GetExportedTypes().Where(t => string.Equals(t.Namespace, EspaceLecture, StringComparison.Ordinal)))
            .ToList();
        Assert.NotEmpty(publics);

        var fautes = publics.SelectMany(TypesNumeriquesTests.SignaturesFautives).ToList();

        Assert.True(fautes.Count == 0, "Montants en decimal uniquement (les positions en double restent internes, comme MotPositionne). Fautes : " + string.Join(" ; ", fautes));
    }

    [Fact]
    public void Les_valeurs_lues_portent_leurs_montants_en_decimal()
    {
        var valeur = Assemblies.Presentation.GetType(EspaceLecture + ".ValeurLue");
        var controle = Assemblies.Presentation.GetType(EspaceLecture + ".ResultatControle");

        Assert.NotNull(valeur);
        Assert.Equal(typeof(decimal?), valeur!.GetProperty("Valeur")!.PropertyType);
        Assert.Equal(typeof(IReadOnlyList<decimal>), valeur.GetProperty("Candidats")!.PropertyType);
        Assert.NotNull(controle);
        Assert.Equal(typeof(decimal?), controle!.GetProperty("SommeTermes")!.PropertyType);
    }
}

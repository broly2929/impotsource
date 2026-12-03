using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Architecture du parcours par questions (D50, J29 ; J31) : le socle neutre (<c>Presentation.Parcours</c>), le parcours IR (<c>Presentation.Modules.Ir.Parcours</c>) et le parcours de la taxe foncière (<c>Presentation.Modules.TaxeFonciere.Parcours</c>) ne calculent rien (ni Regles, ni Optimiseur,
/// ni Core, ni le ViewModel), n'ont ni WPF, ni <c>System.IO</c>, ni réseau ; aucun autre module ne dépend du parcours IR ni de celui de la taxe foncière ; le socle ne connaît aucun module.
/// </summary>
public class ParcoursTests
{
    private const string Socle = "ImpotSource.Presentation.Parcours";
    private const string ParcoursIr = "ImpotSource.Presentation.Modules.Ir.Parcours";
    private const string ParcoursTf = "ImpotSource.Presentation.Modules.TaxeFonciere.Parcours";
    private const string ParcoursLmnp = "ImpotSource.Presentation.Modules.Lmnp.Parcours";
    private const string PhrasesLmnp = "ImpotSource.Presentation.Modules.Lmnp.Phrases";

    /// <summary>Garde de non-vacuité : une règle « ne dépend pas de » sur un espace vide réussirait sans rien prouver ; l'espace analysé doit contenir des types.</summary>
    internal static void ExigerNonVide(string espace) =>
        Assert.True(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(espace).GetTypes().Any(), "Espace sans type, la règle ne prouverait rien : " + espace);

    private static void AssertRespectee(TestResult resultat, string regle)
    {
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, $"{regle} — types fautifs : {fautifs}");
    }

    [Theory]
    [InlineData(Socle)]
    [InlineData(ParcoursIr)]
    [InlineData(ParcoursTf)]
    [InlineData(ParcoursLmnp)]
    public void Les_espaces_du_parcours_contiennent_des_types(string espace)
    {
        // Garde-fou : une règle sur un espace vide ne prouverait rien.
        Assert.NotEmpty(Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(espace).GetTypes());
    }

    [Fact]
    public void Les_espaces_contiennent_les_types_attendus()
    {
        var socle = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Socle).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "Question", "ConditionParcours", "SectionParcours", "ElementLectureSeule", "RenvoiVueExperte", "Glossaire", "EntreeGlossaire", "ParcoursBase", "TypeQuestion", "IChampParcours", "ISaisieParcours", "GlossaireCommun", "GroupeRepetable", "LigneGroupe" })
        {
            Assert.Contains(attendu, socle);
        }

        var ir = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursIr).GetTypes().Select(t => t.Name).ToList();
        Assert.Contains("ParcoursIr", ir);
        var tf = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursTf).GetTypes().Select(t => t.Name).ToList();
        Assert.Contains("ParcoursTaxeFonciere", tf);
        Assert.Contains("SaisieTaxeFonciere", tf);
        var lmnp = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursLmnp).GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "ParcoursLmnp", "SaisieLmnp", "GlossaireLmnp", "DefinitionsParcoursLmnp", "IdQuestionLmnp", "IdSectionLmnp" })
        {
            Assert.Contains(attendu, lmnp);
        }
    }

    public static TheoryData<string, string> EspacesEtInterdits
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var espace in new[] { Socle, ParcoursIr, ParcoursTf, ParcoursLmnp })
            {
                foreach (var interdit in new[]
                {
                    "ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.Core", "ImpotSource.Presentation.MainViewModel", "System.Windows", "System.IO", "System.Net",
                })
                {
                    data.Add(espace, interdit);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(EspacesEtInterdits))]
    public void Le_parcours_ne_calcule_rien_et_n_a_ni_WPF_ni_fichier_ni_reseau(string espace, string interdit)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(espace).ShouldNot().HaveDependencyOn(interdit).GetResult();
        AssertRespectee(resultat, $"{espace} ne doit pas dépendre de {interdit} (D50, D27, D28)");
    }

    [Fact]
    public void Le_parcours_ne_depend_ni_du_point_d_entree_du_calcul_de_Core_ni_d_une_commande()
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Socle).Or().ResideInNamespace(ParcoursIr).Or().ResideInNamespace(ParcoursTf).Or().ResideInNamespace(ParcoursLmnp)
            .ShouldNot().HaveDependencyOn("ImpotSource.Core.ImpotFoyer").GetResult();
        AssertRespectee(resultat, "Le parcours ne doit pas appeler ImpotFoyer.Calculer (D50)");
        var commandes = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Socle).Or().ResideInNamespace(ParcoursIr).Or().ResideInNamespace(ParcoursTf).Or().ResideInNamespace(ParcoursLmnp)
            .ShouldNot().HaveDependencyOn("System.Windows.Input").GetResult();
        AssertRespectee(commandes, "Le parcours n'expose aucun ICommand (méthodes publiques et gestionnaires Click, D28)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Ir")]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp")]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere")]
    [InlineData("ImpotSource.Presentation.Modules.Coquille")]
    public void Le_socle_neutre_ne_connait_aucun_module(string module)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Socle).ShouldNot().HaveDependencyOn(module).GetResult();
        AssertRespectee(resultat, $"Le socle {Socle} ne doit pas dépendre de {module} (D40, D50)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere")]
    [InlineData("ImpotSource.Presentation.Modules.Ir")]
    public void Le_parcours_de_la_location_meublee_ne_depend_d_aucun_autre_module(string module)
    {
        ExigerNonVide(ParcoursLmnp);
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursLmnp).ShouldNot().HaveDependencyOn(module).GetResult();
        AssertRespectee(resultat, $"Le parcours de la location meublée ne doit pas dépendre de {module} (D40, D50)");
    }

    [Fact]
    public void Le_parcours_de_la_location_meublee_ne_depend_pas_du_resultat_en_phrases_ni_de_la_saisie_de_l_IR_ni_du_ViewModel()
    {
        foreach (var interdit in new[] { PhrasesLmnp, "ImpotSource.Presentation.FormulaireSaisie", "ImpotSource.Presentation.ChampSaisie", "ImpotSource.Presentation.Modules.Coquille" })
        {
            ExigerNonVide(ParcoursLmnp);
            var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursLmnp).ShouldNot().HaveDependencyOn(interdit).GetResult();
            AssertRespectee(resultat, $"Le parcours de la location meublée ne doit pas dépendre de {interdit} (D50)");
        }
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Ir")]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere")]
    public void Aucun_autre_module_ne_depend_du_parcours_de_la_location_meublee(string module)
    {
        ExigerNonVide(module);
        ExigerNonVide(ParcoursLmnp);
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(module).ShouldNot().HaveDependencyOn(ParcoursLmnp).GetResult();
        AssertRespectee(resultat, $"{module} ne doit pas dépendre du parcours de la location meublée (D40, D50)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp")]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere")]
    public void Aucun_autre_module_ne_depend_du_parcours_IR(string module)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(module).ShouldNot().HaveDependencyOn(ParcoursIr).GetResult();
        AssertRespectee(resultat, $"{module} ne doit pas dépendre du parcours IR (D40, D50)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Ir")]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp")]
    public void Le_parcours_de_la_taxe_fonciere_ne_depend_d_aucun_autre_module_ni_des_phrases_de_l_IR(string module)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursTf).ShouldNot().HaveDependencyOn(module).GetResult();
        AssertRespectee(resultat, $"Le parcours de la taxe foncière ne doit pas dépendre de {module} (D40, D50)");
    }

    [Fact]
    public void Le_parcours_de_la_taxe_fonciere_ne_depend_pas_du_resultat_en_phrases()
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursTf).ShouldNot().HaveDependencyOn("ImpotSource.Presentation.Modules.TaxeFonciere.Phrases").GetResult();
        AssertRespectee(resultat, "Le parcours ne dépend pas des phrases du résultat (D50)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp")]
    [InlineData("ImpotSource.Presentation.Modules.Ir")]
    public void Aucun_autre_module_ne_depend_du_parcours_de_la_taxe_fonciere(string module)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(module).ShouldNot().HaveDependencyOn(ParcoursTf).GetResult();
        AssertRespectee(resultat, $"{module} ne doit pas dépendre du parcours de la taxe foncière (D40, D50)");
    }

    [Theory]
    [InlineData("ImpotSource.Presentation.Modules.Lmnp")]
    [InlineData("ImpotSource.Presentation.Modules.TaxeFonciere")]
    public void Le_parcours_IR_ne_depend_d_aucun_autre_module(string module)
    {
        var resultat = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(ParcoursIr).ShouldNot().HaveDependencyOn(module).GetResult();
        AssertRespectee(resultat, $"Le parcours IR ne doit pas dépendre de {module} (D40, D50)");
    }

    [Fact]
    public void La_garde_de_non_vacuite_refuse_un_espace_sans_type_et_accepte_celui_du_parcours()
    {
        Assert.ThrowsAny<Exception>(() => ExigerNonVide("ImpotSource.Presentation.Modules.Lmnp.EspaceInexistant"));
        ExigerNonVide(ParcoursLmnp);
    }

    [Fact]
    public void Aucun_type_de_calcul_ni_nombre_flottant_dans_les_types_du_parcours()
    {
        var types = Types.InAssembly(Assemblies.Presentation).That().ResideInNamespace(Socle).Or().ResideInNamespace(ParcoursIr).Or().ResideInNamespace(ParcoursTf).Or().ResideInNamespace(ParcoursLmnp).GetTypes().ToList();
        Assert.NotEmpty(types);
        foreach (var t in types)
        {
            var membres = t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Select(f => f.FieldType)
                .Concat(t.GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Select(p => p.PropertyType));
            Assert.DoesNotContain(membres, m => m == typeof(double) || m == typeof(float));
        }
    }
}

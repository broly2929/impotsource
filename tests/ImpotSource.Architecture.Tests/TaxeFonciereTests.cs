using NetArchTest.Rules;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Module Taxe foncière (jalon J25, D47) : le calcul vit dans Core, pur et indépendant du calcul de l'impôt sur le revenu. Les règles générales de pureté de Core (aucune référence vers Regles,
/// Optimiseur, Presentation, App ; ni System.IO, System.Net, System.Windows ; <c>BannedSymbols.txt</c>) couvrent ces types ; les règles ci-dessous ajoutent l'étanchéité vis-à-vis de l'IR.
/// </summary>
public class TaxeFonciereTests
{
    private static readonly string[] TypesDeLImpotSurLeRevenu =
    {
        "ImpotSource.Core.ImpotFoyer", "ImpotSource.Core.ImpotBrut", "ImpotSource.Core.Bareme", "ImpotSource.Core.ResultatBareme", "ImpotSource.Core.QuotientFamilial", "ImpotSource.Core.Foyer",
        "ImpotSource.Core.SituationFoyer", "ImpotSource.Core.Parts", "ImpotSource.Core.Decote", "ImpotSource.Core.Cehr", "ImpotSource.Core.Cdhr", "ImpotSource.Core.RevenuImposable",
        "ImpotSource.Core.ReductionsCredits", "ImpotSource.Core.PlafonnementGlobal", "ImpotSource.Core.PrelevementSource", "ImpotSource.Core.CalculCategories", "ImpotSource.Core.CalculLmnp",
        "ImpotSource.Core.ParametresImpot", "ImpotSource.Core.ParametresBareme", "ImpotSource.Core.ParametresQuotientFamilial", "ImpotSource.Core.ParametresDecote", "ImpotSource.Core.ParametresCehr",
        "ImpotSource.Core.ParametresCdhr", "ImpotSource.Core.ParametresRevenuImposable", "ImpotSource.Core.ParametresReductionsCredits", "ImpotSource.Core.ParametresPas",
        "ImpotSource.Core.ParametresCategories", "ImpotSource.Core.ParametresLmnp", "ImpotSource.Core.ParametresFoyer",
    };

    private static PredicateList TypesTaxeFonciere() => Types.InAssembly(Assemblies.Core).That().HaveNameEndingWith("TaxeFonciere", StringComparison.Ordinal);

    [Fact]
    public void Core_contient_les_types_de_la_taxe_fonciere()
    {
        // Garde-fou : une règle sur un ensemble vide passerait sans rien prouver.
        var noms = TypesTaxeFonciere().GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[] { "CalculTaxeFonciere", "AvisTaxeFonciere", "ResultatTaxeFonciere", "ParametresTaxeFonciere", "TauxFraisTaxeFonciere", "CollectiviteTaxeFonciere" })
        {
            Assert.Contains(attendu, noms);
        }
    }

    [Fact]
    public void Core_contient_les_types_des_dispositifs_personnels_J27_et_ils_restent_etanches_vis_a_vis_de_l_IR()
    {
        // J27 (D49) : situation, statuts, seuils de l'art. 1417 et paramètres des dispositifs, dans des fichiers propres ; mêmes règles de pureté que le reste de la taxe foncière.
        var noms = TypesTaxeFonciere().GetTypes().Select(t => t.Name).ToList();
        foreach (var attendu in new[]
        {
            "SituationTaxeFonciere", "MaintienTaxeFonciere", "OccupationTaxeFonciere", "OrigineMaintienTaxeFonciere", "StatutDispositifTaxeFonciere", "MentionTaxeFonciere",
            "ParametresDispositifsTaxeFonciere", "SeuilsRevenuTaxeFonciere", "EvaluationDispositifsTaxeFonciere", "PlanDispositifsTaxeFonciere",
        })
        {
            Assert.Contains(attendu, noms);
        }

        var resultat = TypesTaxeFonciere().ShouldNot().HaveDependencyOnAny(TypesDeLImpotSurLeRevenu).GetResult();
        Assert.True(resultat.IsSuccessful);
        var ir = Types.InAssembly(Assemblies.Core).That().AreNotNested().And().DoNotHaveNameEndingWith("TaxeFonciere", StringComparison.Ordinal)
            .ShouldNot().HaveDependencyOnAny("ImpotSource.Core.SituationTaxeFonciere", "ImpotSource.Core.ParametresDispositifsTaxeFonciere", "ImpotSource.Core.SeuilsRevenuTaxeFonciere").GetResult();
        Assert.True(ir.IsSuccessful, "Le calcul de l'IR ne dépend pas des dispositifs de la taxe foncière");
    }

    [Fact]
    public void Les_types_de_la_taxe_fonciere_ne_dependent_d_aucun_type_du_calcul_de_l_IR()
    {
        var resultat = TypesTaxeFonciere().ShouldNot().HaveDependencyOnAny(TypesDeLImpotSurLeRevenu).GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, "Les types de la taxe foncière ne doivent dépendre d'aucun type du calcul de l'IR — types fautifs : " + fautifs);
    }

    [Fact]
    public void Les_types_du_calcul_de_l_IR_ne_dependent_pas_de_la_taxe_fonciere()
    {
        var resultat = Types.InAssembly(Assemblies.Core).That().AreNotNested().And().DoNotHaveNameEndingWith("TaxeFonciere", StringComparison.Ordinal)
            .ShouldNot().HaveDependencyOnAny("ImpotSource.Core.CalculTaxeFonciere", "ImpotSource.Core.AvisTaxeFonciere", "ImpotSource.Core.ResultatTaxeFonciere", "ImpotSource.Core.ParametresTaxeFonciere")
            .GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, "Le calcul de l'IR ne dépend pas de la taxe foncière — types fautifs : " + fautifs);
    }

    [Fact]
    public void Le_calcul_de_la_taxe_fonciere_ne_depend_ni_de_Regles_ni_des_entrees_sorties()
    {
        var resultat = TypesTaxeFonciere().ShouldNot()
            .HaveDependencyOnAny("ImpotSource.Regles", "ImpotSource.Optimiseur", "ImpotSource.Presentation", "ImpotSource.App", "System.IO", "System.Net", "System.Windows")
            .GetResult();
        var fautifs = resultat.FailingTypeNames is null ? string.Empty : string.Join(", ", resultat.FailingTypeNames);
        Assert.True(resultat.IsSuccessful, "Pureté du calcul de la taxe foncière — types fautifs : " + fautifs);
    }
}
